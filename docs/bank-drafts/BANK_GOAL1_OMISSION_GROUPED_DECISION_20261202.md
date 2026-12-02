# MathSuper — طلب قرار واحد لاستثناءات الحقول (156 مفتاحاً)

الحالة: **OWNER_POLICY_APPROVED — PER-KEY APPROVAL PENDING — OFFLINE ONLY**. ليس سجل اعتماد صالحاً للتنفيذ. لا تغيير للعقد ولا بيانات إنتاج ولا استيراد. لا يمثل قرار الاستثناء اعتماد صحة المحتوى أو الواجهة أو النشر.

تمت مطابقة 156 مفتاحاً بلا تكرار بين مصفوفة الإطلاق، overlay V5 وتسعة سجلات مراجعة مستقلة سابقة؛ 98 مفتاحاً آخر لا يحتاج استثناء الحقول. لم تعد المراجعة الرياضية. هذه حزمة قرار مجمعة لا إعادة فحص. في سجل المراجعة الأول الحقل المحذوف Unit محدد بنطاق السجل، وبقية السجلات حقولها صريحة.

## القرار المطلوب من المراجع المخول

- A: السماح بترك Unit فارغاً للمفاتيح 150 المدرجة فقط عندما تكون الإجابة مجردة أو لا تحتاج وحدة مستقلة.
- B: السماح بترك Unit وFormulaLatex فارغين للمفاتيح الثلاثة المدرجة فقط وفق السبب الخاص.
- C: السماح بترك Unit وFormulaLatex وSubstitution فارغة للمفاتيح الثلاثة المدرجة فقط وفق السبب الخاص.

يمكن اعتماد المجموعات أو استبعاد مفاتيح محددة، مع اسم المراجع وتاريخ القرار وتثبيت بصمات المحتوى الفعلي قبل أي تطبيق. لا اعتماد تلقائي على أساس النوع. لا حشو وحدات أو قوانين أو تعويضات. اترك أي مفتاح غير معتمد معلقاً. بعد القرار تحقق من ربطه ببصمة الحمولة النهائية الفعلية وعقد الاستثناءات المختبر، والتصنيف ومنع التكرار وبوابات القبول والنشر الأخرى. بصمة overlay/المصفوفة وسجلات المصدر أدلة مسار وليست بصمة رسمية حية أو اعتماداً لكل صف.

المصدر: [overlay V5](IMPORT_REHEARSAL_254_CONSOLIDATED_OVERLAY_V5_OFFLINE_20261201.json) blob `1afa0beacdd47dcb36f33fdacf681ec6c154429d`، [مصفوفة الإطلاق](BANK_GOAL1_OFFLINE_RELEASE_GATE_MATRIX_20261201.json) blob `722379fbc3a7abc3d1d3da9828f54c797d93c26c`. مراجعات المصدر مثبتة أدناه؛ أسبابها منقولة كما هي. سجل القبول السابق يثبت نجاح اختبار HTTP الاصطناعي ولا يثبت اعتماد استثناءات حقيقية.

## A — Unit فقط (150)
| المفتاح | سبب الاستثناء السابق | مرجع المراجعة |
|---|---|---|
| `v94-table-rule` | Abstract machine input; no physical unit. | 1 |
| `v95-corrected-mean` | Readings have no specified measurement unit; mean uses the unspecified unit of the readings, not an invented one. | 1 |
| `v95-remove-reading` | No measurement unit specified for readings. | 1 |
| `v95-median-outlier` | Abstract data values, no specified unit. | 1 |
| `v95-median-comparison` | Difference of unspecified abstract data; no unit can be inferred. | 1 |
| `v96-mean-shift` | No measurement unit specified. | 1 |
| `v96-median-scale` | Abstract data, no unit stated. | 1 |
| `v96-median-repeated` | Abstract data, no unit stated. | 1 |
| `v96-mean-possible-pair` | Answer is a pair of abstract numbers. | 1 |
| `v98-area-fraction` | Area ratio is dimensionless even though both areas have units. | 1 |
| `v99-hinged-rods` | Answer selects a sufficient measurement, not a numerical length or area. | 1 |
| `v101-hidden-minute` | Answer is the numeral on the clock face, not elapsed minutes. | 1 |
| `v101-shifted-strips` | Answer is equality statement C, no numerical unit needed. | 2 |
| `v102-benchmark` | Abstract fraction sum; dimensionless. | 2 |
| `v103-2` | Abstract multiplication; no unit. | 2 |
| `v103-6` | Digit, not a measured quantity. | 2 |
| `v105-1` | Floor label is a signed identifier, not the number of floors travelled. | 2 |
| `v105-2` | Ordering abstract coordinates. | 2 |
| `v105-3` | Requested coordinate, not physical distance; number-line units are abstract. | 2 |
| `v105-4` | Coordinate on abstract number line. | 2 |
| `v105-5` | Logical statement, no physical unit. | 2 |
| `v105-6` | Ordered pair of rational numbers. | 2 |
| `v105-7` | Ordering abstract numbers. | 2 |
| `growth-v106-grade-7-sum-fraction-terms` | Abstract equation; no specified physical unit. | 2 |
| `growth-v106-grade-7-decimal-equation` | Abstract variable, no measurement unit. | 3 |
| `growth-v106-grade-7-unknown-coefficient-negative-root` | Abstract coefficient. | 3 |
| `growth-v107-grade-7-identity-constant` | Abstract constant. | 3 |
| `growth-v107-grade-7-recover-equation-from-scaled-balance` | Equation expressions, not a physical quantity. | 3 |
| `growth-v108-grade-7-distribution-error-two-terms` | Abstract variable. | 3 |
| `growth-v108-grade-7-nested-ray-membership` | Real number, no physical dimension. | 3 |
| `growth-v108-grade-7-translate-solution-set` | Abstract set of real values. | 3 |
| `growth-v109-grade-7-decimal-clear-scale` | Abstract inequality. | 3 |
| `growth-v109-grade-7-cancellation-always-true` | Solution set, not a measurement. | 3 |
| `growth-v109-grade-7-disjoint-rays-union` | Abstract real number. | 3 |
| `growth-v109-grade-7-empty-overlap` | Empty set has no unit. | 3 |
| `growth-v109-grade-7-deduction-order-of-expressions` | Relation between abstract expressions. | 3 |
| `growth-v110-grade-8-misclassified-trials` | Percentage is dimensionless and percent symbol already included in correct option and result; no duplicated unit. | 3 |
| `growth-v111-grade-8-paired-readings-disagreement` | Relative frequency is a dimensionless ratio. | 3 |
| `growth-v112-grade-8-interval-reflection` | Interval of abstract coordinates. | 3 |
| `growth-v112-grade-8-uniform-cap-coefficient` | Abstract coefficient, no specified measurement dimension. | 3 |
| `growth-v112-grade-8-recover-erased-symbol` | Comparison sign, not a measurement. | 3 |
| `growth-v113-grade-9-unequal-bag-paths` | Probability is dimensionless. | 3 |
| `growth-v113-grade-9-first-repeat-third` | Dimensionless probability. | 4 |
| `growth-v113-grade-9-threshold-redraw` | Dimensionless probability. | 4 |
| `growth-v113-grade-9-unique-middle-draw` | Dimensionless probability. | 4 |
| `growth-v113-grade-9-nested-event-bounds` | Dimensionless probability. | 4 |
| `growth-v114-grade-9-affine-inversion` | Abstract gauge input, no specified physical unit. | 4 |
| `growth-v114-grade-9-odd-threshold-sum` | Abstract integer. | 4 |
| `growth-v114-grade-9-bounded-price-after-rebate` | Percentage already contains percent sign; answer is a dimensionless discount, not currency. | 4 |
| `growth-v114-grade-9-fractional-clear-both-sides` | Abstract solution set. | 4 |
| `growth-v115-grade-10-overlap-shared-observation` | Reading units unspecified; no fabricated unit. | 4 |
| `growth-v115-grade-10-rolling-window` | Reading units unspecified. | 4 |
| `growth-v115-grade-10-repeated-observation` | Observation units unspecified. | 4 |
| `growth-v115-grade-10-means-of-pairs` | Abstract values. | 4 |
| `growth-v115-grade-10-interval-data-minimum` | Abstract integer values. | 4 |
| `growth-v115-grade-10-row-column-means` | Abstract table values. | 4 |
| `growth-v116-grade-10-rotated-basis` | Vector components given without specified physical unit; do not infer metres. | 4 |
| `growth-v116-grade-10-return-path-efficiency` | Ratio of lengths is dimensionless. | 4 |
| `growth-v116-grade-10-fractional-segment` | Coordinate pair, no stated physical unit. | 4 |
| `growth-v116-grade-10-axis-nearest-vector` | Magnitude of abstract displacement with no specified unit. | 4 |
| `growth-v116-grade-10-basis-decomposition` | Abstract basis coefficient. | 5 |
| `growth-v117-grade-10-axis-reflected-line` | Equation of a line in abstract coordinates. | 5 |
| `growth-v117-grade-10-translated-standard-form` | Equation, not a measured quantity. | 5 |
| `growth-v117-grade-10-parametric-line-member` | Coordinate pair, no physical unit specified. | 5 |
| `growth-v117-grade-10-intercept-ratio` | Abstract axis intercept. | 5 |
| `growth-v117-grade-10-fixed-pencil-point` | Coordinate pair. | 5 |
| `growth-v117-grade-10-affine-linear-map` | Signed coordinate shift, no physical unit specified. | 5 |
| `growth-v118-grade-11-root-separation` | Coefficient of abstract polynomial. | 5 |
| `growth-v118-grade-11-common-root` | Abstract integer coefficient. | 5 |
| `growth-v118-grade-11-single-intersection` | Abstract parameter. | 5 |
| `growth-v118-grade-11-shift-product` | Abstract product. | 5 |
| `growth-v118-grade-11-base-recovery` | Logarithm base is dimensionless. | 5 |
| `growth-v118-grade-11-scale-ratio` | Ratio of intensities is dimensionless. | 5 |
| `growth-v118-grade-11-change-base-chain` | Dimensionless log result. | 5 |
| `growth-v118-grade-11-log-of-sum` | Dimensionless log result. | 5 |
| `growth-v119-grade-11-quadrant-sign` | Trigonometric ratio dimensionless. | 5 |
| `growth-v119-grade-11-product-from-sum` | Product of dimensionless ratios. | 5 |
| `growth-v119-grade-11-cos-square-from-tan` | Squared trigonometric ratio dimensionless. | 5 |
| `growth-v119-grade-11-conjugates` | Dimensionless trigonometric expression | 6 |
| `growth-v119-grade-11-paired-readings` | Abstract device reading; no measurement unit specified. | 6 |
| `growth-v119-grade-11-circle-radius` | Abstract coordinate distance; no physical unit specified. | 6 |
| `growth-v119-grade-11-principal-radical` | Dimensionless ratio. | 6 |
| `growth-v119-grade-11-acute-square-equation` | Dimensionless ratio. | 6 |
| `growth-v119-grade-11-quartic-product` | Dimensionless ratio product. | 6 |
| `growth-v119-grade-11-constant-coefficient` | Abstract parameter. | 6 |
| `growth-v121-grade-11-diagonal-dot` | Abstract dot product without units. | 6 |
| `growth-v121-grade-11-directional-readings` | Abstract vector component. | 6 |
| `growth-v121-grade-11-nearest-point` | Abstract parameter. | 6 |
| `growth-v121-grade-11-largest-resultant` | Abstract vector magnitude without physical unit. | 6 |
| `growth-v121-grade-11-bisector-projection` | Abstract dot product. | 6 |
| `growth-v121-grade-11-sensor-offset` | Abstract sensor scale; no unit specified. | 6 |
| `growth-v121-grade-11-alignment-scores` | Answer is an abstract coordinate pair. | 6 |
| `growth-v121-grade-11-equal-norm-parameter` | Abstract parameter. | 6 |
| `growth-v122-university-level-1-seam` | Abstract coefficient. | 6 |
| `growth-v122-university-level-1-inverse-slope` | Abstract derivative without units. | 6 |
| `growth-v122-university-level-1-elasticity` | No unit specified for independent variable; do not invent a physical time unit. | 6 |
| `growth-v122-university-level-1-implicit` | Abstract tangent slope. | 7 |
| `growth-v122-university-level-1-box-max` | Length in unspecified coordinate units; no named physical unit. | 7 |
| `growth-v122-university-level-1-mvt` | Abstract independent variable. | 7 |
| `growth-v122-university-level-1-quotient-stationary` | Abstract independent variable. | 7 |
| `growth-v122-university-level-1-local-order` | Derivative order is an integer count. | 7 |
| `growth-v122-university-level-1-average-integral` | Abstract function values. | 7 |
| `growth-v122-university-level-1-odd-integral` | Abstract integral. | 7 |
| `growth-v122-university-level-1-recover-initial` | Abstract function value. | 7 |
| `growth-v122-university-level-1-density-normalisation` | Abstract variable, no physical density units specified. | 7 |
| `growth-v123-university-level-2-power` | Dimensionless probability. | 7 |
| `growth-v123-university-level-2-family-error` | Dimensionless probability. | 7 |
| `growth-v123-university-level-2-exact-binomial` | Dimensionless probability. | 7 |
| `growth-v123-university-level-2-pooled-null` | Dimensionless proportion. | 7 |
| `growth-v123-university-level-2-chi-cell` | Dimensionless chi-square statistic. | 7 |
| `growth-v123-university-level-2-welch-se` | Standard error inherits underlying measurement unit, but none specified. | 7 |
| `growth-v123-university-level-2-finite-population` | Squared underlying unit unspecified. | 7 |
| `growth-v123-university-level-2-iid-sum` | Squared underlying unit unspecified. | 7 |
| `growth-v123-university-level-2-max-uniform` | Dimensionless probability. | 7 |
| `growth-v123-university-level-2-sample-median` | Dimensionless probability. | 8 |
| `growth-v123-university-level-2-sample-proportion` | Dimensionless proportion variance. | 8 |
| `growth-v123-university-level-2-difference-expectation` | Bias inherits underlying unit, none specified. | 8 |
| `growth-v123-university-level-2-critical-mean` | Mean measurement unit unspecified. | 8 |
| `growth-v123-university-level-2-sample-mean-correlation` | Squared measurement unit unspecified. | 8 |
| `growth-v124-grade-12-background` | Detector reading unit unspecified; hours apply to input, not answer. | 8 |
| `growth-v124-grade-12-quadratic-in-power` | Abstract exponent. | 8 |
| `growth-v124-grade-12-different-bases` | Abstract exponent. | 8 |
| `growth-v124-grade-12-log-balanced-product` | Abstract logarithm argument. | 8 |
| `growth-v124-grade-12-fit-log-growth` | Index scale unspecified. | 8 |
| `growth-v124-grade-12-log-base-reciprocal` | Dimensionless logarithms. | 8 |
| `growth-v124-grade-12-semilog-time` | Dimensionless ratio regardless of time units. | 8 |
| `growth-v125-grade-12-three-points` | Abstract coordinate length. | 8 |
| `growth-v125-grade-12-tangent-parameter` | Coordinate intercept, physical unit unspecified. | 8 |
| `growth-v125-grade-12-no-real-circle` | Abstract coefficient. | 8 |
| `growth-v125-grade-12-circle-intercepts` | Abstract coordinate pair. | 8 |
| `growth-v125-grade-12-diameter-opposite` | Abstract coordinate pair. | 8 |
| `growth-v125-grade-12-homothety` | Abstract squared coordinate length. | 8 |
| `growth-v125-grade-12-tangent-axis-centre` | Equation of an abstract coordinate circle. | 9 |
| `growth-v125-grade-12-outer-distance` | Coordinate distance, no physical unit. | 9 |
| `growth-v125-grade-12-family-common-axis` | Equation of an abstract line. | 9 |
| `growth-v126-grade-12-unit-parameter` | Dimensionless unit-circle coordinate. | 9 |
| `growth-v126-grade-12-orthogonal-mix` | Dimensionless trigonometric expression. | 9 |
| `growth-v126-grade-12-csc-minus-cot` | Dimensionless trigonometric expression. | 9 |
| `growth-v126-grade-12-symmetric-phases` | Dimensionless trigonometric expression. | 9 |
| `growth-v126-grade-12-double-angle-pair` | Pair of dimensionless ratios. | 9 |
| `growth-v126-grade-12-half-angle-sign` | Dimensionless cosine. | 9 |
| `growth-v126-grade-12-normalised-slope` | Dimensionless ratio. | 9 |
| `growth-v127-grade-12-orthogonal-sums` | Dimensionless scaling parameter. | 9 |
| `growth-v127-grade-12-balanced-unit-vectors` | Dot product of abstract unit vectors. | 9 |
| `growth-v127-grade-12-mirror-law` | Abstract vector components. | 9 |
| `growth-v127-grade-12-discrete-angle` | Dimensionless cosine. | 9 |
| `growth-v127-grade-12-symmetry-cross-terms` | Abstract squared component. | 9 |
| `growth-v127-grade-12-dot-gram` | Abstract dot product. | 9 |
| `growth-v127-grade-12-perp-plane` | Abstract vector component. | 9 |
| `growth-v127-grade-12-origin-moment` | Abstract dot product. | 9 |

قرار المراجع: معلق. الاستبعادات: غير محددة. الاسم والتاريخ: غير مسجلين.

## B — Unit + FormulaLatex (3)
| المفتاح | سبب الاستثناء السابق | مرجع المراجعة |
|---|---|---|
| `v101-hour-chime` | Time-of-day notation already includes hour/minute positions, not a duration. Recognition rule, not a calculation; no separate formula needed. | 2 |
| `v101-timetable` | Time-of-day notation, not elapsed minutes. Matching a spoken time to a digital display; no separate algebraic formula needed. | 2 |
| `v102-rounded-comparison` | Answer is logical choice, not a distance in km. Counterexamples rather than a single formula; existing substitution examples adequate. | 2 |

قرار المراجع: معلق. الاستبعادات: غير محددة. الاسم والتاريخ: غير مسجلين.

## C — Unit + FormulaLatex + Substitution (3)
| المفتاح | سبب الاستثناء السابق | مرجع المراجعة |
|---|---|---|
| `v100-transfer-width` | Result is a comparison choice, not a measured length. Grade 1 comparison by direct transfer; no numeric values or symbolic formula required. | 2 |
| `v100-unlike-units` | Choice identifies missing information; no single measured quantity. Grade 1 counterexamples establish why counts cannot be compared; no mandatory symbolic formula or numerical substitution into a known measurement. | 2 |
| `v101-repeat-one-block` | Choice identifies placement rather than measured length. Procedural measurement concept without numeric data; formula and substitution not needed. | 2 |

قرار المراجع: معلق. الاستبعادات: غير محددة. الاسم والتاريخ: غير مسجلين.

## مراجع المراجعة (Git blobs)
1. [QA_UNIT_OMISSION_INDEPENDENT_REVIEW_BATCH01_12_20261201.json](QA_UNIT_OMISSION_INDEPENDENT_REVIEW_BATCH01_12_20261201.json) — `b418d8b312c17e27544429c1cd2db4566f176ca5`
2. [QA_OMISSION_INDEPENDENT_REVIEW_BATCH02_18_20261201.json](QA_OMISSION_INDEPENDENT_REVIEW_BATCH02_18_20261201.json) — `65a988df236a28d043088bfe13b55ff398713329`
3. [QA_OMISSION_INDEPENDENT_REVIEW_BATCH03_18_20261201.json](QA_OMISSION_INDEPENDENT_REVIEW_BATCH03_18_20261201.json) — `277b21ad8830be393feb3e99f5d76b4cbf41a5a4`
4. [QA_OMISSION_INDEPENDENT_REVIEW_BATCH04_18_20261201.json](QA_OMISSION_INDEPENDENT_REVIEW_BATCH04_18_20261201.json) — `39957d70c74c0f23a310f65db43faf73d7032f6e`
5. [QA_OMISSION_INDEPENDENT_REVIEW_BATCH05_18_20261201.json](QA_OMISSION_INDEPENDENT_REVIEW_BATCH05_18_20261201.json) — `2dc64c383f734b31115858192d0f8fd3cf630d74`
6. [QA_OMISSION_INDEPENDENT_REVIEW_BATCH06_18_20261201.json](QA_OMISSION_INDEPENDENT_REVIEW_BATCH06_18_20261201.json) — `c6ac39be71d6461c1d89032a23131da2a0ccc66c`
7. [QA_OMISSION_INDEPENDENT_REVIEW_BATCH07_18_20261201.json](QA_OMISSION_INDEPENDENT_REVIEW_BATCH07_18_20261201.json) — `eb96fe8d4a46963e410af23702cd78db14845ad5`
8. [QA_OMISSION_INDEPENDENT_REVIEW_BATCH08_18_20261201.json](QA_OMISSION_INDEPENDENT_REVIEW_BATCH08_18_20261201.json) — `33a7a17067742b19f329bf573b611a715bb3a594`
9. [QA_OMISSION_INDEPENDENT_REVIEW_BATCH09_18_20261201.json](QA_OMISSION_INDEPENDENT_REVIEW_BATCH09_18_20261201.json) — `9fb7603784ee9ba753623e8f0f36e24260ad5593`

لا ادعاء بإغلاق بوابة الاعتماد. 156/156 أسباب موثقة ومجمعة؛ 0 اعتماد جديد و0 استيراد و0 نشر. يمكن متابعة 98 مفتاحاً وتصحيحات البنك القديم دون انتظار هذا القرار.

## قرار مالك المشروع — 2026-12-02

> أوافق على سياسة الاستثناءات التعليمية الموثقة للـ156 مسألة، واستكمال تجهيزها Offline دون الاستيراد أو النشر، مع الحفاظ على الاعتماد الفردي والبصمات وبقية شروط الجودة.

المصدر: موافقة المالك الصريحة في محادثة MathSuper على حزمة القرار عند commit `047dc92bde36fcf3274543f3162ffdac224a511f`. نطاق القرار: سياسة المجموعات A/B/C للمفاتيح المذكورة حصراً وتجهيزها Offline. لا يعتبر هذا اعتماداً فردياً لكل مسألة أو بصمتها أو قبولاً بصرياً أو إذناً للاستيراد/النشر أو لتعديل عقد الإنتاج. تبقى خانات قرارات المراجع الفردية معلقة. لا استثناءات حية مسجلة.

## مراجعة المحتوى بعد موافقة السياسة — كل الـ156 من المصادر النهائية

القرار التالي يتعلق بكل مسألة بذاتها، وليس إعادة الموافقة على السياسة. راجع السؤال والخيارات والحل في ملفات المصدر أدناه؛ المفتاح وقناع الحقول وبصمة الدفعة مثبتة في [سجل المفاتيح الـ254](BANK_GOAL1_PER_KEY_OFFLINE_REVIEW_MANIFEST_20261202.json) blob `dea3e38c2a01f6475c937eb4e23231c201810f9d`. لا حاجة لنسخ المحتوى مرة أخرى أو إعادة حساب الإجابات التي سبق تدقيقها. اختر لكل مفتاح: قبول / رفض / تعديل مطلوب، مع اسم المراجع وتاريخ القرار. لا يكفي اعتماد مجموعة دون مراجعة مفاتيحها.

| المجموعة | عدد المفاتيح | المصدر النهائي المثبت | Git blob |
|---|---:|---|---|
| P4-01 | 10 | [المحتوى](BANK_GOAL1_CLOSEOUT_P4_01_CHECKPOINT_20261201.json) | `2164812f14ebd29edb079d2dd7230d0b439cf244` |
| P4-02 | 10 | [المحتوى](BANK_GOAL1_CLOSEOUT_P4_02_CHECKPOINT_20261201.json) | `9ab2a3b0da9af6a83d242f0df099826c528dfc2d` |
| P4-03 | 10 | [المحتوى](BANK_GOAL1_CLOSEOUT_P4_03_CHECKPOINT_20261201.json) | `b84b91c5b99eccdeb26ec30fd00ebbd0bb88c85e` |
| P4-04 | 10 | [المحتوى](BANK_GOAL1_CLOSEOUT_P4_04_CHECKPOINT_20261201.json) | `020fa5e23effe003d23edfb3a09bb2ec5d630bbc` |
| P4-05 | 10 | [المحتوى](BANK_GOAL1_CLOSEOUT_P4_05_CHECKPOINT_20261201.json) | `29331a9bb0619b9629ca90008bdfc7029df64798` |
| P4-06 | 10 | [المحتوى](BANK_GOAL1_CLOSEOUT_P4_06_CHECKPOINT_20261201.json) | `f7076dfbe1e14564443cda2ba67bb5a28cc00807` |
| P4-07 | 10 | [المحتوى](BANK_GOAL1_CLOSEOUT_P4_07_CHECKPOINT_20261201.json) | `924aa539128451e1d253bde20570f306740d063b` |
| P4-08 | 10 | [المحتوى](BANK_GOAL1_CLOSEOUT_P4_08_CHECKPOINT_20261201.json) | `6cf809f54e89c2c7c35405226ebcefa87105ade0` |
| P4-09 | 10 | [المحتوى](BANK_GOAL1_CLOSEOUT_P4_09_CHECKPOINT_20261201.json) | `13204545256030de65b1613e54840d7a062b671c` |
| P4-10 | 10 | [المحتوى](BANK_GOAL1_CLOSEOUT_P4_10_CHECKPOINT_20261201.json) | `381b07103f3e7efa62eacd82408adaa3186a6dcd` |
| P4-11 | 1 | [المحتوى](BANK_GOAL1_CLOSEOUT_P4_11_CHECKPOINT_20261201.json) | `f51ca3b0c9d0f896fa24c8ce3b61e0ccf9ca6baa` |
| P5-01 | 10 | [المحتوى](BANK_GOAL1_CLOSEOUT_P5_01_CHECKPOINT_20261201.json) | `3ee2058d633fd97b8e054bd0a095ba3095200329` |
| P5-02 | 10 | [المحتوى](BANK_GOAL1_CLOSEOUT_P5_02_CHECKPOINT_20261202.json) | `bbf7dde7dcb911d53c2807eb14e7e35ded790bac` |
| P5-03 | 10 | [المحتوى](BANK_GOAL1_CLOSEOUT_P5_03_CHECKPOINT_20261202.json) | `86ea08a96810b9ec0414944099029ef43651cd50` |
| P5-04 | 6 | [المحتوى](BANK_GOAL1_CLOSEOUT_P5_04_CHECKPOINT_20261202.json) | `abde38e73192ebded532c1daa5e5b7f16671b149` |
| P6-01 | 10 | [المحتوى](BANK_GOAL1_CLOSEOUT_P6_01_CHECKPOINT_20261202.json) | `692ec407f4243a8de9e5c2f60c4d2ff88fcfa970` |
| P6-02 | 9 | [المحتوى](BANK_GOAL1_CLOSEOUT_P6_02_CHECKPOINT_20261202.json) | `02d07a8f96dce5d7072c7a7926f84e91720f77bd` |

**تصحيح رمزي مثبت:** في P4-09 للمفتاح `growth-v123-university-level-2-difference-expectation` يجب استخدام `Content.Question.Ar/En` بعد تعديل المسافة في `\\mu = 10` كما في [P1-01 notationCandidateReplacements](BANK_GOAL1_CLOSEOUT_P1_01_CHECKPOINT_20261201.json) blob `4e71345bc008955c4ca8534389d4cf3f2e1e3c8e`. أداة التجميع الحالية تطبق هذا التعديل؛ لا تعتمد نسخة ما قبل التصحيح.

**الدليل البنيوي الموجود:** [اختبار .NET المعزول](https://github.com/MahmoudWebApp/MathWordBackEnd/actions/runs/46858505004/job/143381235070)، تم التحقق من سجل التنفيذ: strictPassed=98، optionalStructuralPassed=254، mandatoryPairsPassed=254، expectedOmissionsMatched=254، emptyRegistryMatchesStrict=254، reservedKeyRejected=254، roundTrips=254، syntheticPassed=true، realApprovedRows=0. لا إعادة تشغيل على البصمات ذاتها؛ اختبار النمط الاختياري ليس اختباراً لاستيراد 156 مسألة بسجل استثناءات حقيقي. بقي اعتماد المحتوى الفردي، القبول البصري المطلوب، والتصنيف وبصمة الخادم الرسمية بعد الإذن. لا تغيير لحالة التنفيذ أو الإنتاج.
