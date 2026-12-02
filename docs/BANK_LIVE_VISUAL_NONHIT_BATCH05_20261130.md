# MathSuper — non-hit visual audit batch 05 (2026-11-30)

Read-only Aiven query: first 60 stems outside original visual keyword hits after ID 277, ordered ID. First 278, last 347. Individual bilingual stem-level visual triage only.

- Helpful, not required: 278,290,302,314,326 (pair selection illustrations, solution-only); 279,291,303,315,327 (coin trials); 280,292,304,316,328 (frequency representations, optional); 286,298,310,322 (special-angle visual in solution); 289,301,313,325 (definite integral area); 330,333,340,342,345 (gradient, vector scaling, IVT; avoid supplying the answer or asserting unspecified function).
- Text sufficient: 281,282,283,287,288,293,294,295,299,300,305,306,307,311,312,317,318,319,323,324,329,332,334,335,336,337,338,339,341,344,346,347.
- Arabic/notation flags: 279 "2 مرات" -> "مرتين"; 329 "1y²" -> "y²"; verify intended independent coin tosses for the recurring family. Repeated numerical templates are diversity review candidates, not automatically duplicate deletions. Matrix notation needs renderer QA.

Counts: 60 additional, 28 helpful, 32 text sufficient, no new required visual. Cumulative 298 original hits +280 non-hits =578/1617 (35.7%) stem-level triage. Remaining 1039, next non-hit cursor >347. Priority pool remains 66.

Four source-locked scene drafts saved at VISUAL_BALANCE_MEASUREMENT_PILOT_20261130.json @ 01e2b2754d1e995a45a1f2a53cc65cbfd013b223: 2495,3036,3065,3086. All 16 choices captured; keys and bounds checked. Total 55/66 prepared, 11 remaining. Latest four not included in CI yet.

Inspected GeometrySceneValidator.cs and ProblemDocumentExporter.cs at 30720fe108a6956e35fe3bfdb9c15897aeeee816. Current exporter draws all geometry in black, polygon/circle outlines only; fill or semantic colors are not implemented. Validator does not currently enforce a fill/color contract. Do not silently add color props that the renderer ignores. Remaining color/shading-dependent scenes need a coordinated, bounded style contract across backend, Web, Flutter and document exports, or an explicitly approved non-color representation. This is a blocker for accurate colored spinners and colored fraction visuals. Other remaining scenes still need authoring and visual QA.

Draft PR #249 updated to 51 exact fixtures x 2 languages x 2 formats = 204 expected exports at 30720fe108a6956e35fe3bfdb9c15897aeeee816. Previous 45/180 confirmed; new results not yet verified. No production writes, merge or deployment.