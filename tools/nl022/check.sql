-- Disposable database only. All changes below roll back.
\set ON_ERROR_STOP on
BEGIN;
DO $$
BEGIN
 IF (SELECT count(*) FROM mathsuper_nl.content) <> 7080 OR
    (SELECT count(*) FROM mathsuper_nl.content WHERE blocked) <> 1660 OR
    (SELECT count(*) FROM mathsuper_nl.content WHERE kind='Problems') <> 6654 OR
    EXISTS (SELECT FROM mathsuper_nl.approved_content) OR
    EXISTS (SELECT FROM mathsuper_nl.content WHERE kind='Problems' AND
      (SELECT count(*) FROM jsonb_object_keys(payload->'Options')) <> 4) OR
    (SELECT count(*) FROM mathsuper_nl.content WHERE kind<>'Problems' AND payload->>'Description' IS NULL) <> 104
 THEN RAISE EXCEPTION 'Unexpected staging inventory'; END IF;
 BEGIN
   UPDATE mathsuper_nl.content SET approved=true WHERE blocked;
   RAISE EXCEPTION 'Held records could be approved';
 EXCEPTION WHEN check_violation THEN NULL;
 END;
 UPDATE mathsuper_nl.content SET approved=true WHERE kind='EducationalStages';
 IF (SELECT count(*) FROM mathsuper_nl.approved_content) <> 4
 THEN RAISE EXCEPTION 'Unexpected approved records'; END IF;
END $$;
ROLLBACK;
