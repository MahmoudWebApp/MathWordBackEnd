# MathSuper dependency security review — 2026-11-28

## Confirmed source inventory
- Backend: MathWorldAPI.csproj targets net9.0, EF Core and JWT bearer 9.0.0, PostgreSQL provider 9.0.0.
- Web: package.json pins Next.js 15.1.11, React / React DOM 19.0.0, eslint-config-next 15.1.11. The January 2026 Next.js advisory GHSA-h25m-26qc-wcjf lists 15.1.12 as patched in that series; additional October/November advisories require later patches.
- Mobile: pubspec.yaml and pubspec.lock, Flutter CI 3.38.10; review locked direct and transitive package advisories and test signed Android release.

## Release blockers / proposed sequence
1. Urgent web remediation: resolve latest supported patched 15.x release from registry, cross-check current official advisories; align eslint config and compatible React versions. Regenerate pnpm lock with pinned toolchain. Verify frozen install, typecheck, build, Arabic/English routing, responsive tests, auth, math rendering, reports. Prefer smallest safe upgrade, no major changes without compatibility tests.
2. .NET 9 reached end of support on 2026-11-10 per Microsoft. Upgrade to .NET 10 LTS before launch/VPS: align SDK/runtime Docker images, CI, project targets, EF/Npgsql/JWT versions, migration tooling; test existing database schema on disposable PostgreSQL, signed-client compatibility, API auth, email, exports and performance. No production DB migration without verification and authorization.
3. NuGet, pnpm, Dart advisory checks; record advisories and remediation. Audit output not yet verified. Do not interpret stale-package count as vulnerability count. Do not suppress advisories solely to pass checks.
4. Preserve production URLs and compatibility, avoid untested upgrades and secrets in source, verify deployment independently after merge.

## Sources (official / maintainer)
- https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core
- https://github.com/vercel/next.js/security/advisories/GHSA-h25m-26qc-wcjf
- https://github.com/vercel/next.js/security/advisories
- https://nextjs.org/support-policy
- https://dart.dev/tools/pub/security-advisories

Status: inventory and workflow preparation, not remediation or clean audit evidence. No live exploit tests or production data changes.
