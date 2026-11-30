# MathSuper — non-hit visual audit batch 14 (2026-11-30)

Read-only Aiven query: first 60 bilingual stems outside original visual keyword hits after ID 1937, ordered ID. First 1938, last 2080. Individual stem-level visual triage only.

- Required: 1940, 1987, 2002, 2022, 2048, 2059 (shelf positions, box numbering, measurement with a gap, right-angle route, unequal-length colored fractions, nonstandard pencil measurement).
- Helpful: 1938, 1939, 1942, 1943, 1946, 1954, 1958, 1969, 1971, 1972, 1973, 1974, 1975, 1976, 1988, 1989, 1991, 1993, 1994, 2001, 2006, 2016, 2017, 2018, 2019, 2030, 2031, 2032, 2033, 2034, 2045, 2046, 2047, 2051, 2060, 2061, 2062, 2068, 2071, 2072, 2078, 2080. Place-value models, measurement comparisons, rates, statistics, signed vectors and work, concrete early-grade arithmetic, inequalities, probability, timing, exponential decay, total distance from velocity and tangent approximation. Use solution-only graphics where a calculated boundary or result would expose the answer.
- Text sufficient: 1944, 1955, 1956, 1977, 2003, 2005, 2021, 2044, 2049, 2050, 2052, 2079.
- Editorial flags: 2002 wording "covers ... from one endpoint to the other" could be clearer about the intentional gap, preserve source until editorial review. 1987 explicitly left-to-right even in Arabic. 2048 must preserve unequal segment lengths, not draw equal quarters. 2078 distance requires absolute velocity, not net displacement; graphical solution should distinguish the signed regions. No live edits.

Counts: 60 additional, 6 required, 42 helpful, 12 text sufficient. Cumulative 298 original hits +820 non-hits =1118/1617 (69.1%) stem-level triage. Remaining 499; next non-hit cursor >2080. Priority pool 91 (85+6).

Five supported offline drafts and one blocked color specification saved at VISUAL_ELEMENTARY_MEASUREMENT_PILOT_20261130.json @ ce0cab5a5cf849993cc93abd39a332e5caf23bec. All 24 source choices captured, six correct keys checked independently. Total 81/91 supported scenes prepared, ten color-dependent specifications blocked. Five new scenes require CI and visual QA. For 1940 verify clear can/empty-position distinction; for 1987 verify reading order; for 2002 label and gap alignment.

PR #249 previous head d9b3c9cd519f46c06a10c421085e52b9487c2a68: all five workflows passed. Actual policy smoke job 141924931273 run 46440792137 confirms 69 offline scenes persisted and exported into 276 bilingual PDF/Word documents. Updated Program.cs at daa8371f1911d632ee7d10b7175f276b54fba6ec includes 76 fixtures, targeting 304 exports. Latest result not yet verified.

No production writes, merge, deployment, unrelated UI edits or automatic deletions. Visual QA, color support and comprehensive mathematical/editorial review remain outstanding.
