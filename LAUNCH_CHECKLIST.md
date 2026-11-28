# MathSuper — Launch gates / شروط الجاهزية
2026-11-28. Owner approved parallel risk work, not authorization to purchase/migrate/launch. Each checkbox requires evidence and date. Keep current public production link until approved cutover; no extra public QA environment.

## A — development, now
- [ ] Complete feature scope and bank quality; reconcile actual counts, audit math and translations.
- [ ] Verify end-to-end AR/EN and RTL; all roles/entitlements, mobile and web.
- [ ] Run code/security dependency audit and authorization negative tests.
- [ ] Design data minimization and child privacy flows; document licenses.
- [ ] Verify actual production performance; preserve all required features.
- [ ] Centralize documentation and independently back up code/signing identity.
- [ ] Finish MathSuper visible-name audit, actual visual QA, signed mobile artifact; preserve original mark and identifiers.

## B — VPS provisioning and migration, only after owner authorization
- [ ] Verify domain availability/fees/renewals and purchase; verify DNS and TLS.
- [ ] Harden VPS, reproducible Compose, internal DB, Cloudflare, firewall and secrets.
- [ ] Test encrypted offsite backups and restore on isolated DB, measure RPO/RTO.
- [ ] Verify database parity, counts/sequences/assets, auth and mail; plan rollback.
- [ ] Approve freeze/cutover, monitor, verify legacy clients; keep old infrastructure until safe.

## C — formal launch acceptance (before promotion to students)
- [ ] Resolve critical/high risks or record justified authorized residual acceptance where appropriate; no unlawful processing or unresolved critical security/privacy issues.
- [ ] Test live flows, real devices, signed app update, Google sign-in and email, all paid/free rules.
- [ ] Isolated capacity/load tests and production smoke; monitor real p95.
- [ ] Evidence of backup restore, incident response and security review.
- [ ] Legal clearance review and privacy/terms/Play policy checks per LEGAL_COMPLIANCE.md.
- [ ] Owner sign-off and one verified public production URL.

## D — growth / monetization
- [ ] Legal/tax/payment and consumer terms before paid sales; ads only with approval.
- [ ] Monitor engagement, quality and costs; scale by measured resource need.
- [ ] Reassess trademark registration timing; proposed 2028, earlier if warranted.
- [ ] Review risk register at releases and when market/product changes.

## Current engineering checkpoint
Backend PR #229 merged (7a6c79202d6301d04f0fdeac44a71cc22dade1f8), all six PR checks successful. Frontend PR #152 merged (303211255f2c0d2c9ff9e7bbd351641d33940a56), three PR checks successful. Mobile PR #119 merged (694f266d470de894432a33dca33d16db52921c25), four PR checks successful; signed release was skipped on PR and requires main workflow evidence. Deployment/real device acceptance must be separately verified. Repository rename, domain purchase, migration, backups and legal clearance are not completed by this document.
