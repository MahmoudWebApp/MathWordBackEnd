\set ON_ERROR_STOP on
BEGIN;
SET LOCAL search_path = pg_catalog, pg_temp;
CREATE SCHEMA IF NOT EXISTS mathsuper_nl;
REVOKE ALL ON SCHEMA mathsuper_nl FROM PUBLIC;
CREATE TABLE IF NOT EXISTS mathsuper_nl.content (
    kind text NOT NULL,
    id integer NOT NULL,
    blocked boolean NOT NULL,
    payload jsonb NOT NULL,
    approved boolean NOT NULL DEFAULT false,
    PRIMARY KEY (kind,id),
    CHECK (kind <> 'Problems' OR blocked OR (id <> 11671 AND NOT (payload->'ImageFlags' ?| ARRAY['ASSET_PLACEHOLDER_BINARY_PENDING','TEXT_IN_IMAGE_LOCALIZATION_REQUIRED']))),
    CHECK (NOT (blocked AND approved))
);
REVOKE ALL ON mathsuper_nl.content FROM PUBLIC;
CREATE TEMP TABLE incoming(kind text,id integer,blocked boolean,hexdata text,PRIMARY KEY(kind,id)) ON COMMIT DROP;
COPY incoming FROM STDIN;
