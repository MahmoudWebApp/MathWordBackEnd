# MathSuper — live visual review batch 06 (2026-11-30)

Read-only Aiven query: same geometry keyword group as batches 03–05, excluding number-line and graph/chart/table groups, Id > 2097, ordered Id, first 40. Actual first ID 2098, last 2721. Individual bilingual stem-level visual triage only.

| IDs | Classification | Visual plan |
|---|---|---|
| 2098,2114,2194,2459 | Required | Shared square edge; triangle and square; shared triangle edge; four labeled shapes |
| 2102,2104,2158 | Required | 3x4 tile layout minus one; compare rectangle partitions; two colored quarters and two uncolored |
| 2422,2710 | Required | Box faces and square-based pyramid; distinguish hidden edges/faces and avoid false perspective |
| 2591,2628 | Required | Five available sticks; squares on the sides of right triangle with given areas |
| 2145,2182,2242,2246,2304,2353,2358,2577,2578,2579 | Helpful with caution | Coordinate diagrams; avoid marking answers or drawing exact intersections when counting them is the skill; use solution diagram where appropriate |
| 2296,2347,2349,2383,2401,2402,2406 | Helpful | Obtuse triangle altitude extension, isosceles triangles, cutout, similarity, line intercept triangle, externally tangent circles. Unknown dimensions not labeled. |
| 2518,2524,2556,2622,2623,2711,2721 | Helpful | Dimensions, similarity/area ratios, regrouping tiles, equal perimeter, scaled circle, isosceles angles |
| 2466,2573,2621,2652,2656 | Text sufficient | Compare numeric pairs, derive number of polygon sides, remaining fence length, triangle feasibility and Pythagorean test. Avoid a diagram that directly reveals the answer. |

Counts: 40 additional candidates (11 required, 24 helpful, 5 text sufficient). Cumulative 202/298 (67.8%) original keyword hits triaged; 96 remaining, plus 1,319 non-hits not yet individually reviewed. Priority visual pool 33 (22+11).

Seven additional scene payloads saved in VISUAL_GEOMETRY_PILOT_02_20261130.json @ 3ea896f01ba68b425675637ea143c5ab97cc1af9, including 2097 from batch 05 and 2098,2102,2114,2194,2459,2591 from batch 06. All 28 original options read; seven marked keys and scene bounds checked. Total prepared 22/33. Remaining 11 priority specs include fill/shading, partition comparisons, compound geometry, 3D diagrams and exact dimension labels. The seven new scenes have not been tested with the actual renderer.

## Confirmed CI result
Draft PR #249 head 882e4c6a3e6447b878691034a32f048c003a5d3c: all five workflows completed successfully. Build/policy run 46422564670, job 141861187260, actual log includes PASS: 15 offline pilot scenes persisted and exported into 60 bilingual PDF/Word documents. These tests use exact scene payloads and original choices with synthetic question/solution text and validate storage serialization and document exports, not production DB writes or end-to-end learner UI. No claim of visual QA, and no claim that the seven additional scenes passed CI. No merge, deployment, import or deletion authorized.
