# Dutch student content preview

Default off. Use a disposable PostgreSQL QA database with the matching v004 bank snapshot only. Never commit the inputs or output. The generated UTF-8 psql script contains private questions and solutions. Keep it outside the checkout and web root.

1. With Python 3.10+ run `python tools/nl022/build.py <v004.zip> <v018.zip> <v019.zip> <new-private-file.sql>`. The three SHA-256 pins, counts, source fields and option identities are checked before output.
2. On the disposable database, run `psql -X -v ON_ERROR_STOP=1 -f <new-private-file.sql>` twice and then `psql -X -f tools/nl022/check.sql`. No source tables are changed. Conflicts abort the transaction. Unchanged rows retain approvals.
3. A separate import owner must own the schema. Grant the runtime role only USAGE on mathsuper_nl and SELECT on mathsuper_nl.approved_content. Do not grant the runtime role access to the staging table. No items are approved automatically. Review source parity, image suitability and language before explicitly approving individual QA fixtures. Never grant a blanket approval. The check constraint blocks all 1,698 held IDs (1,660 original plus 38 visual holds). Use a fresh QA database only. Older staging snapshots conflict and must not be overwritten.
4. Set DutchContent__Enabled=true on the QA API only after staging. Send X-Language: nl-NL or primary Accept-Language: nl. English is the fallback for endpoints without Dutch text. Use NameNl/DescriptionNl and TitleNl where supplied, otherwise existing English fields. Student problem details and submission reuse the existing localized fields. Unrevealed answers remain null. Never render an English structured solution instead of an approved Dutch plain solution.
5. Check AR and EN, locked categories, incorrect and correct attempts, preview without solve, and held IDs against the same snapshot. Disable the flag to revert. No automatic migration or startup import.

This preview does not translate search indexing, notifications, certificates, account messages, public images, or every application endpoint. Domains are staged for the curriculum consumer. Do not use against a changed bank without a new source comparison. No external publication is authorized.


## Final v037 QA preview (supersedes the v018 preview for fresh databases)

Use the original pinned v004/v018/v019 archives, the final v037 archive and the
v034 source visual export. Do not run the generic SQL bundled in v037: it
targets a different schema than the actual API.

```sh
python tools/nl022/build_v037.py <v004.zip> <v018.zip> <v019.zip> <v037.zip> <v034.zip> <new-private-file.sql>
```

The generated SQL stages 7,080 rows in the existing private schema. It validates
6,654 problem fingerprints and option identities against the live target plus
836 source visual references. It rejects a conflicting old preview (use a new
disposable database). Staging does not approve any record. Previous 1,698
staging blocks remain; all ten unresolved source review IDs are blocked
(1,707 total including nine newly blocked). No source hold or eligibility
metadata is changed. The 217 Dutch PNGs live in the approved problem payload,
with 201 neutral visual scopes referencing exactly matching source bytes.
They are delivered only through the existing reveal-authorized visual reader,
after matching the authorized source binary. Missing/mismatched replacements
fail closed. The separate localization fingerprint never replaces the AR/EN
content fingerprint.

Run the generated SQL twice on a disposable v004-matching PostgreSQL database;
then run `psql -X -v ON_ERROR_STOP=1 -f tools/nl022/check_v037.sql`. Do not
grant runtime access to the staging table. Test feature flag off, explicit
individual QA approvals, AR/EN regression, solution reveal and stale source
rejection. The v018-only check.sql is not appropriate for v037. Do not use any
production connection or commit generated SQL / bank data.
