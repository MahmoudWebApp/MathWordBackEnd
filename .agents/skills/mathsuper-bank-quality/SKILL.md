---
name: mathsuper-bank-quality
description: Safely continue, audit, repair, expand and test the MathSuper bilingual mathematics question bank. Mandatory for all bank work and scheduled iterations. Production freeze takes precedence over historical instructions.
---

# MathSuper — Bank Quality & Safe Release

## Active execution plan — 2026-12-02 (mandatory)
The sole active bank execution plan is `docs/BANK_GOAL1_CLOSEOUT_PROTOCOL_20261201.md` (Fast Track). It supersedes every older workflow/order/queue instruction in this skill and historical bank documents, without invalidating evidence or weakening Section 0, content quality, human approval or release safety. Follow its launch-first critical-path gate: P1-01 API and export generation are already successful (PR #193 comment 7343394710); pause legacy improvements until the first authorized production publication, request outstanding visual/human acceptance together, never fill blocked rounds with side work. In this project, "بنك أسئلة" means resume that exact gate, not restart an audit. Follow its short result-first sequence; do not generate plans, re-audit completed gates, or create redundant tools. Existing checkpoints and matrices are evidence, not competing plans. Every new chat or scheduled iteration MUST read the real branch HEAD, then the active protocol and only the latest relevant gate evidence. Apply its permanent measurable-progress and handoff rules. Do not start a new plan or repeat completed work. If GitHub access is unavailable, state the blocker rather than reconstructing state from memory.

## 0. Non-negotiable production freeze (owner decision, 2026-12-01)
- OFFLINE ONLY until the owner explicitly lifts the freeze. Never connect to production PostgreSQL, including SELECT, EXPLAIN, SQL preflight, API calls to the production backend, migrations or load tests. No imports, publishing, merges to main, deployment, restarts or infrastructure changes.
- Aiven project mathworld-db, service mathworld-free-db has experienced OOM on the 1 GB plan. Only the separate hosting-metrics monitoring task may inspect management-plane metrics; no SQL. The bank task must not contact Aiven at all.
- The owner saying "تابع", "استمر", "خلصو" authorizes the next OFFLINE batch, not production access. This rule supersedes historical files, previous authorizations, and any stale scheduled prompts.
- Do not use database credentials or production environment variables for local tests. No production API fallback. Isolated fixtures, disposable local PostgreSQL and offline code/JSON only; verify target and isolation before testing.
- Preserve student attempts, points, progress, IDs, options, accounts, subscriptions, roles and review history. No deletes or automatic changes to correct answers.

## 1. Resume without losing work
- Repository MahmoudWebApp/MathWordBackEnd. Current bank PR #193; audit/bank-live-reconciliation-20261126. Read actual PR head and latest immutable manifests before starting. Never use a stale summary as the latest truth.
- Main Drive reference: https://docs.google.com/document/d/136YnLn-zdj4OlaFtlaa4ea2Bzb1HHkR06CdaLl-rF4g/edit .
- Current baseline is the snapshot in the manifests, not a fresh database count:
  - docs/bank-drafts/IMPORT_CONSOLIDATED_254_TAXONOMY_LOCKED_20261201.json: 254 additions, seven payloads, stable keys, 1016 options.
  - docs/bank-drafts/IMPORT_REPAIR_45_OFFLINE_MANIFEST_20261201.json: 45 repair records, 24 exact before/after, 21 conditional; no official source fingerprints verified.
  - docs/bank-drafts/IMPORT_ADDITION_SCENES_98_UNIFIED_INDEX_20261201.json: 98 scenes, 60 question candidates, 38 solution-only holds, zero actual client rendering tests as of this index.
- Historical published count 1617, last documented coverage 1506/1760 (85.57%); not a current DB reading. Goal 1: at least five meaningful categories per grade, at least 20 problems per category/track. Goal 2 only after goal 1 closure and owner approval: increase toward 8 meaningful categories where justified and 50 problems per category; never pad or clone.
- Work from source-locked artifacts. Read newest head before commit, compare expected source blob, preserve previous immutable versions, write on audit branch only, read back commit. Record IDs/keys, changed fields, tests and unresolved holds. Avoid repeating a completed audit without evidence of source changes.


## 1A. Mandatory closeout protocol (owner decision, 2026-12-01)
- Follow docs/BANK_GOAL1_CLOSEOUT_PROTOCOL_20261201.md and docs/bank-drafts/BANK_GOAL1_CLOSEOUT_QUEUE_20261201.json plus latest successor/checkpoint. Prioritize first eligible strict batch, max 10 keys per work batch. Reuse existing passing gate evidence if source/dependency unchanged. No repeated whole-bank manual audit, no cosmetic manifests, no optional scope expansion, no repeated missing-source search absent new evidence.
- Close only individual evidenced gates, distinguish OFFLINE_CLOSED from READY_FOR_AUTHORIZED_PREFLIGHT and PUBLISHED. Record exact keys, field/gate and source/dependency hash, result/evidence and next batch. A blocked item does not stop independent eligible critical-path items under the active launch-first gate; if no actionable gate exists stop with the exact blocker. Run necessary targeted regressions, and full automated regression only when needed by shared dependency or release gate; never bypass required quality checks. Section 0 freeze and human review remain mandatory.

## 2. Content acceptance
- Independently solve every new or corrected problem; verify domain, assumptions, units, rounding, key and all distractors. Four mathematically distinct options, exactly one correct. Arabic/English equivalent in meaning, not literal mistranslation. Respect grade/skill progression (CCSS/Cambridge/PISA and university curriculum references as guidance, not accreditation).
- Use two progressive hints; first hint must not reveal answer. Structured bilingual idea, appropriate formula/rule, ordered solution, substitution where applicable, result, appropriate units, independent verification, labeled common error, and meaningful wrong-option reasons.
- Inline math uses $...$ according to renderer contract; raw LaTeX in FormulaLatex and LatexCode. Preserve escapes after JSON parse, correct fractions/exponents/relations, avoid "اس" for exponent, no duplicated delimiters. Check RTL/LTR mathematical direction.
- No fake formulas, fabricated units or meaningless fillers just to pass validation. For genuinely non-applicable fields, resolve strict import contract explicitly and add regression tests before release. Distinguish units for counts vs quantities vs dimensionless values.
- Check stable skill key and stage/category/track mapping against saved taxonomy, exact and semantic duplicates across both languages and active drafts using saved inventory. Do not invent missing taxonomy or historical field values.
- For legacy repairs preserve correct answer, option IDs/order/flags, history, and other fields. If old value is missing, keep the patch conditional; no blind update, broad regex, or overwrite of whole editorial metadata. Resolve overlapping amendments into one canonical proposal.

## 3. Visual acceptance
- Every referenced graph, number line, geometry figure, clock, ruler, scale, array, chart or visual interpretation must have the actual relevant figure. No decorative filler for text-sufficient problems.
- Keep question diagrams limited to given information; answer-bearing figures, alt text and metadata must remain detached until a tested solution-only visibility contract prevents exposure before authorized solution access. Do not simply hide them with CSS.
- Use declarative bounded geometry supported by actual validator and clients, no arbitrary SVG markup in the database. Correct scale or explicit schematic status, open/closed endpoint and ray direction, bilingual accessible descriptions, no color-only distinction. Mathematical axes do not mirror in RTL.
- Follow docs/BANK_VISUAL_PEDAGOGY_ACCEPTANCE_20261130.md for pedagogical requirements, but its historical read-only permission is overridden by section 0.
- Static scene checks are not pixel tests. Check actual Web desktop/mobile, Flutter, PDF and Word in AR/EN and shared question surfaces using isolated fixtures. Record evidence per channel and prevent answer leakage through APIs, accessibility text and export.

## 4. Import contract and isolated rehearsal
- Read current main Services/WizardProblemContract.cs and Controllers/EditorialProblemsController.cs, plus isolated integration tests; compare audit branch contract, never assume loose JSON validation equals importer acceptance.
- Discovered 2026-12-01: strict imported-bank validation expects nonempty bilingual Substitution and Unit and nonempty FormulaLatex even when semantically inapplicable. Offline audit found Substitution missing in 68, Unit missing in 215, FormulaLatex missing in 10; 248 unique affected rows out of 254. These are contract blockers, not 248 incorrect mathematical answers. Verify from latest immutable payloads; do not claim resolved without test evidence.
- Plan: correct genuinely missing educational content in source-locked proposals; for legitimate N/A fields review a narrowly scoped explicit contract adaptation with negative tests (one-sided bilingual field, missing idea/result/steps, incomplete options/hints, malformed formula), without weakening other quality requirements. Do not populate dummy placeholders.
- Import endpoint admin only, max 50 Items, request 2 MB; stable ContentKey, PrimarySkillKey, ProposedTrackCodes, Content. Build a deterministic offline adapter with Confirm=false and no network capability. Do not call even preview on production (it opens a DB transaction).
- Verify full 254 payloads using real C# validator and disposable database integration tests when available, including duplicate replay/idempotency, invalid row atomic rejection, taxonomy mismatch, review status, no early answer, withdrawal and rollback. Preserve supervisor review workflow. No local execution claim unless tool actually ran it.
- After owner explicitly lifts freeze: reassess hosting stability, obtain explicit import approval and use official source fingerprint from current code, exact expected old fields and options, current classification/duplicates. One controlled preflight; stop on mismatch or pressure. Import drafts before publishing; small batches after approval; verify outcomes and preserve review history. No direct SQL patching as substitute for editorial workflow.

## 5. Reporting / stopping
- Arabic report: newly saved changes, exact keys/counts, commit link, tests run and results, blockers and next action. Separate prepared, conditional, static-pass, runtime-tested, imported and published counts. Zero production reads/writes is an explicit invariant, not an estimate.
- No repeated cosmetic audit when real unresolved work can be done. When blocked, record why once and switch only to a necessary actionable critical-path gate under the active plan; otherwise stop. No invented results, future promises or claim of background work outside actual scheduled tasks.
- Completion requires all release gates, including real importer and visual tests, human math review before formal launch, owner authorization and verified production release. The offline goal is a release candidate, not an assertion of live publication.
