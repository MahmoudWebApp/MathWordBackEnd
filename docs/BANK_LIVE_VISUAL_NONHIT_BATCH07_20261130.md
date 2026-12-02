# MathSuper — non-hit visual audit batch 07 (2026-11-30)

Read-only Aiven query: first 60 stems outside original visual keyword hits after ID 442, ordered ID. First 443, last 640. Individual bilingual stem-level visual triage only.

- Helpful: 444,449,450,489,492 (combinatorics, boxes, tree example and pairing; use illustrative examples without giving the requested answer); 445,446,448,488,490 (truth tables or equivalence-class illustrations in solution); 472,473,474,476,480,503,504,505,506,507 (fractions and ratios); 479 (outlier effect illustration); 483,484,485,486,487,508,509,510,511,512 (sequence and series patterns; avoid direct answer in prompt); 617,618,619,620,629,630,631,632 (percentage/ratio bars in solution); 633,634,635,636 (triangle or quadrant illustration, unknown ratios not labeled).
- Text sufficient: 443,475,478,481,482,609,610,611,612,621,622,623,624,637,638,639,640.
- Tree problem 450 is abstract graph theory and does not specify a particular tree; an arbitrary tree with nine vertices drawn in the prompt could make the question an edge-counting task, so use a solution illustration instead. No new required visual. Markdown emphasis in 473 and 620 must render in learner clients and export, not appear as raw asterisks; separate QA required.

Counts: 60 additional, 43 helpful, 17 text sufficient. Cumulative 298 original hits +400 non-hits =698/1617 (43.2%) stem-level triage. Remaining 919, next non-hit cursor >640. Priority pool remains 67.

Four additional offline proposals saved at VISUAL_COMPOSITE_PILOT_20261130.json @ b597db6ee66bedb7c842055cd832b3d9a8d74cdd: 424,1920,2936,3035. All 16 original choices captured; keys and bounds checked. Total prepared 59/67, eight remaining. 1920 uses diagonal marking as proposed accessible monochrome convention; 424 uses dashed absent-sector outlines; both require actual visual review and acceptance. 3035 needs perspective review. New four not yet in CI.

Remaining color-dependent designs: use a bounded, shared declarative palette contract with no SVG markup and explicit supported primitives; preserve existing scene compatibility, provide semantic labels, test actual Web/Flutter and export before import. Current renderer has no semantic fill/color support. No silent addition of unsupported color props. No production writes or merge.

CI verified head 3060e7d2ef3ff7971c2dc3149f47a7e15200fa30: five workflows success; policy smoke run 46435757160, job 141907184700, log confirms PASS: 55 offline pilot scenes persisted and exported into 220 bilingual PDF/Word documents. These tests are not visual QA or live imports.