# MathSuper — live visual review batch 08 (2026-11-30)

Read-only Aiven: last four geometry keyword hits after ID 3312, then all 52 clock/ruler/scale/spinner and Arabic measurement keyword hits excluding all previous number-line, graph/table, and geometry groups. Rechecked live count: 1,617 Problems, 298 original visual keyword hits. Individual bilingual stem-level visual triage only.

| IDs | Classification | Visual plan |
|---|---|---|
| 1657,1659,1685,2179,2397,2441 | Required | Accurate spinner sector counts/angles, original colors where supplied, numbers where supplied, no favorable-event highlighting |
| 1863,2238 | Required | Labeled spinner(s), coin where applicable; equal probabilities not asserted if unspecified |
| 2058,2193,3097 | Required | Analog clock hands at given positions; 2193 shows initial time only |
| 1811,1822,1990 | Required | Rulers with stated tick positions; for 1822 do not mark derived final endpoint |
| 3065,3086 | Required | Comparable marked rulers; curved path only, method diagram belongs in solution |
| 2495,3036 | Required | Balance pans with given masses/unknown, distinguish unbalanced vs balanced; no answer label |
| 216,228,240,252,264,1904,2825,2875 | Helpful | Map-scale schematic, given lengths only |
| 1595,1596,1823,1881,2116,2142,2207,2269,2291,3096,3101,3103,3241 | Helpful | Time line or starting clock(s); avoid derived time/elapsed duration in prompt |
| 1825 | Helpful | Two scale displays with supplied masses only |
| 2885 | Helpful with caution | Spinner probability-to-angle, no exact unknown sector angle in prompt |
| 3313,3314,3315 | Helpful | Triangle height/angle relation, unknown dimensions not labeled; exact derived angles in solution only |
| 1572,1575,1607,1661,1740,1750,1769,1848,1924,2162,2824,3316 | Text sufficient | Rates, budgets, trials, integration, arithmetic or abstract comparison; no drawing needed to establish task |

Counts: 56 new candidates (18 required, 26 helpful, 12 text sufficient). Cumulative 298/298 original keyword hits individually triaged. This is completion of the keyword-selected first pass, NOT the entire bank: 1,319 non-hits still require systematic review, and all applicable visual output tests remain open. Priority visual pool grows to 65 (47+18). Three new clock scenes saved in VISUAL_CLOCK_PILOT_20261130.json @ 47769090dbce85f40dfddf2c66ac1b3c4450bc58, original 12 choices read, three correct option keys and clock angles checked. Total prepared 25/65. Clocks still need actual export and client visual tests. 

Confirmed CI for PR #249 head 0c8bfedf1cc13a1aca0269dd48f9a2669225fb51: five successful workflows. Run 46423971618 job 141866086081 actual log: PASS: 22 offline pilot scenes persisted and exported into 88 bilingual PDF/Word documents. These tests exercise storage serialization and document export with original choices and synthetic question/solution text, not actual production inserts or end-to-end UI. No production writes, merge or deployment. 
