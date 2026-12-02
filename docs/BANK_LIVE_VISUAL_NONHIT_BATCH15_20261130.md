# MathSuper — non-hit visual audit batch 15 (2026-11-30)

Read-only Aiven query: first 60 bilingual stems outside original visual keyword hits after ID 2080, ordered ID. First 2081, last 2243. Individual stem-level visual triage only.

- Required: 2099, 2103, 2115, 2117, 2139, 2175 (rotated square, cube faces, colored pencils with paperclips, two square partitions, strip measurement, cube vertices).
- Helpful: 2081, 2094, 2095, 2096, 2100, 2101, 2113, 2118, 2120, 2126, 2141, 2144, 2157, 2161, 2163, 2165, 2178, 2180, 2181, 2192, 2195, 2197, 2199, 2200, 2230, 2232, 2233, 2234, 2235, 2237, 2239, 2240, 2241, 2243. Related rates, grouping and frequency, existing inline pictographs, median, unit circle, equations and grouping, place value, vector length, inequalities and parallel lines. Use solution-only graphics where a calculated boundary or result would expose the answer.
- Text sufficient: 2082, 2119, 2127, 2128, 2129, 2130, 2143, 2146, 2159, 2160, 2164, 2166, 2196, 2198, 2208, 2209, 2210, 2211, 2212, 2231.
- Editorial flags: preserve the existing dot pictographs in 2100,2101,2118,2126,2141,2195 and verify grouping, line breaks, screen-reader semantics, RTL and export; they already contain visual data and do not require a separate scene merely to repeat it. 2100 inline statements and choices need clear separation. 2143 Arabic asks for difference while English explicitly says absolute difference; verify wording even though both rounded sums coincide. 2115 requires accurate relative lengths and color semantics. No live edits.

Counts: 60 additional, 6 required, 34 helpful, 20 text sufficient. Cumulative 298 original hits +880 non-hits =1178/1617 (72.9%) stem-level triage. Remaining 439; next non-hit cursor >2243. Priority pool 97 (91+6).

Five supported offline drafts and one blocked color specification saved at VISUAL_EARLY_GEOMETRY_PILOT_20261130.json @ b42ba59c2ea38feadcb37c51daa93219742d72ed. All 24 source choices captured, six marked keys verified mathematically. Total 86/97 supported scenes prepared, eleven color-dependent specifications blocked. Five new scenes require CI and visual QA, especially hidden cube edges, vertex dots, rotation spacing and strip labels.

PR #249 previous head daa8371f1911d632ee7d10b7175f276b54fba6ec: all five workflows passed. Actual policy smoke job 141936482469 run 46444037085 confirms 76 offline scenes persisted and exported into 304 bilingual PDF/Word documents. Updated Program.cs at 3f7e67d61b3e3899bdb0608f8f0a8e435a7e4cc8 includes 81 fixtures, targeting 324 exports. Latest result not yet verified.

No production writes, merge, deployment, unrelated UI edits or automatic deletions. Visual QA, color support and comprehensive mathematical/editorial review remain outstanding.
