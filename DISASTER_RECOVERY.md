# MathSuper — Disaster recovery plan
Design only; no backup job or recovery test claimed. Proposed targets RPO <=24h and RTO <=4h, subject to measurement.
- Daily consistent encrypted PostgreSQL dump, necessary globals, configs and assets; upload via rclone to dedicated Google Drive. Proposed 7 daily/4 weekly subject to capacity; weekly VPS provider backup after verifying actual plan.
- Store encryption keys, credentials, Android signing keystore and recovery codes separately and securely; no secrets or student dumps in GitHub. Independent offline copy; Drive is not immutable.
- Alert on failed job, stale backup, quota and disk pressure; record checksums, date, versions and restore instructions.
- Restore to isolated database with compatible versions/extensions; validate counts, sequences, access controls, sample login and exports. Measure recovery time and data loss; remove test data securely.
- Incident: stop unsafe writes, scope incident, preserve evidence, recover from trusted backup, rotate affected credentials, verify service and legal notification duties, document lessons.
- Migration rollback: avoid split-brain writes, preserve old service/data until owner-approved verified cutover, keep compatible old clients.
