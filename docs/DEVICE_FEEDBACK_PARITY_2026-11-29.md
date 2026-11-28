# MathSuper — device feedback and web/mobile parity
Owner feedback 28–29 November 2026. Active acceptance checklist; no item is done merely because a PR exists.
- PERF: notebook API latency, archive/restore and counts, favorite/solved regression, retain current speed. Diagnose before changing queries.
- RESET: restore topic and grade reset with confirmation, preserve other grades, lifetime points, favorites, certificates and audit history. Do not bypass track isolation.
- UI: bare gold star and points (no background or outline); shared gradient titles; gray social icons with gradient interaction; retain stage colors; spacing/safe area/footer, light/dark and skeletons.
- SOL: wider scrollable result dialog, X not redundant Close, better Back/Next, red PDF and blue Word, celebrate BEFORE result on newly correct answer only (both web and mobile), respect reduced motion, preserve hints and solution.
- EXAM: existing custom exams, do not rebuild; grade/category color and spacing, progress separated from question, automatic final grading, no ordinary manual finish button, retry on network failure, show result/certificate when eligible. Preserve history and entitlement.
- CERT: shared professional branded PDF, grade/category accent, name/result/date/verification, PDF download/save, print/share where supported; render both languages and long names.
- REP: existing authorized student PDF/XLSX and print parity; language from current UI, NO language dialog; scope/entitlement and busy state preserved. Check admin exports too where applicable.
- QA: test Arabic/English, light/dark, web/mobile, actual physical signed APK, API security and latency; add every item to tester workbook. Existing open frontend PR 156 must be reconciled. Release one signed APK on latest main only after CI, merge and production checks.
- Current candidate PRs: mobile #121 and web #157; certificate PR to follow. Not merged, not deployed, not physical-device verified. This checklist does not supersede other active delivery ledger tasks.
