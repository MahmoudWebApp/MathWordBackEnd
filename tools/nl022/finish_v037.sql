-- Fresh disposable PostgreSQL only. Existing previews are never overwritten.
CREATE TEMP VIEW incoming_rows AS
SELECT kind,id,blocked,convert_from(decode(hexdata,'hex'),'UTF8')::jsonb AS payload FROM incoming;
LOCK TABLE mathsuper_nl.content IN SHARE ROW EXCLUSIVE MODE;
INSERT INTO mathsuper_nl.content(kind,id,blocked,payload)
SELECT kind,id,blocked,payload FROM incoming_rows ON CONFLICT DO NOTHING;
DO $$
BEGIN
 IF (SELECT count(*) FROM incoming) <> 7080 OR
    (SELECT count(*) FROM incoming WHERE blocked) <> 1707 OR
    (SELECT count(*) FROM mathsuper_nl.content) <> 7080 OR
    EXISTS (SELECT kind,id,blocked,payload FROM mathsuper_nl.content EXCEPT SELECT * FROM incoming_rows)
 THEN RAISE EXCEPTION 'NL-v037 incomplete import or conflicting snapshot'; END IF;
END $$;
-- Match the existing ProblemVisualReader source fingerprint, including current
-- option order, values and answer keys. Also bind the actual option IDs.
CREATE OR REPLACE VIEW mathsuper_nl.approved_content AS
SELECT c.kind,c.id,c.payload FROM mathsuper_nl.content c
WHERE c.approved AND NOT c.blocked AND (c.kind <> 'Problems' OR EXISTS (
 SELECT FROM public."Problems" p
 WHERE p."Id"=c.id
   AND p."StageId"=(c.payload->>'StageId')::integer
   AND p."CategoryId"=(c.payload->>'CategoryId')::integer
   AND c.payload->>'SourceFingerprint'=md5(concat_ws(':',
       md5(coalesce(p."TitleAr",'')),md5(coalesce(p."TitleEn",'')),
       md5(coalesce(p."QuestionTextAr",'')),md5(coalesce(p."QuestionTextEn",'')),
       md5(coalesce(p."DetailedSolutionAr",'')),md5(coalesce(p."DetailedSolutionEn",'')),
       coalesce((SELECT string_agg(o."Order"::text||':'||md5(coalesce(o."LatexCode",''))||':'||
         CASE WHEN o."IsCorrect" THEN '1' ELSE '0' END, ',' ORDER BY o."Order",o."Id")
         FROM public."QuestionOptions" o WHERE o."ProblemId"=p."Id"),'')))
   AND (SELECT count(*) FROM public."QuestionOptions" o WHERE o."ProblemId"=p."Id")=4
   AND NOT EXISTS (SELECT FROM public."QuestionOptions" o WHERE o."ProblemId"=p."Id"
                   AND NOT (c.payload->'Options' ? o."Id"::text))
));
REVOKE ALL ON mathsuper_nl.approved_content FROM PUBLIC;
-- Validate the actual target snapshot before committing; the view must reject
-- stale source rows even after a later individual QA approval.
DO $$
DECLARE matched integer;
BEGIN
 WITH fingerprints AS (
 SELECT p."Id" AS id, p."StageId" AS stage_id, p."CategoryId" AS category_id, md5(concat_ws(':',
       md5(coalesce(p."TitleAr",'')),md5(coalesce(p."TitleEn",'')),
       md5(coalesce(p."QuestionTextAr",'')),md5(coalesce(p."QuestionTextEn",'')),
       md5(coalesce(p."DetailedSolutionAr",'')),md5(coalesce(p."DetailedSolutionEn",'')),
       coalesce(string_agg(o."Order"::text||':'||md5(coalesce(o."LatexCode",''))||':'||
         CASE WHEN o."IsCorrect" THEN '1' ELSE '0' END, ',' ORDER BY o."Order",o."Id"),''))) AS fingerprint,
       array_agg(o."Id"::text) AS option_ids
 FROM public."Problems" p JOIN public."QuestionOptions" o ON o."ProblemId"=p."Id"
 GROUP BY p."Id"
 )
 SELECT count(*) INTO matched FROM incoming_rows r JOIN fingerprints f ON f.id=r.id
 WHERE r.kind='Problems' AND r.payload->>'SourceFingerprint'=f.fingerprint
   AND (r.payload->>'StageId')::integer=f.stage_id AND (r.payload->>'CategoryId')::integer=f.category_id
   AND cardinality(f.option_ids)=4 AND (r.payload->'Options' ?& f.option_ids);
 IF matched <> 6654 THEN RAISE EXCEPTION 'NL-v037 target source fingerprint/option mismatch'; END IF;
 IF (SELECT count(*) FROM incoming_rows r CROSS JOIN LATERAL jsonb_each(r.payload->'Visuals') v
     JOIN public."ProblemVisualAssets" a ON a."ProblemId"=r.id AND a."Scope"=v.key
       AND ((a."Locale"='ar' AND a."Sha256"=v.value->>'SourceArSha256')
         OR (a."Locale"='en' AND a."Sha256"=v.value->>'SourceEnSha256'))
       AND a."ContentFingerprint"=r.payload->>'SourceFingerprint'
     WHERE r.kind='Problems') <> 836
 THEN RAISE EXCEPTION 'NL-v037 target visual source mismatch'; END IF;
END $$;
DROP VIEW incoming_rows;
COMMIT;
