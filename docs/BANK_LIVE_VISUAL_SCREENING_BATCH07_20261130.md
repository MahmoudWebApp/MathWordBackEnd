# MathSuper — live visual review batch 07 (2026-11-30)

Read-only Aiven query: same geometry keyword group as batches 03–06, excluding number-line and graph/chart/table groups, Id > 2721, ordered Id, first 40. Actual first ID 2840, last 3312. Individual bilingual stem-level visual triage only.

| IDs | Classification | Visual plan |
|---|---|---|
| 2936 | Required | Stacked bar with cumulative boundaries 0,18,30,40; do not label segment differences |
| 2944 | Required | Triangle and midpoint segment parallel to third side; mark trapezoid, no area label |
| 2966,3014 | Required | Square with external equilateral triangle sharing a full side; rectangle with one corner clipped |
| 2967,2992,3035 | Required | Triangular prism and solid recognition; distinguish hidden edges and avoid misleading perspective. For 3035 present comparable labeled solids rather than naming the answer |
| 2991 | Required | Original wider rectangle and rotation arrow; avoid showing final orientation as a cue before the student reasons |
| 3139,3140 | Required | Non-square rectangle with consistent top/bottom orientation; five separate shapes as described |
| 3156 | Required | Semicircular boundary with diameter and curved arc; no count label |
| 3157,3174 | Required | Four equally styled labeled arrangements; use identical dimensions, preserve edge/corner contacts and gaps exactly |
| 3311 | Required | Same base and two possible apex positions on parallel line at stated altitude; no area label |
| 2840,2877,2940,2945,2961,2962 | Helpful | Two map segments; triangle known-angle relation; altitude to hypotenuse; chord; rectangle diagonal; right triangle with unknown hypotenuse |
| 2968,2984,2985,2986,2987,2993,2994,2995,3016,3039 | Helpful with caution | Circles, coordinate/midpoint, parallel segments, scale factors, tangency, locus and similar triangles. Show given constraints only; do not mark requested answer or reveal intersection count; move exact derived diagrams into solution if needed |
| 3292,3293,3312 | Helpful | Equal-angle triangle, mixed-unit base and height, two heights with same base |
| 2865,2866,2876,3195,3291,3309,3310 | Text sufficient | General angle sums, symbolic relation, unit conversion, impossible/incorrect angle data, classification from calculated angle. Do not depict impossible triangle or expose classification through exact drawing before solving. |

Counts: 40 additional candidates (14 required, 19 helpful, 7 text sufficient). Cumulative 242/298 (81.2%) original visual keyword hits individually triaged; 56 remaining, plus 1,319 non-hits not yet individually reviewed. Priority visual pool grows to 47 (33+14). Prepared 22/47; remaining 25 not yet authored. New diagram specifications are not import payloads.

## Regression coverage
Draft PR #249 updated on audit/diagram-storage-contract-20261130, commit 0c8bfedf1cc13a1aca0269dd48f9a2669225fb51: exact seven additional fixtures from VISUAL_GEOMETRY_PILOT_02_20261130.json @ 3ea896f01ba68b425675637ea143c5ab97cc1af9 added to existing 15. Expected 22 scenes x 2 languages x 2 formats = 88 export operations. Prior 15/60 passing run remains the last confirmed result unless new CI logs are checked. Synthetic prompt/solution isolates diagram rendering; no visual inspection or learner client testing implied. No production writes, merge or deployment.
