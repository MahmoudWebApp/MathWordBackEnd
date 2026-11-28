# MathSuper — Risk register / سجل المخاطر
Owner-approved planning direction, 2026-11-28. Not a compliance certification or evidence that controls are deployed. Review each release and before public launch; assign owners and record evidence, residual risk and acceptance. H=high, M=medium, C=critical. All controls below are open for verification unless evidence recorded.

| ID | Risk | Priority | Control / evidence required | Gate |
|---|---|---|---|---|
| R01 | Loss of production data or ransomware | C | Daily encrypted PostgreSQL backups, off-server Drive, offline key/copy; restore rehearsal with measured RPO/RTO | VPS / launch |
| R02 | VPS outage, disk exhaustion, single point of failure | H | Health alerts, disk/DB monitoring, documented restore and rollback, capacity thresholds | VPS |
| R03 | Account or admin compromise | C | MFA on GitHub, registrar, hosting, Google and admin; least privilege, recovery drill, revoke sessions | development / launch |
| R04 | Secrets exposed | C | Secret scans, environment injection, rotation procedure; never commit secrets, student data or signing key | development |
| R05 | Signing identity lost | C | Encrypted independent keystore backup and verified recovery; preserve app ID and signing continuity | launch |
| R06 | Slow queries or load | H | Realistic isolated load test, p95 targets, pagination, indexes, cold/warm measurement; no live stress on constrained DB | development / launch |
| R07 | Domain expiry / DNS takeover | H | MFA, registrar lock, auto-renewal and payment alerts, DNS records backup, verified TLS | VPS |
| R08 | Loss of GitHub or AI account | H | Independent repository mirror/archive, documented restore, START_HERE and ledger | development |
| R09 | Trademark conflict | H | Search exact and similar names in target territories; specialist clearance if needed before public launch; no guarantee from domain availability | launch |
| R10 | Copyright / licensing | H | Original questions, rights provenance for artwork/fonts/audio/video and dependencies; no copying textbooks | development |
| R11 | Children's privacy / unlawful data processing | C | Determine age and jurisdiction, lawful basis and guardian consent when required, data minimization, retention/deletion, data rights, vendor review | development / launch |
| R12 | Store rejection / unsuitable ads | H | Verify current Google Play Families and Data safety requirements; truthful disclosures, no ads without approval, no unauthorized checkout | launch / monetization |
| R13 | Payment, tax and consumer obligations | H | Determine legal entity/tax residence/market, terms, cancellation/refunds and payment policy before paid sales | monetization |
| R14 | Wrong math or misleading certificates | H | Editorial review and reproducible solution checks; certificates of achievement only, no accreditation claims | development / launch |
| R15 | Social account loss / copyright strikes | H | MFA/recovery and licensed content; independent asset archive; backup marketing channels | launch |
| R16 | Unsustainable acquisition costs / low revenue | M | Validate retention and costs before paid ads; no guaranteed income forecasts | growth |
| R17 | Email delivery / auth failure | H | Actual delivery, OAuth device test, quotas/retry, verified DNS/mail configuration | launch |
| R18 | Unsafe data migration or downtime | C | Consistent dump, restore drill, counts/sequences/assets, cutover freeze, rollback and old client compatibility | VPS |
| R19 | Single maintainer dependency | H | Reproducible deploy, handoff, runbooks, secure recovery access, independent copies | development |
| R20 | Authorization / entitlement bypass | C | API-level object and role checks, negative tests, no private cache or sensitive logs | development / launch |

Trademark timing: owner considers deferring registration about two years (2028), not a promise or legal clearance. Reassess earlier if launch geography, risk or revenue changes. Netherlands/Benelux and UAE are candidates; legal residence/entity, fees, eligibility and current laws must be verified. No purchase or registration authorized here. See LEGAL_COMPLIANCE.md.
