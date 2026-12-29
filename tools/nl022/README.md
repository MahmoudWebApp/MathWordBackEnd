# Dutch student content preview

Default off. Use a disposable PostgreSQL QA database with the matching v004 bank snapshot only. Never commit the inputs or output. The generated UTF-8 psql script contains private questions and solutions. Keep it outside the checkout and web root.

1. With Python 3.10+ run `python tools/nl022/build.py <v004.zip> <v018.zip> <v019.zip> <new-private-file.sql>`. The three SHA-256 pins, counts, source fields and option identities are checked before output.
2. On the disposable database, run `psql -X -v ON_ERROR_STOP=1 -f <new-private-file.sql>` twice and then `psql -X -f tools/nl022/check.sql`. No source tables are changed. Conflicts abort the transaction. Unchanged rows retain approvals.
3. A separate import owner must own the schema. Grant the runtime role only USAGE on mathsuper_nl and SELECT on mathsuper_nl.approved_content. Do not grant the runtime role access to the staging table. No items are approved automatically. Review source parity, image suitability and language before explicitly approving individual QA fixtures. Never grant a blanket approval. The check constraint blocks all 1,660 distinct held IDs.
4. Set DutchContent__Enabled=true on the QA API only after staging. Send X-Language: nl-NL or primary Accept-Language: nl. English is the fallback for endpoints without Dutch text. Use NameNl/DescriptionNl and TitleNl where supplied, otherwise existing English fields. Student problem details and submission reuse the existing localized fields. Unrevealed answers remain null. Never render an English structured solution instead of an approved Dutch plain solution.
5. Check AR and EN, locked categories, incorrect and correct attempts, preview without solve, and held IDs against the same snapshot. Disable the flag to revert. No automatic migration or startup import.

This preview does not translate search indexing, notifications, certificates, account messages, public images, or every application endpoint. Domains are staged for the curriculum consumer. Do not use against a changed bank without a new source comparison. No external publication is authorized.
