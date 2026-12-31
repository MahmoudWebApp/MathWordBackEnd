# Dutch content — NL-v054 final closure preview

Default off. Extends the `tools/nl022` v037 preview with the closed v054 bank. No bank
data lives in Git: the private NL-v054 package carries the bank, the cumulative delta,
the staging/overlay SQL and the evidence. This directory only pins the contract.

## What changed after v037

- Text: the NL-v048 corrections (65 rows), the media48 delta (903 rows), the NL-v053
  corrections (332 problems; options, keys and holds untouched) and the owner-approved
  wording of problem 9917 (key 3). Every change is recorded with before/after texts and
  fingerprints in `corrections-v054.jsonl`.
- Descriptions: the NL-v051 labels for the four recovered diagrams and the v050 diagram
  descriptions of the owner review set (448 problems). Descriptions that were never
  packaged keep their verified v037/v048 text (see the package report for the 929 ids).
- Visuals: 616 further `(problem, scope)` visuals over the v037 418 — media48 (155),
  runtime48 (370 + the corrected recurrence 9609), NL-v051 (4) and NL-v052 (86, of which
  51 reuse an identical source image). Final inventory inside `mathsuper_nl.content`:
  781 Dutch PNG payloads and 252 neutral reuses (`PngBase64 IS NULL`).

## Contract

`check_v054.sql` is the official v037 check with only the two inventory numbers updated
(217 → 781 Dutch, 201 → 252 neutral); every other line is byte-identical to
`tools/nl022/check_v037.sql`. It asserts 7,080 rows / 1,707 blocked / 6,654 problems,
zero automatic approvals, that a held record cannot be approved, that the approved view
hides a stale source, and it always rolls back.

Problem 11671 stays blocked by the CHECK constraint even with empty `ImageFlags`
(SQLSTATE 23514). Do not run `release-approval-order-v048.sql`: it lists 11671. The
owner-executed `release-approval-order-v054.sql` carries 448 individually fingerprinted
statements and never touches 11671.

## Procedure (disposable QA database only)

1. Build the bank and the staging SQL from the pinned private inputs with the package
   scripts (`nl054_build_bank.py`, then `nl054_bank_rehearsal.py --skip-api`). The staging
   script is the official v037 `02-stage` with every problem row carrying the final
   text, descriptions and localized fingerprint.
2. `psql -X -v ON_ERROR_STOP=1 -f 01-source-fixtures.sql`, then the staging script twice,
   then `psql -X -v ON_ERROR_STOP=1 -f tools/nl054/check_v054.sql` after the visual
   overlay. The overlay (`overlay-private-v054.sql`) guards every row on both
   fingerprints, refuses to touch 11671 and never changes `blocked`/`approved`.
3. Approve individual QA fixtures only. Set `DutchContent__Enabled=true` on the QA API
   only after staging; a Dutch request without the flag keeps the Arabic default.
4. Rehearse the release order inside a transaction and roll back before any real use.

## Rollback

- Instant: set `DutchContent__Enabled=false` — every Dutch request falls back to the
  existing Arabic/English responses; nothing else changes.
- Staging: `rollback-v054.sql` restores the backup of `mathsuper_nl.content` taken before
  the v054 import, or re-run the previous pinned staging script on a fresh disposable
  database. Source tables are never written by any of these scripts.
