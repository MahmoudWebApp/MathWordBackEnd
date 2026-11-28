# MathSuper — Security audit checklist
Planned, not audited. Record test result, scope, commit, date, redacted evidence and remediation for each control.
- [ ] Threat model public site, learner, admin, APIs, auth, email, exports, storage, CI and backups.
- [ ] Role/object/entitlement isolation, unauthorized direct endpoints, IDOR, injection, XSS/CSRF/CORS, rate limit, session expiry, password reset/verification and abuse defenses.
- [ ] Dependency and secret scans; patch policy; no sensitive logs, exports or shared caching of private content.
- [ ] MFA and recovery for provider accounts, least privilege, secrets rotation, protected main and CI permissions.
- [ ] VPS TLS/origin restrictions, firewall, SSH, internal DB, monitoring and incident response.
- [ ] Data minimization, retention/deletion and child privacy controls as applicable.
- [ ] Evidence-based sign-off; do not label security complete based on checklist alone.
