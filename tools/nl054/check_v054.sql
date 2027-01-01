-- Disposable database after a fresh v037 import, before approving any records.
\set ON_ERROR_STOP on
BEGIN;
DO $$
DECLARE fixture integer;
BEGIN
 IF (SELECT count(*) FROM mathsuper_nl.content) <> 7080 OR
    (SELECT count(*) FROM mathsuper_nl.content WHERE blocked) <> 1707 OR
    (SELECT count(*) FROM mathsuper_nl.content WHERE kind='Problems') <> 6654 OR
    (SELECT count(*) FROM mathsuper_nl.content WHERE approved) <> 0 OR
    (SELECT count(*) FROM mathsuper_nl.content c CROSS JOIN LATERAL jsonb_each(c.payload->'Visuals') v
     WHERE c.kind='Problems' AND v.value->>'PngBase64' IS NOT NULL) <> 781 OR
    (SELECT count(*) FROM mathsuper_nl.content c CROSS JOIN LATERAL jsonb_each(c.payload->'Visuals') v
     WHERE c.kind='Problems' AND v.value->>'PngBase64' IS NULL) <> 252
 THEN RAISE EXCEPTION 'Unexpected v054 staging inventory'; END IF;
 BEGIN
   UPDATE mathsuper_nl.content SET approved=true WHERE blocked;
   RAISE EXCEPTION 'Held records could be approved';
 EXCEPTION WHEN check_violation THEN NULL;
 END;
 UPDATE mathsuper_nl.content SET approved=true WHERE kind='EducationalStages';
 IF (SELECT count(*) FROM mathsuper_nl.approved_content) <> 4
 THEN RAISE EXCEPTION 'Unexpected approved records'; END IF;
 -- Explicit fixture approval; this transaction is always rolled back.
 SELECT min(id) INTO fixture FROM mathsuper_nl.content WHERE kind='Problems' AND NOT blocked;
 UPDATE mathsuper_nl.content SET approved=true WHERE kind='Problems' AND id=fixture;
 IF (SELECT count(*) FROM mathsuper_nl.approved_content WHERE kind='Problems') <> 1
 THEN RAISE EXCEPTION 'Unexpected eligible fixture visibility'; END IF;
 UPDATE mathsuper_nl.content SET payload=jsonb_set(payload,'{SourceFingerprint}','"stale"')
 WHERE kind='Problems' AND id=fixture;
 IF EXISTS (SELECT FROM mathsuper_nl.approved_content WHERE kind='Problems' AND id=fixture)
 THEN RAISE EXCEPTION 'Stale source fixture was visible'; END IF;
END $$;
ROLLBACK;
