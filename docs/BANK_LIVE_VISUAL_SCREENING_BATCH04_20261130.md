# MathSuper — live visual review batch 04 (2026-11-30)

Read-only Aiven query: same geometry keyword group as batch 03, excluding number-line and graph/chart/table groups, Id > 220, ordered Id, first 40. Actual first ID 230, last 713. All 40 stems read in both languages; preliminary visual classification only, not full answer or renderer sign-off.

| IDs | Classification | Visual plan |
|---|---|---|
| 230,242,254,266 | Helpful | Polygon of 6,7,8,9 sides respectively; no computed angle sum |
| 231,243,255,267 | Helpful, priority | Right triangle with known hypotenuse and leg; leave missing leg unlabeled or ? |
| 232,244,256,268 | Helpful, priority | Similar triangles with corresponding sides and scale factor; no answer label |
| 272,273,284,285,296,297,308,309,320,321 | Helpful, priority | Right triangle with correctly positioned theta and only supplied dimensions |
| 331,343,355,367,379 | Text sufficient | Directional derivative in positive x-direction; no visual reading required |
| 613,614,615 | Helpful, priority | Triangle, perpendicular height and base; for 615 respect given third side length and avoid false geometry |
| 616 | Helpful, priority | Rectangle 10 by 6 divided by diagonal; no computed area |
| 625,626,627,628 | Helpful | Circle/semicircle with given radius, diameter or area; do not label missing quantity |
| 697,698,699 | Helpful, priority | Accurate isosceles, exterior-angle, and right-triangle schematics; no unknown angle label value |
| 700 | Helpful with caution | Ratio of angles 1:2:3; exact drawing would reveal that the largest angle is right. Avoid an answer-revealing diagram in the prompt; use in solution if appropriate |
| 713 | Helpful | Rectangular integration region with exact bounds, no evaluated integral |

Counts: 40 additional candidates (35 helpful, 5 text sufficient). Cumulative 122/298 original keyword hits reviewed (40.9%), 176 outstanding, plus the 1,319 non-hits still not passed. These are stem-level visual triage counts; no production changes.

Potential repetitive families for semantic audit: 230/242/254/266, 231/243/255/267, 232/244/256/268, 331/343/355/367/379. Trigonometry families share numeric triples across distinct sine/cosine/tangent skills; do not treat as identical solely by triple. No deletions proposed.

## Three final priority chart drafts
VISUAL_CHART_PILOT_20261130.json @ 1fae61cbf93d21efe3627cb65aa041785edeeb43 covers 823 (pictograph 6 vs 3 stars, each 4), 2918 (pie sectors 90,126, unlabeled remainder), 2920 (baseline 90, bars ending 95 and 100). Source guards and all 12 live option records captured, 3/3 correct answers independently verified; primitives within viewport. No actual renderer execution yet. Arabic A/B labeling needs verification; retain question data. Total pilot payloads prepared: 15/15 (8 number lines, 4 geometry, 3 charts). This is draft completion only, not production readiness. PR #249 passed the five previously recorded workflows but those runs do not establish these scene payloads render across clients. Do not merge or import without authorization.
