# MathSuper — first live visual audit, 2026-11-30

Read-only Aiven SQL verified 1,617 Problems; ProblemDiagrams has zero rows; left join confirms 0 linked diagrams. Bilingual broad visual keyword screen: 298 hits, all without a stored ProblemDiagrams record; 1,319 non-hits are not automatically passed. This is a screening count, not a confirmed defect count. Inline or generated client graphics not yet audited. Number-line keyword query returned 19 rows, individually reviewed for preliminary visual necessity.

## Priority 8: visual required by owner gate
All eight IDs and marked correct options read directly. Source guard = md5(concat_ws('|',QuestionTextAr,QuestionTextEn,EditorialDetailsJson)); not official editorial SourceFingerprint. Preserve correct option ID and all learner history; no production writes. Proposed visuals below are conceptual specifications, not actual schema payloads.

| ID | Correct option ID / value | Source guard | Visual proposal |
|---|---|---|---|
| 477 | 1898 / 5/8 | d562074eda752eb2a62799bf0ae35b37 | 0 to 1, 8 equal intervals, fifth tick highlighted without fractional label |
| 1603 | 6401 / x > -3 | 6237a281b80d75affdb0b190ee9a5ec9 | Open dot at -3, ray right, tick labels |
| 1604 | 6406 / x <= 4 | dbf619075de331fd62997a69738bf129 | Closed dot at 4, ray left, tick labels |
| 2176 | 8695 / 3/6 | c4dd43312c62abf80d7abf4bd7abc41c | 0 to 1 in 6 equal intervals, second and fifth ticks indicated |
| 2236 | 8933 / -2 | 7f6abe1f44265b426e671ab3142128b9 | Open dot at -2, ray right |
| 2267 | 9060 / 5/4 | e4f3bf36f22f8de94c8df61699ad675a | Label 0,1,2 with quarter ticks, highlight first tick after 1 |
| 3128 | 12503 / 1/5 | 67e4794349484e2cd83512e62d7c3f7b | 6 ticks including both endpoints 0 and 1; mark first interior tick |
| 3129 | 12506 / 3/4 | 62f9486c0d6cc89ea45093dd2aff352a | 0 to 2 with 8 equal intervals; highlight third tick |

1604 was the exact owner screenshot stem, category 84 stage 2. LEFT JOIN confirms missing diagram. Original options: 6405 x<4 false; 6406 x<=4 true; 6407 x>=4 false; 6408 x>4 false. Proposed stem AR: ما المتباينة التي يمثلها خط الأعداد الآتي؟ EN: Which inequality is represented by the following number line? Keep answer key. Accessible alt should describe the dot and ray, not state the inequality. Verify actual renderer schema and all outputs before applying. For 1603/2236 preserve original question meaning and avoid supplying answer through unrelated labels. 1603 and 2236 already have earlier amendment proposals; reconcile rather than create competing updates.

## Other 11 number-line hits
Helpful, but text mathematically sufficient: 1677, 1787, 1790, 1861, 1941, 2069, 2070, 2177, 3053. Use a schematic that preserves the task and does not unnecessarily reveal the answer. 2486: careful design required; drawing all equal intervals with count visible may replace the intended inference, so consider a partial schematic or preserve the self-contained text. 1706: text sufficient; phrase 'entire real line' defines domain, not a diagram-reading task.

## Follow-up
19 of 298 candidates individually classified, 279 still pending among hits. All remaining stems need systematic review including false negatives. 8 priority visual specs prepared; zero approved or implemented diagrams. Read-only Aiven access is working; earlier statement that direct SQL unavailable is superseded. No production mutation. Verify supported diagram types, structured bilingual alt, and export/renderer behavior before creating executable payloads. Publication freeze remains.
