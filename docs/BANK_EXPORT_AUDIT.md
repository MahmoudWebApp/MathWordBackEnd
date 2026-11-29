# MathSuper — certificate and problem-export release gate

## Confirmed evidence (2026-11-29)

- Backend commit `a8e57d9b8d9d645ca898f069b48101afa1486c98`: seven GitHub Actions workflows passed. The PDF regression workflow (46269720667) confirmed 132 representative bilingual problem-export cases, plus the Euclidean algorithm regression. All four synthetic exam/completion certificates were one A4 landscape page and their actual printed QR images decoded to the expected verification URL.
- Web PR #160 and Flutter PR #125: three and four successful workflows, respectively. These are CI results, not production-device acceptance.
- Read-only Aiven inventory: 1,617 problems; no missing bilingual solutions, required labels, stage/category relationships, invalid option counts or oversized question/solution fields. 108 command patterns were inventoried, including apparent control words after matrix row separators. This does not prove every expression renders.

## Full-bank export audit (required before declaring all content exportable)

Use an authorized machine with .NET 10 SDK and a dedicated PostgreSQL read-only credential. Inject the connection string into `MATHSUPER_EXPORT_AUDIT_CONNECTION` securely, outside repository files and chat; require verified TLS. Never use a production writer or print the connection string. Run from the backend repository at the candidate revision:

```sh
dotnet run --project tests/MathWorld.PolicySmoke/MathWorld.PolicySmoke.csproj -c Release -- --audit-bank-exports
```

The audit opens a read-only repeatable-read transaction, reads question/solution/options/diagram data only, closes the connection before rendering, and renders both formats in both languages sequentially. It reports only problem identifiers, format/language, exception type, totals and exit status. It does not write to Aiven or publish bank content. The expected snapshot count is 1,617 problems / 6,468 documents; reconcile with the actual count if the bank grows. Exit 0 and zero affected problems are required. Do not weaken authorization or replace unsupported math with missing content to make tests pass.

## Remaining acceptance

- Full-bank rendering has not yet been executed. Run the command above on an authorized host. Review failures and rerun.
- Inspect representative PDF/Word outputs visually, including Arabic RTL, English LTR, mathematical notation and complete question/solution/options; verify the QR with an issued test certificate and the public verification endpoint.
- Confirm authenticated Premium exports after a correct solve on the production web and signed Android application; test Free and unsolved denial. No production deployment or APK signing is claimed by this document.
- Keep draft bank work separate from application release. No bank writes or publishing as part of this audit.
