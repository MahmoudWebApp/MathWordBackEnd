# MathSuper — live visual review batch 02 (2026-11-30)

Read-only Aiven query: bilingual graph/diagram/figure/chart/table/plot stem keyword matches (Arabic: مخطط|رسم بياني|الشكل|الجدول), excluding prior number-line query, sorted ID, limit 35. Returned 28 distinct IDs, no overlap with prior 19. Preliminary stem-level classification only; options, solutions, renderers and official fingerprints not yet reviewed for this batch. No production writes.

| ID | Classification | Visual / reason |
|---|---|---|
| 429 | inline visual present | LaTeX array: verify table alignment and export, retain data |
| 447 | helpful | Graph theory schematic; do not constrain unspecified graph topology |
| 491 | helpful | Graph theory, avoid drawing complete graph if it reveals count |
| 788 | text sufficient | Circular seating combinatorics; table is furniture, not data |
| 823 | required | Pictograph: A six stars, B three; legend one star = four books |
| 824 | inline visual present | LaTeX array: verify chronological reading and output |
| 831 | helpful | Bipartite groups, avoid giving edge count outright |
| 1738 | helpful | Schematic signed area above and below axis; no invented function or scale |
| 1747 | text sufficient | Degree feasibility, no specific graph given |
| 1763 | text sufficient | Frequency/percentage calculation; complete table unknown |
| 1883 | helpful | Covered-shape schematic, do not reveal hidden square count |
| 1953 | helpful | Before/after rows of buttons, preserve counting conservation |
| 1970 | text sufficient | Table is furniture; arithmetic word problem |
| 2015 | helpful | Glove pairs plus single glove |
| 2140 | required | Separate triangle and square for early geometry |
| 2264 | required | Label A square and B non-square rectangle, no answer label |
| 2373 | required | Three equal sticks on three sides of open square |
| 2738 | helpful | Grouping trays/cups, do not overcrowd picture |
| 2740 | text sufficient | Signed angle change; no specific original angles given |
| 2918 | required | Three-sector pie, label only 90° and 126°; no third angle or percentage label |
| 2920 | required | Truncated baseline 90, bar tops 95 and 100; explicit units/ticks and break indication |
| 3056 | helpful | Two visible bundles and four singles; do not reveal hidden bundle |
| 3087 | helpful | Original strip and turnover schematic, no final distance label |
| 3142 | inline visual present | Unicode dot pictograph; verify layout and export |
| 3155 | required | Non-square rhombus made of equal sticks; review duplicate inline A–D options vs actual choices |
| 3159 | inline visual present | Dot pictograph with intentional mismatch; preserve mismatch, verify layout; review inline choices |
| 3160 | inline visual present | Dot pictograph with intentionally missing label; preserve missing label, review inline choices |
| 3216 | helpful | Frequency table with known data; avoid stating inferred frequency if that is the skill |

Counts: 7 required new visual specifications, 5 existing inline visuals needing renderer checks, 11 visual-helpful, 5 text-sufficient. All classifications provisional. Five existing visuals are not confirmed visually correct. 47/298 candidate stems individually reviewed across two batches; 251 remaining among original keyword hits, provided original inventory unchanged. 1,319 non-hits still require screening. 8 earlier number-line pilot scenes are prepared but not imported. 15 total priority visual specifications (8+7), not implemented diagrams.

Backend diagram persistence fix is implemented on separate branch audit/diagram-storage-contract-20261130 at 0d8e6301497a8ea89727250a99800791307b0d20. Draft PR #249 opened for CI only after checking build workflows use disposable/dummy test DBs. No merge or deploy authorized. CI results and cross-client visual review outstanding. Publication freeze remains.
