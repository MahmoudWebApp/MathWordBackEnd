CREATE TEMP VIEW incoming_rows AS
SELECT kind,id,blocked,convert_from(decode(hexdata,'hex'),'UTF8')::jsonb AS payload FROM incoming;
LOCK TABLE mathsuper_nl.content IN SHARE ROW EXCLUSIVE MODE;
INSERT INTO mathsuper_nl.content(kind,id,blocked,payload)
SELECT kind,id,blocked,payload FROM incoming_rows ON CONFLICT DO NOTHING;
DO $$
BEGIN
 IF (SELECT count(*) FROM incoming) <> 7080 OR
    (SELECT count(*) FROM incoming WHERE blocked) <> 1660 OR
    (SELECT count(*) FROM mathsuper_nl.content) <> 7080 OR
    EXISTS (SELECT kind,id,blocked,payload FROM mathsuper_nl.content EXCEPT SELECT * FROM incoming_rows)
 THEN RAISE EXCEPTION 'NL-022 incomplete import or conflicting snapshot'; END IF;
END $$;
CREATE OR REPLACE VIEW mathsuper_nl.approved_content AS
 SELECT kind,id,payload FROM mathsuper_nl.content WHERE approved AND NOT blocked;
REVOKE ALL ON mathsuper_nl.approved_content FROM PUBLIC;
DROP VIEW incoming_rows;
COMMIT;
