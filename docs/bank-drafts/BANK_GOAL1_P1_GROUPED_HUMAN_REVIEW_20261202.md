# MathSuper — مراجعة بشرية مجمعة للـ55 مسألة النصية P1

OFFLINE ONLY — NOT APPROVED. هذا عرض للمحتوى الموجود دون تعديل أو تدقيق رياضي جديد، وليس اعتماداً أو إذناً للاستيراد. يمكن للمراجع اعتماد المفاتيح المحددة في قرار واحد مع الاستبعادات والملاحظات واسمه وتاريخه وبصمات الدفعات. لا تعني نتيجة العقد قبول الواجهة أو العرض.

العشر الأولى: [المراجعة الموجودة P1-01](BANK_GOAL1_P1_01_HUMAN_REVIEW_20261202.md)، بصمة المصدر `4e71345bc008955c4ca8534389d4cf3f2e1e3c8e`. لا تُكرر هنا. الباقي 45 معروض أدناه من الـCheckpoints الأصلية، دون إعادة صياغة. لا توجد موافقات فردية بعد. لا اتصال بالإنتاج.

## P1-02 (10)

[المصدر](BANK_GOAL1_CLOSEOUT_P1_02_CHECKPOINT_20261201.json) · Git blob `95fc66d61503034fa511e178239717be990fcd85`

### متى نقرّب؟ — When should we round?

`v102-round-last` · grade-5 · `estimation`

قطعت هناء ثلاث مسافات، طول كل منها $1.4$ كم. تريد تسجيل المسافة الكلية لأقرب كيلومتر. جمعت المسافات أولًا ثم قرّبت مرة واحدة. ما العدد الذي سجّلته؟

Hana walks three stretches of $1.4$ km each. She records the total to the nearest kilometre by adding first and rounding once. What number does she record?

**الخيارات:**
1. 3 — ينتج من تقريب كل مسافة قبل الجمع. / Rounds each stretch before adding.
2. 4 — **صحيحة**
3. 4.2 — هذه المسافة الدقيقة قبل تقريبها. / This is the exact distance before rounding.
4. 5 — يقرب إلى الأعلى رغم أن 4 أقرب. / Rounds upward although 4 is nearer.

**التلميحات:**
- احسب المسافة قبل أي تقريب. / Find the distance before rounding anything.
- حدّد أقرب عدد صحيح إلى المجموع. / Find the whole number nearest that total.

**فكرة الحل:** تقريب الناتج النهائي / Rounding the final result.

**القانون:** `1.4+1.4+1.4=4.2`

**الخطوات:**
- المسافة الدقيقة $1.4+1.4+1.4=4.2$ كم. تبعد $4.2$ عن $4$ بمقدار $0.2$ وعن $5$ بمقدار $0.8$، فتسجل $4$ كم. أما تقريب كل مسافة أولًا فيعطي $3$ كم ويهمل الأجزاء العشرية الثلاثة. / The total is $1.4+1.4+1.4=4.2$ km. It is $0.2$ from 4 and $0.8$ from 5, so Hana records 4 km. Rounding each stretch first would discard three decimal parts and give 3 km.

**التعويض:** $3\times1.4=4.2\approx4$ / $3\times1.4=4.2\approx4$

**النتيجة والوحدة:** $4$ كم / $4$ km

**التحقق:** يبعد 4.2 عن 4 بمقدار 0.2 وعن 5 بمقدار 0.8. / 4.2 is 0.2 from 4 and 0.8 from 5.

**الخطأ الشائع:** ينتج من تقريب كل مسافة قبل الجمع. / Rounds each stretch before adding.

قرار المراجع المخول: PENDING — الاسم والتاريخ: غير مسجلين.

### أعداد قريبة تسهّل الحساب — A useful pair of nearby numbers

`v102-compatible-pair` · grade-5 · `estimation`

أراد تلميذ تقدير تكلفة $24$ دفترًا، سعر الواحد $19$ ريالًا. اقترح أربعة تقديرات سهلة. أيّها أقرب إلى التكلفة الفعلية؟

A pupil estimates the price of 24 notebooks at 19 riyals each. Which of the four suggested mental estimates is closest to the actual cost?

**الخيارات:**
1. 20\times20 — ناتجه 400 وخطؤه 56، أكبر من 6. / Gives 400, with error 56 rather than 6.
2. 25\times20 — ناتجه 500 وخطؤه 44، أكبر من 6. / Gives 500, with error 44 rather than 6.
3. 30\times15 — **صحيحة**
4. 20\times15 — ناتجه 300 وخطؤه 156، وهو بعيد عن 456. / Gives 300, with error 156, far from 456.

**التلميحات:**
- استعمل $24\times20$ ثم اطرح ثمن الزيادة لكل دفتر. / Start with $24\times20$ and remove the extra riyal for every notebook.
- قارن بُعد كل اقتراح عن التكلفة التي وجدتها. / Compare how far each suggestion is from that cost.

**فكرة الحل:** جودة التقدير تُقاس بمقدار الخطأ / Comparing estimates by absolute error.

**القانون:** `E=|P-456|`

**الخطوات:**
- التكلفة $480-24=456$ ريالًا. تعطي الاقتراحات بالترتيب $400$ و$500$ و$450$ و$300$. الفروق عن $456$ هي $56$ و$44$ و$6$ و$156$. أصغرها $6$، لذا الأقرب هو $30\times15$. / The cost is $480-24=456$ riyals. The estimates are 400, 500, 450 and 300, at distances 56, 44, 6 and 156 respectively. The smallest error is 6, from $30\times15$.

**التعويض:** $|450-456|=6$ / $|450-456|=6$

**النتيجة والوحدة:** $30\times15$ ريال / $30\times15$ riyals

**التحقق:** الناتج الفعلي 456، والفروق للخيارات الأربعة 56 و44 و6 و156. / Actual cost is 456; the four errors are 56, 44, 6 and 156.

**الخطأ الشائع:** ناتجه 400 وخطؤه 56، أكبر من 6. / Gives 400, with error 56 rather than 6.

قرار المراجع المخول: PENDING — الاسم والتاريخ: غير مسجلين.

### متى نحتاج إلى تقدير أدق؟ — Choosing the required precision

`v102-weight-tolerance` · grade-5 · `estimation`

كتلة علبة $2.36$ كغ. يسمح سجلّ الشحن بكتلة تقديرية يختلف مقدارها عن الكتلة الفعلية بما لا يزيد على $0.05$ كغ. أي تسجيل من الآتي يحقق الشرط؟

A parcel weighs $2.36$ kg. Its shipping record may use an estimate within $0.05$ kg of the actual weight. Which listed entry meets the rule?

**الخيارات:**
1. 2.5 — الفرق 0.14 كغ، أكبر من السماحية. / Error is 0.14 kg, above the tolerance.
2. 2.3 — الفرق 0.06 كغ، أكبر من السماحية. / Error is 0.06 kg, above the tolerance.
3. 2.0 — الفرق 0.36 كغ، أكبر من السماحية. / Error is 0.36 kg, above the tolerance.
4. 2.4 — **صحيحة**

**التلميحات:**
- الاختلاف هو المسافة بين قيمتين، سواء زدنا أم نقصنا. / Error is a distance whether the estimate is high or low.
- قارن كل فرق بخمسة أجزاء من مئة. / Compare each distance with five hundredths.

**فكرة الحل:** التحقق من سماحية خطأ محددة / Testing estimates against a stated tolerance.

**القانون:** `|m-2.36|\leq0.05`

**الخطوات:**
- الفروق بالترتيب $0.14$ و$0.06$ و$0.36$ و$0.04$ كغ. الفرق الأخير وحده لا يتجاوز $0.05$ كغ، إذن يجوز تسجيل $2.4$ كغ. / The four distances are $0.14$, $0.06$, $0.36$ and $0.04$ kg. Only the last is at most $0.05$ kg, so $2.4$ kg meets the rule.

**التعويض:** $|2.4-2.36|=0.04\leq0.05$ / $|2.4-2.36|=0.04\leq0.05$

**النتيجة والوحدة:** $2.4$ كغ / $2.4$ kg

**التحقق:** المجال المقبول من 2.31 إلى 2.41 كغ شاملاً الطرفين. / The allowed interval is 2.31 to 2.41 kg, inclusive.

**الخطأ الشائع:** الفرق 0.14 كغ، أكبر من السماحية. / Error is 0.14 kg, above the tolerance.

قرار المراجع المخول: PENDING — الاسم والتاريخ: غير مسجلين.

### أثر التقريب المتكرر — How a small overestimate adds up

`v102-batch-bias` · grade-5 · `estimation`

تحتوي كل عبوة على $0.98$ لتر. قدّرت سارة محتوى كل عبوة بلتر واحد عند حساب كمية الماء في $25$ عبوة. بكم لتر يزيد تقديرها على الكمية الفعلية؟

Each bottle holds $0.98$ litre. Sara uses one litre per bottle to estimate the water in 25 bottles. By how many litres does her estimate exceed the actual amount?

**الخيارات:**
1. 0.5 — **صحيحة**
2. 0.02 — هذا خطأ التقدير لزجاجة واحدة فقط. / This is the error per bottle only.
3. 2 — يفترض فرقاً إجمالياً لا ينتج عن 25 فرقاً قدره 0.02. / Does not equal 25 errors of 0.02.
4. 24.5 — هذه الكمية الفعلية لا مقدار زيادة التقدير. / This is the actual total, not the overestimate.

**التلميحات:**
- احسب مقدار الزيادة في تقدير عبوة واحدة. / Find the overestimate for one bottle.
- كم مرة تكررت الزيادة نفسها؟ / How many times does that same error occur?

**فكرة الحل:** جمع أخطاء التقدير المتساوية / Accumulation of equal rounding errors.

**القانون:** `25(1-0.98)=0.5`

**الخطوات:**
- زاد تقدير كل عبوة بمقدار $1-0.98=0.02$ لتر. تكررت الزيادة $25$ مرة، فكان الفرق $25\times0.02=0.5$ لتر. للتحقق، الكمية الفعلية $24.5$ لتر والتقديرية $25$ لترًا. / The estimate adds $1-0.98=0.02$ litre per bottle. Across 25 bottles the excess is $25\times0.02=0.5$ litre. As a check, the actual total is $24.5$ litres and the estimate is 25 litres.

**التعويض:** $25(1-0.98)=0.5$ / $25(1-0.98)=0.5$

**النتيجة والوحدة:** $0.5$ لتر / $0.5$ L

**التحقق:** الكمية الفعلية 24.5 لتر والتقدير 25 لتر، والفرق 0.5. / Actual volume is 24.5 L, estimate 25 L, difference 0.5 L.

**الخطأ الشائع:** هذا خطأ التقدير لزجاجة واحدة فقط. / This is the error per bottle only.

قرار المراجع المخول: PENDING — الاسم والتاريخ: غير مسجلين.

### إعادة بناء العدد المقسوم — Reconstructing a dividend

`v103-1` · grade-5 · `primary-multiplicative-word-problems`

وُزّعت أزرار بالتساوي على سبع علب. في كل علبة $18$ زرًا وبقيت أربعة خارج العلب. كم زرًا كان لدينا؟

Buttons were shared equally among seven boxes. Each box holds 18 buttons and four are left outside. How many buttons were there?

**الخيارات:**
1. 122 — يطرح الأربعة خارج العلب بدلاً من إضافتها. / Subtracts the four outside instead of adding them.
2. 126 — يحسب الأزرار داخل العلب فقط. / Counts only the buttons in boxes.
3. 130 — **صحيحة**
4. 154 — لا يعطي خارج قسمة 18 وباقياً 4 عند القسمة على 7. / Does not give quotient 18 and remainder 4 when divided by seven.

**التلميحات:**
- احسب عدد الأزرار داخل العلب. / Count the buttons inside the boxes.
- أين تدخل الأزرار الأربعة في العدّ؟ / How should the four outside be counted?

**فكرة الحل:** القسمة مع باقٍ / Division with a remainder

**القانون:** `N=7\times18+4`

**الخطوات:**
- في العلب $7\times18=126$ زرًا. نضيف الباقي مرة واحدة فنحصل على $126+4=130$. والباقي أصغر من سبعة، فلا تكفي الأزرار الخارجية لجولة أخرى من التوزيع. / The boxes hold $7\times18=126$ buttons. Adding the four outside once gives $130$. Four is less than seven, so a further complete round of sharing is impossible.

**التعويض:** $7\times18+4=130$ / $7\times18+4=130$

**النتيجة والوحدة:** $130$ زر / $130$ buttons

**التحقق:** قسمة 130 على 7 تعطي 18 والباقي 4. / Dividing 130 by 7 gives 18 remainder 4.

**الخطأ الشائع:** يطرح الأربعة خارج العلب بدلاً من إضافتها. / Subtracts the four outside instead of adding them.

قرار المراجع المخول: PENDING — الاسم والتاريخ: غير مسجلين.

### تقسيم حمولة على رحلتين — Sharing the load across two trips

`v103-3` · grade-5 · `primary-multiplicative-word-problems`

تنقل عربة $18$ صندوقًا في كل رحلة كاملة. قامت برحلتين كاملتين. يحمل كل صندوق ست زجاجات، لكن صندوقًا واحدًا فقط كان فارغًا. كم زجاجة نقلت؟

A cart carries 18 boxes per full trip and makes two full trips. Each box contains six bottles except for one empty box across both trips. How many bottles were transported?

**الخيارات:**
1. 204 — يستبعد صندوقين بدلاً من صندوق واحد. / Excludes two boxes instead of one.
2. 216 — لا يستبعد الصندوق الفارغ. / Does not exclude the empty box.
3. 215 — يطرح زجاجة واحدة بدلاً من ست زجاجات. / Subtracts one bottle instead of six.
4. 210 — **صحيحة**

**التلميحات:**
- احسب عدد الصناديق في الرحلتين. / Count the boxes on both trips.
- استبعد الصندوق الفارغ قبل عدّ الزجاجات. / Exclude the empty box before counting bottles.

**فكرة الحل:** تعديل عدد المجموعات قبل الضرب / Adjusting the group count

**القانون:** `(2\times18-1)\times6=210`

**الخطوات:**
- نُقل $2\times18=36$ صندوقًا. منها $35$ صندوقًا فيه زجاجات، فيكون العدد $35\times6=210$. أو نطرح ست زجاجات من حمولة كاملة مقدارها $216$. / There are $2\times18=36$ boxes, and 35 contain bottles. Thus $35\times6=210$ bottles were moved. Equivalently, subtract six from a full load of 216.

**التعويض:** $(2\times18-1)\times6=210$ / $(2\times18-1)\times6=210$

**النتيجة والوحدة:** $210$ زجاجة / $210$ bottles

**التحقق:** الحمولة الكاملة 216 زجاجة، والصندوق الفارغ ينقصها ستاً. / The full load is 216 bottles; the empty box removes six.

**الخطأ الشائع:** يستبعد صندوقين بدلاً من صندوق واحد. / Excludes two boxes instead of one.

قرار المراجع المخول: PENDING — الاسم والتاريخ: غير مسجلين.

### شريط المهام المتكرر — A repeating job schedule

`v103-4` · grade-5 · `primary-multiplicative-word-problems`

يطبع جهاز أربع بطاقات بيضاء ثم بطاقة زرقاء، ويكرر الترتيب من البداية. كم بطاقة زرقاء توجد بين أول $38$ بطاقة؟

A machine prints four white cards followed by one blue card and repeats this pattern from the start. How many blue cards occur among the first 38?

**الخيارات:**
1. 8 — يحسب دورة ثامنة غير مكتملة فيها ثلاث بطاقات بيضاء فقط. / Counts an eighth incomplete cycle containing only three white cards.
2. 7 — **صحيحة**
3. 9 — تحتاج تسع بطاقات زرقاء إلى 45 بطاقة على الأقل. / Nine blue cards require at least 45 cards.
4. 6 — يهمل البطاقة الزرقاء رقم 35. / Misses the blue card at position 35.

**التلميحات:**
- كم بطاقة في دورة واحدة؟ / How many cards form one cycle?
- افحص ألوان البطاقات في بداية الدورة الناقصة. / Check the colours at the start of the incomplete cycle.

**فكرة الحل:** دورات كاملة وباقٍ / Complete cycles and leftovers

**القانون:** `38=7\times5+3`

**الخطوات:**
- كل خمس بطاقات فيها بطاقة زرقاء واحدة. يساوي $38$ سبع دورات وثلاث بطاقات، لأن $38=7\times5+3$. البطاقات الثلاث التالية بيضاء، فيبقى عدد الزرقاء سبعًا. / Each group of five contains one blue card. Since $38=7\times5+3$, seven groups finish and three more white cards follow. The total is seven blue cards.

**التعويض:** $38=7\times5+3$ / $38=7\times5+3$

**النتيجة والوحدة:** $7$ بطاقة / $7$ cards

**التحقق:** البطاقات الزرقاء تقع في المواضع 5 و10 و15 و20 و25 و30 و35. / Blue cards are at positions 5, 10, 15, 20, 25, 30 and 35.

**الخطأ الشائع:** يحسب دورة ثامنة غير مكتملة فيها ثلاث بطاقات بيضاء فقط. / Counts an eighth incomplete cycle containing only three white cards.

قرار المراجع المخول: PENDING — الاسم والتاريخ: غير مسجلين.

### اختيار وجبة بشرط — Counting permitted lunches

`v103-5` · grade-5 · `primary-multiplicative-word-problems`

في المقصف أربعة أنواع من الشطائر وثلاثة أنواع من المشروبات. تتألف الوجبة من شطيرة واحدة ومشروب واحد. العصير أحد المشروبات الثلاثة، ولا يُسمح باختياره مع شطيرة الجبن. جميع الاختيارات الأخرى مسموحة. كم وجبة مختلفة يمكن اختيارها؟

A canteen has four types of sandwich and three types of drink. A lunch pairs one of each. Juice is one of the drinks and cannot be paired with the cheese sandwich. All other pairs are permitted. How many different lunches are allowed?

**الخيارات:**
1. 7 — جمع عدد الأنواع بدلاً من عد أزواج الشطائر والمشروبات. / Adds the type counts rather than counting pairs.
2. 9 — يستبعد خيارات إضافية غير ممنوعة. / Excludes additional permitted choices.
3. 11 — **صحيحة**
4. 12 — يعد وجبة الجبن والعصير الممنوعة ضمن الخيارات. / Includes the forbidden cheese-and-juice pair.

**التلميحات:**
- احسب عدد الأزواج الممكنة أولًا. / Count all possible pairs first.
- هل يُستبعد العصير مع كل الشطائر أم مع شطيرة واحدة؟ / Is juice excluded with every sandwich or just one?

**فكرة الحل:** عدّ الأزواج بالضرب / Counting choices by multiplication

**القانون:** `4\times3-1=11`

**الخطوات:**
- قبل الشرط توجد $4\times3=12$ وجبة. نطرح زوج الجبن والعصير فقط فيبقى $11$. للتحقق، للجبن خياران ولكل واحدة من الشطائر الثلاث الأخرى ثلاثة خيارات. / There are $4\times3=12$ unrestricted lunches. Remove the single cheese-and-juice pair to get 11. As a check, cheese has two choices and the other three sandwiches have three each.

**التعويض:** $4\times3-1=11$ / $4\times3-1=11$

**النتيجة والوحدة:** $11$ وجبة / $11$ lunches

**التحقق:** للجبن خياران وللأنواع الثلاثة الأخرى تسعة خيارات، فيكون المجموع 11. / Cheese has two choices and the other three types have nine, giving 11.

**الخطأ الشائع:** جمع عدد الأنواع بدلاً من عد أزواج الشطائر والمشروبات. / Adds the type counts rather than counting pairs.

قرار المراجع المخول: PENDING — الاسم والتاريخ: غير مسجلين.

### مجموعتان من المتطوعين — Two teams packing at once

`v103-7` · grade-5 · `primary-multiplicative-word-problems`

يجهز فريقان $8$ و$6$ طرود في الساعة على الترتيب. عملا معًا ساعتين ثم عمل الفريق الثاني ساعة أخرى بمفرده، بالمعدلين نفسيهما. كم طردًا جهّزا؟

Two teams pack 8 and 6 parcels per hour respectively. Both work for two hours, then the second team works one more hour alone, at the same rates. How many parcels do they pack?

**الخيارات:**
1. 28 — يتوقف عند الساعتين المشتركتين ويهمل الساعة الأخيرة. / Stops after the two shared hours.
2. 36 — يضيف معدل الفريق الأول بدلاً من الثاني في الساعة الأخيرة. / Adds the first team's rate instead of the second's for the last hour.
3. 42 — يفترض استمرار الفريقين معاً ثلاث ساعات. / Assumes both teams work together for three hours.
4. 34 — **صحيحة**

**التلميحات:**
- ما عدد الطرود في ساعة مشتركة؟ / How many parcels are packed in a shared hour?
- من بقي في الساعة الأخيرة؟ / Which team works in the last hour?

**فكرة الحل:** معدل ثابت عبر فترتين / Constant rates across two intervals

**القانون:** `2(8+6)+6=34`

**الخطوات:**
- في الساعتين المشتركتين يجهزان $2\times(8+6)=28$ طردًا. يضيف الفريق الثاني ستة، فيكون المجموع $34$. ويمكن جمع إنتاج كل فريق: $16+18=34$. / Together they pack $2\times(8+6)=28$ parcels. The second team adds six, giving 34. Counting by team gives the same total, $16+18=34$.

**التعويض:** $2(8+6)+6=34$ / $2(8+6)+6=34$

**النتيجة والوحدة:** $34$ طرد / $34$ parcels

**التحقق:** الفريق الأول يجهز 16 طرداً والثاني 18، والمجموع 34. / The first team packs 16 and the second 18, totaling 34.

**الخطأ الشائع:** يتوقف عند الساعتين المشتركتين ويهمل الساعة الأخيرة. / Stops after the two shared hours.

قرار المراجع المخول: PENDING — الاسم والتاريخ: غير مسجلين.

### تبديل العاملين لا يغيّر العدد — Transposing an array

`v103-8` · grade-5 · `primary-multiplication`

رُتبت صور في صفحة على شبكة مستطيلة من $7$ صفوف أفقية، في كل صف $12$ صورة مصطفة في أعمدة. أُديرت الصفحة ربع دورة. كم صورة أصبحت في كل صف أفقي جديد؟

A page holds a rectangular array of seven horizontal rows of twelve pictures, aligned in columns. The page is turned a quarter turn. How many pictures are in each new horizontal row?

**الخيارات:**
1. 12 — هذا عدد الصور في الصف قبل التدوير. / This is the original row length before rotating.
2. 7 — **صحيحة**
3. 19 — يجمع البعدين ولا يعد الصور في العمود الأصلي. / Adds the dimensions rather than counting an original column.
4. 84 — هذا العدد الكلي للصور لا عدد الصور في صف واحد. / This is the total number of pictures, not one row.

**التلميحات:**
- تتبّع عمودًا واحدًا قبل تدوير الصفحة. / Trace one column before turning the page.
- أي صفّ يتكوّن من ذلك العمود بعدها؟ / Which row does that column become afterward?

**فكرة الحل:** الصفوف والأعمدة وتبديل العاملين / Rows, columns and commutativity

**القانون:** `7\times12=12\times7`

**الخطوات:**
- قبل التدوير في كل عمود صورة من كل صف، أي سبع صور. يصبح العمود صفًا أفقيًا بعد التدوير، فيحتوي الصف الجديد سبع صور. يبقى المجموع $7\times12=12\times7$. / Each original column contains one picture from each of seven rows. Turning the page makes that column a horizontal row, so the new row holds seven pictures. The total stays $7\times12=12\times7$.

**التعويض:** كل عمود أصلي يحتوي $7$ صور، وبعد التدوير يصبح صفًا أفقيًا. / Each original column contains $7$ pictures and becomes a horizontal row after rotation.

**النتيجة والوحدة:** $7$ صورة / $7$ pictures

**التحقق:** بعد التدوير تصبح الشبكة 12 صفاً في كل منها 7 صور. / After rotating, the array has 12 rows of seven pictures.

**الخطأ الشائع:** هذا عدد الصور في الصف قبل التدوير. / This is the original row length before rotating.

قرار المراجع المخول: PENDING — الاسم والتاريخ: غير مسجلين.

## P1-03 (10)

[المصدر](BANK_GOAL1_CLOSEOUT_P1_03_CHECKPOINT_20261201.json) · Git blob `99a8fdb3fa1e1b61175ae881b72729f2fc17762c`

### حصص متساوية مع احتياطي — Equal shares with a reserve

`v103-9` · grade-5 · `primary-multiplicative-word-problems`

تتوفر $125$ ورقة. يجب أن تبقى عشر أوراق على الأقل احتياطاً. ما أكبر عدد صحيح من الأوراق يمكن إعطاؤه لكل مجموعة من ثماني مجموعات بالتساوي؟

There are 125 sheets and at least ten must remain in reserve. What is the greatest equal whole-number share for each of eight groups?

**الخيارات:**
1. 15 — تترك خمس أوراق فقط، أقل من الاحتياطي المطلوب. / Leaves only five sheets, below the required reserve.
2. 13 — ممكن لكنه ليس أكبر عدد مسموح. / Feasible, but not the maximum.
3. 14 — **صحيحة**
4. 16 — يتطلب 128 ورقة، أكثر من المتاح كله. / Requires 128 sheets, more than the total available.

**التلميحات:**
- احجز الحد الأدنى المطلوب أولًا. / Set aside the minimum reserve first.
- اختبر الحصة المقترحة ثم حصة أكبر بورقة. / Test the proposed share and then one sheet more.

**فكرة الحل:** القسمة مع قيد على الباقي / Maximizing an equal share with a reserve

**القانون:** `8q\leq125-10`

**الخطوات:**
- يبقى للتوزيع $125-10=115$ ورقة. تكفي $8\times14=112$ ورقة، فتبقى $13$ احتياطًا. إعطاء $15$ لكل مجموعة يحتاج إلى $120$ ولا يترك إلا خمسًا، إذن الحد الأقصى $14$. / At most $125-10=115$ sheets may be distributed. Giving 14 each uses $8\times14=112$ and leaves 13 in reserve. Giving 15 each would use 120 and leave only five, so 14 is the maximum.

**التعويض:** $8\times14=112\leq115<120=8\times15$ / $8\times14=112\leq115<120=8\times15$

**النتيجة والوحدة:** $14$ ورقة / $14$ sheets

**التحقق:** 14 لكل مجموعة تترك 13 ورقة، و15 لكل مجموعة تترك خمساً فقط. / 14 per group leaves 13 sheets; 15 leaves just five.

**الخطأ الشائع:** تترك خمس أوراق فقط، أقل من الاحتياطي المطلوب. / Leaves only five sheets, below the required reserve.

قرار المراجع المخول: PENDING — الاسم والتاريخ: غير مسجلين.

### ميزان يبدأ فوق الصفر — A scale with a positive offset

`v104-2` · grade-5 · `mass`

يشير ميزان فارغ إلى $80$ غرامًا. يزيد عرضه عن الكتلة الحقيقية بالمقدار نفسه دائمًا. عند وضع طرد عليه أظهر $2.1$ كغ. ما كتلة الطرد الفعلية بالغرام؟

An empty scale reads 80 grams. Every reading exceeds the true mass by that same amount. A parcel gives a reading of 2.1 kg. What is its true mass in grams?

**الخيارات:**
1. 2180 — يضيف انحراف الميزان بدلاً من طرحه. / Adds the offset instead of subtracting it.
2. 2080 — لا يطرح انحراف الصفر البالغ 80 غ كاملاً. / Does not subtract the full 80 g offset.
3. 2100 — يحول الوحدة فقط دون تصحيح الانحراف. / Converts the unit without correcting the offset.
4. 2020 — **صحيحة**

**التلميحات:**
- عبّر عن قراءة الطرد بالغرام. / Express the parcel reading in grams.
- هل زاد الميزان على الكتلة الحقيقية أم أنقص منها؟ / Did the scale add to the true mass or subtract from it?

**فكرة الحل:** توحيد الوحدات وتصحيح انحراف الصفر / Unit conversion and zero offset

**القانون:** `m=2.1\times1000-80`

**الخطوات:**
- القراءة $2.1\times1000=2100$ غرام. تشمل القراءة زيادة $80$ غرامًا، فنطرحها: $2100-80=2020$. التحقق: $2020+80=2100$. / The reading is $2.1\times1000=2100$ g. It includes an 80 g excess, giving $2100-80=2020$ g. Adding the offset recovers 2100 g.

**التعويض:** $2.1\times1000-80=2020$ / $2.1\times1000-80=2020$

**النتيجة والوحدة:** $2020$ غ / $2020$ g

**التحقق:** إضافة انحراف الميزان إلى 2020 غ تعيد القراءة 2100 غ. / Adding the scale offset to 2020 g recovers 2100 g.

**الخطأ الشائع:** يضيف انحراف الميزان بدلاً من طرحه. / Adds the offset instead of subtracting it.

قرار المراجع المخول: PENDING — الاسم والتاريخ: غير مسجلين.

### طريقان على خريطة — Two routes on a map

`v104-3` · grade-5 · `length`

يمثّل كل سنتيمتر على خريطة $200$ متر على الأرض. طول الطريق الأول على الخريطة $6$ سم والثاني $4.5$ سم. كم مترًا يوفّر اختيار الطريق الأقصر؟

On a map, each centimetre represents 200 metres on the ground. Two routes measure 6 cm and 4.5 cm on the map. How many metres are saved by choosing the shorter route?

**الخيارات:**
1. 300 — **صحيحة**
2. 150 — لا يطبق مقياس 200 متر لكل سنتيمتر بصورة صحيحة. / Does not apply the 200 metres per centimetre scale correctly.
3. 900 — هذا طول الطريق الأقصر لا المسافة الموفرة. / This is the shorter route's length, not the saving.
4. 1200 — هذا طول الطريق الأطول لا المسافة الموفرة. / This is the longer route's length, not the saving.

**التلميحات:**
- احسب فرق طولي الطريقين على الخريطة. / Find the difference on the map.
- ما المسافة الحقيقية المقابلة لكل سنتيمتر من الفرق؟ / How far on the ground is each centimetre of that difference?

**فكرة الحل:** مقياس الرسم وفرق الأطوال / Distance differences using scale

**القانون:** `d=(6-4.5)\times200`

**الخطوات:**
- فرق الرسم $6-4.5=1.5$ سم. فرق المسافة $1.5\times200=300$ متر. للتحقق، طولا الطريقين $1200$ و$900$ متر. / The map difference is $6-4.5=1.5$ cm. On the ground it is $1.5\times200=300$ metres. The full route distances, 1,200 and 900 metres, confirm this.

**التعويض:** $(6-4.5)\times200=300$ / $(6-4.5)\times200=300$

**النتيجة والوحدة:** $300$ م / $300$ m

**التحقق:** الطريقان 1200 و900 متر، والفرق 300 متر. / The routes are 1200 and 900 metres, differing by 300.

**الخطأ الشائع:** لا يطبق مقياس 200 متر لكل سنتيمتر بصورة صحيحة. / Does not apply the 200 metres per centimetre scale correctly.

قرار المراجع المخول: PENDING — الاسم والتاريخ: غير مسجلين.

### تسرب الماء — Measuring a leak

`v104-4` · grade-5 · `capacity`

جمع إناء $180$ مل من صنبور يسرّب الماء بمعدل ثابت خلال ست دقائق. إذا كان الإناء فارغًا عند البدء وسعته $0.75$ لتر، فبعد كم دقيقة من بدء التجميع يمتلئ؟

A container collects 180 mL in six minutes from a tap leaking at a steady rate. It starts empty and holds 0.75 litre. How many minutes after collection begins will it be full?

**الخيارات:**
1. 19 — يحسب الزمن المتبقي بعد أول ست دقائق لا الزمن منذ البداية. / Counts time remaining after the first six minutes, not total elapsed time.
2. 30 — هذا معدل التدفق بالمل في الدقيقة، لا عدد الدقائق. / This is the flow rate in mL per minute, not elapsed minutes.
3. 25 — **صحيحة**
4. 45 — عند 45 دقيقة يصل الماء إلى 1350 مل، فوق السعة. / At 45 minutes the volume would reach 1350 mL, beyond capacity.

**التلميحات:**
- احسب كمية الماء المتسربة في دقيقة. / Find the volume collected in one minute.
- اكتب السعة بالملليلتر ثم احسب الزمن منذ البداية. / Convert the capacity to millilitres, then find the time from the start.

**فكرة الحل:** ربط السعة بمعدل ملء مقاس / Relating capacity to a measured filling rate.

**القانون:** `t=\frac{750}{180/6}`

**الخطوات:**
- يتجمّع $180\div6=30$ مل كل دقيقة. سعة الإناء $750$ مل، فيلزم $750\div30=25$ دقيقة منذ بدء التجميع. أما $19$ دقيقة فهي الزمن المتبقي بعد الدقائق الست الأولى. / The tap delivers $180\div6=30$ mL per minute. The capacity is 750 mL, so filling from empty takes $750\div30=25$ minutes. Nineteen minutes is the time still needed after the first six minutes.

**التعويض:** $\frac{750}{180/6}=25$ / $\frac{750}{180/6}=25$

**النتيجة والوحدة:** $25$ دقيقة / $25$ minutes

**التحقق:** عند معدل 30 مل في الدقيقة، تعطي 25 دقيقة 750 مل. / At 30 mL per minute, 25 minutes gives 750 mL.

**الخطأ الشائع:** يحسب الزمن المتبقي بعد أول ست دقائق لا الزمن منذ البداية. / Counts time remaining after the first six minutes, not total elapsed time.

قرار المراجع المخول: PENDING — الاسم والتاريخ: غير مسجلين.

### مقارنة حدّ الشحن — A shipment at the weight limit

`v104-5` · grade-5 · `mass`

يسمح الناقل بطرد كتلته $2$ كغ على الأكثر. كتلة العلبة الفارغة $140$ غرامًا، وكتلة كل دفتر $310$ غرامات. كم دفترًا على الأكثر يوضع في العلبة؟

A parcel may weigh at most 2 kg. Its empty box weighs 140 g and each notebook weighs 310 g. What is the greatest number of notebooks the box may contain?

**الخيارات:**
1. 5 — خمسة ممكنة لكنها ليست الحد الأقصى. / Five is feasible but not the maximum.
2. 6 — **صحيحة**
3. 7 — سبعة تجعل الكتلة 2310 غ وتتجاوز الحد. / Seven gives 2310 g and exceeds the limit.
4. 8 — ثمانية تجعل الكتلة 2620 غ وتتجاوز الحد. / Eight gives 2620 g and exceeds the limit.

**التلميحات:**
- حوّل الحدّ إلى غرامات. / Convert the limit to grams.
- اطرح كتلة العلبة ثم تحقّق من قبول المساواة بالحد. / Remove the box mass, then check whether equality is allowed.

**فكرة الحل:** كتلة صافية ضمن حدّ شامل / Net mass under an inclusive limit

**القانون:** `140+310n\leq2000`

**الخطوات:**
- الحد $2000$ غرام، والمتاح للدفاتر $2000-140=1860$ غرامًا. ستة دفاتر تزن $6\times310=1860$، فيساوي الطرد الحد المسموح. الدفتر السابع يتجاوزه. / The limit is 2,000 g, leaving $2000-140=1860$ g for notebooks. Six weigh $6\times310=1860$ g, so the parcel exactly meets the limit. A seventh would exceed it.

**التعويض:** $140+6\times310=2000$ / $140+6\times310=2000$

**النتيجة والوحدة:** $6$ دفتر / $6$ notebooks

**التحقق:** ستة دفاتر مع العلبة تزن 2000 غ بالضبط؛ سبعة تزن 2310 غ. / Six notebooks plus box weigh exactly 2000 g; seven weigh 2310 g.

**الخطأ الشائع:** خمسة ممكنة لكنها ليست الحد الأقصى. / Five is feasible but not the maximum.

قرار المراجع المخول: PENDING — الاسم والتاريخ: غير مسجلين.

### سجلّ المسافة — A distance record

`v104-6` · grade-5 · `metric-conversion`

في سجلّ رحلة كُتبت المسافة $3$ كيلومترات و$45$ مترًا. أي عدد عشري يمثّل المسافة نفسها بالكيلومترات؟

A journey record gives a distance of 3 kilometres and 45 metres. Which decimal gives that same distance in kilometres?

**الخيارات:**
1. 3.45 — يعامل 45 متراً كأنها 450 متراً. / Treats 45 metres as 450 metres.
2. 3.0045 — يعامل 45 متراً كأنها 4.5 أمتار. / Treats 45 metres as 4.5 metres.
3. 34.5 — يغيّر مقدار الكيلومترات الأصلية تغييراً كبيراً. / Changes the original kilometre magnitude substantially.
4. 3.045 — **صحيحة**

**التلميحات:**
- ما الجزء من الكيلومتر الذي يمثله متر واحد؟ / What fraction of a kilometre is one metre?
- حوّل الأمتار وحدها ثم أضف الكيلومترات الكاملة. / Convert just the metres, then add the whole kilometres.

**فكرة الحل:** القيمة المنزلية عند التحويل / Decimal place value in conversion

**القانون:** `d=3+\frac{45}{1000}`

**الخطوات:**
- لأن الكيلومتر $1000$ متر، فإن $45$ مترًا تساوي $45\div1000=0.045$ كم. إضافة الثلاثة تعطينا $3.045$ كم. نتحقق بضربها في $1000$ لنحصل على $3045$ مترًا. / A kilometre is 1,000 m, so 45 m is $45\div1000=0.045$ km. Adding three gives $3.045$ km. Multiplying back by 1,000 gives 3,045 m.

**التعويض:** $3+\frac{45}{1000}=3.045$ / $3+\frac{45}{1000}=3.045$

**النتيجة والوحدة:** $3.045$ كم / $3.045$ km

**التحقق:** ضرب 3.045 في ألف يعيد 3045 متراً. / Multiplying 3.045 by 1000 gives 3045 metres.

**الخطأ الشائع:** يعامل 45 متراً كأنها 450 متراً. / Treats 45 metres as 450 metres.

قرار المراجع المخول: PENDING — الاسم والتاريخ: غير مسجلين.

### عجلة قياس المسافة — A measuring wheel

`v104-7` · grade-5 · `length`

عايرت سلمى عجلة قياس على أرض مستوية. في عشر دورات كاملة دون انزلاق تقدّمت العجلة $4$ أمتار. ثم قاست بها مساراً آخر على أرض مستوية، فدارت $15$ دورة كاملة دون انزلاق. ما طول المسار الآخر بالمتر؟

Salma calibrates a measuring wheel on level ground. Ten complete turns without slipping carry it 4 metres. On another level path it makes 15 complete turns without slipping. How long is the other path in metres?

**الخيارات:**
1. 6 — **صحيحة**
2. 4.5 — تساوي 11.25 دورة عند معدل 0.4 متر، لا 15 دورة. / Corresponds to 11.25 turns at 0.4 m each, not 15.
3. 10 — لا يحافظ على التناسب بين عدد الدورات والمسافة. / Does not preserve the distance-per-turn ratio.
4. 60 — يضرب 15 في مسافة عشر دورات دون قسمة على عشرة. / Multiplies 15 by the distance for ten turns without dividing by ten.

**التلميحات:**
- ماذا تمثّل دورة واحدة من حيث المسافة؟ / What distance does a single turn represent?
- يمكنك تجزئة الدورات الخمس عشرة إلى عشر دورات وخمس. / You can split fifteen turns into ten turns and five turns.

**فكرة الحل:** معايرة وحدة طول متكررة / Calibrating a repeated unit of distance.

**القانون:** `d=15\times\frac4{10}`

**الخطوات:**
- العشر دورات تقطع $4$ أمتار. خمس دورات هي نصف عشر، فتقطع مترين. تقطع الدورات الخمس عشرة $4+2=6$ أمتار. ويمكن التحقق باستعمال مسافة الدورة الواحدة: $15\times0.4=6$. / Ten turns cover 4 metres. Five turns are half as many, so they cover 2 metres. Fifteen turns cover $4+2=6$ metres. Checking by the distance per turn gives $15\times0.4=6$.

**التعويض:** $15\times\frac4{10}=6$ / $15\times\frac4{10}=6$

**النتيجة والوحدة:** $6$ م / $6$ m

**التحقق:** الدورة الواحدة 0.4 متر، وخمس عشرة دورة تعطي ستة أمتار. / One turn is 0.4 m; fifteen turns give six metres.

**الخطأ الشائع:** تساوي 11.25 دورة عند معدل 0.4 متر، لا 15 دورة. / Corresponds to 11.25 turns at 0.4 m each, not 15.

قرار المراجع المخول: PENDING — الاسم والتاريخ: غير مسجلين.

### كمية الماء المنقولة — Water transferred between jugs

`v104-8` · grade-5 · `capacity`

في الإبريق الأول $900$ مل وفي الثاني $300$ مل. صُبّ بعض الماء من الأول إلى الثاني حتى تساوت الكميتان. كم ملليلترًا انتقل؟

One jug holds 900 mL of water and a second holds 300 mL. Water is poured from the first into the second until they contain equal amounts. How many millilitres were transferred?

**الخيارات:**
1. 600 — ينقل الفرق كله فتتبادل الكميتان ولا تتساويان. / Transfers the entire difference, swapping rather than equalizing the amounts.
2. 150 — ينقل ربع الفرق فقط فتظل الكميتان غير متساويتين. / Transfers only a quarter of the difference, leaving unequal amounts.
3. 450 — ينقل 450 مل فتكون الكميتان 450 و750 مل. / Transferring 450 mL leaves 450 and 750 mL.
4. 300 — **صحيحة**

**التلميحات:**
- احسب كمية الماء في الإبريقين معًا. / Find the total water in both jugs.
- قارن حصة الإبريق الثاني بعد التساوي بما كان فيه أولًا. / Compare the second jug’s equal share with its starting amount.

**فكرة الحل:** ثبات كمية السائل عند النقل / Conserving volume during transfer

**القانون:** `900-x=300+x`

**الخطوات:**
- المجموع $900+300=1200$ مل، وبعد التساوي في كل إبريق $600$ مل. زاد الثاني من $300$ إلى $600$، فنُقل $300$ مل. والأول صار فيه $900-300=600$ مل. / The total is $900+300=1200$ mL, so each jug ends with 600 mL. The second gains $600-300=300$ mL. The first also ends at $900-300=600$ mL.

**التعويض:** $x=\frac{900-300}{2}=300$ / $x=\frac{900-300}{2}=300$

**النتيجة والوحدة:** $300$ مل / $300$ mL

**التحقق:** بعد نقل 300 مل يصبح في كل إبريق 600 مل، ويبقى المجموع 1200 مل. / Transferring 300 mL leaves 600 in each jug and conserves the total 1200.

**الخطأ الشائع:** ينقل الفرق كله فتتبادل الكميتان ولا تتساويان. / Transfers the entire difference, swapping rather than equalizing the amounts.

قرار المراجع المخول: PENDING — الاسم والتاريخ: غير مسجلين.

### اختيار قطعة بديلة — Choosing a replacement strip

`v104-9` · grade-5 · `metric-conversion`

يجب أن يكون طول قطعة بديلة بين $7.5$ سم و$8$ سم شاملًا الحدّين. أي قطعة من الأطوال المقاسة بالملليمتر تصلح؟

A replacement strip must be at least 7.5 cm long and at most 8 cm long. Which listed length in millimetres meets that requirement?

**الخيارات:**
1. 74 — 74 مم أقل من الحد الأدنى 75 مم. / 74 mm is below the minimum 75 mm.
2. 81 — 81 مم أعلى من الحد الأقصى 80 مم. / 81 mm is above the maximum 80 mm.
3. 78 — **صحيحة**
4. 750 — 750 مم تساوي 75 سم، وتتجاوز المجال بكثير. / 750 mm equals 75 cm, far above the allowed range.

**التلميحات:**
- كم ملليمترًا في السنتيمتر؟ / How many millimetres are in a centimetre?
- حوّل الحدّين كليهما إلى الملليمتر قبل المقارنة. / Convert both endpoints to millimetres before comparing.

**فكرة الحل:** مقارنة مجال بعد توحيد الوحدة / Comparing with a range in common units

**القانون:** `75\leq L\leq80`

**الخطوات:**
- الحد الأدنى $7.5\times10=75$ مم والأعلى $8\times10=80$ مم. يقع $78$ مم بينهما. الخيار $74$ أقصر من المطلوب و$81$ و$750$ أطول منه. / The minimum is $7.5\times10=75$ mm and the maximum is $8\times10=80$ mm. The 78 mm strip lies in that range. The 74 mm strip is too short, and 81 and 750 mm are too long.

**التعويض:** $75\leq78\leq80$ / $75\leq78\leq80$

**النتيجة والوحدة:** $78$ مم / $78$ mm

**التحقق:** 78 مم تساوي 7.8 سم وتقع داخل المجال. / 78 mm equals 7.8 cm, inside the required interval.

**الخطأ الشائع:** 74 مم أقل من الحد الأدنى 75 مم. / 74 mm is below the minimum 75 mm.

قرار المراجع المخول: PENDING — الاسم والتاريخ: غير مسجلين.

### قراءة رصيد مدين — Interpreting a debt balance

`v105-9` · grade-6 · `primary-signed-rational-number-sense`

يمثّل الرصيد السالب في حساب مبسط مبلغًا مستحقًا على صاحبه، والرصيد الموجب مبلغًا يملكه. رصيد سلمى $-12$ وحدة نقدية، وعليها دين أقل من دين أخيها رامي بمقدار $5$ وحدات. ما رصيد رامي؟

In a simplified account, a negative balance represents money owed and a positive balance money owned. Salma's balance is $-12$ currency units. She owes $5$ units less than her brother Rami. What is Rami's balance?

**الخيارات:**
1. -7 — ينقص مبلغ الدين بدلاً من زيادته بخمس وحدات. / Decreases the debt instead of increasing it by five.
2. 17 — يعطي مقدار الدين بإشارة موجبة رغم أنه رصيد مدين. / Gives the debt magnitude with a positive sign despite an owed balance.
3. -17 — **صحيحة**
4. 7 — ينقص مبلغ الدين ويعطيه إشارة موجبة أيضاً. / Decreases the debt and also assigns a positive sign.

**التلميحات:**
- مقدار دين سلمى هو $12$ وحدة. / Salma's debt has magnitude $12$.
- هل دين رامي أكبر أم أصغر من ذلك المقدار؟ / Is Rami's debt greater or smaller than that amount?

**فكرة الحل:** مقارنة مقدار الدين مع ترتيب الرصيد الموقّع / Comparing debt amounts and signed balances.

**القانون:** `b=-(12+5)=-17`

**الخطوات:**
- رامي مدين بمبلغ أكبر، مقداره $12+5=17$ وحدة. لأن الرصيد يمثّل دينًا، نكتب $-17$. للتحقق: $17-12=5$ و$-17<-12$. / Rami owes a larger amount, $12+5=17$ units. Since the balance represents debt, it is $-17$. The debt difference is $17-12=5$, and $-17<-12$.

**التعويض:** $-(12+5)=-17$ / $-(12+5)=-17$

**النتيجة والوحدة:** $-17$ وحدة نقدية / $-17$ currency units

**التحقق:** دين 17 يزيد على دين 12 بخمس وحدات، ورصيده -17. / A debt of 17 exceeds a debt of 12 by five units, giving balance -17.

**الخطأ الشائع:** ينقص مبلغ الدين بدلاً من زيادته بخمس وحدات. / Decreases the debt instead of increasing it by five.

قرار المراجع المخول: PENDING — الاسم والتاريخ: غير مسجلين.

## P1-04 (10)

[المصدر](BANK_GOAL1_CLOSEOUT_P1_04_CHECKPOINT_20261201.json) · Git blob `9789327893e118bd6024c24546e1485c4a130e9f`

### موازنة كميتين بالنقل — Balancing quantities by transfer

`growth-v106-grade-7-transfer-balance` · grade-7 · `middle-linear-equations`

في الصندوق الأول $2x$ كرة، وفي الثاني $x+3$ كرات. نُقلت $4$ كرات من الأول إلى الثاني فأصبح العددان متساويين. ما قيمة $x$؟

The first box contains $2x$ balls and the second contains $x+3$ balls. Four balls are transferred from the first to the second, making the counts equal. What is $x$?

**الخيارات:**
1. 3 — يوازن العددين قبل النقل. / Balances the counts before the transfer.
2. 7 — يحسب أثر النقل على صندوق واحد فقط. / Accounts for the transfer on only one box.
3. 11 — **صحيحة**
4. 15 — يضيف أربع كرات زائدة بعد احتساب النقل. / Adds an extra four balls after accounting for the transfer.

**التلميحات:**
- اكتب عدد الكرات في كل صندوق بعد النقل. / Write each count after the transfer.
- ساوِ التعبيرين واعزل المجهول. / Set the expressions equal and isolate the unknown.

**فكرة الحل:** ساوِ التعبيرين واعزل المجهول. / Set the expressions equal and isolate the unknown.

**القانون:** `2x-4=x+3+4`

**الخطوات:**
- بعد النقل يصبح العددان $2x-4$ و$x+7$. / After the transfer, the counts are $2x-4$ and $x+7$.
- نطرح $x$ من الطرفين ثم نضيف $4$. / Subtract $x$ from both sides, then add $4$.

**التعويض:** $x=7+4=11$ / $x=7+4=11$

**النتيجة والوحدة:** $11$ كرة / $11$ balls

**التحقق:** قبل النقل العددان $22,14$ وبعده $18,18$. / Before transfer the counts are $22,14$; afterward both are $18$.

**الخطأ الشائع:** نسيان أن النقل ينقص صندوقاً ويزيد الآخر. / Forgetting that transfer decreases one box and increases the other.

قرار المراجع المخول: PENDING — الاسم والتاريخ: غير مسجلين.

### حد أدنى للمتوسط — Minimum average threshold

`growth-v108-grade-7-minimum-average-integer` · grade-7 · `inequality-contexts`

حصل طالب على الدرجات $12,15,17$ في ثلاثة اختبارات، الدرجة القصوى لكل منها $20$. ما أقل درجة صحيحة في اختبار رابع من $20$ تجعل متوسط الاختبارات الأربعة لا يقل عن $16$؟

A student scored $12,15,17$ on three tests, each out of $20$. What is the smallest integer score on a fourth test out of $20$ that makes the four-test mean at least $16$?

**الخيارات:**
1. 16 — هذا المتوسط المطلوب لا الدرجة اللازمة. / This is the target mean, not the required score.
2. 18 — مجموع الدرجات يصبح $62$ وهو أقل من $64$. / The total becomes $62$, less than $64$.
3. 19 — مجموع الدرجات يصبح $63$. / The total becomes $63$.
4. 20 — **صحيحة**

**التلميحات:**
- احسب المجموع المطلوب لأربعة اختبارات. / Find the total required for four tests.
- اطرح مجموع الدرجات المعروفة. / Subtract the sum of the known scores.

**فكرة الحل:** احسب المجموع المطلوب لأربعة اختبارات. / Find the total required for four tests.

**القانون:** `\frac{12+15+17+x}{4}\ge16`

**الخطوات:**
- مجموع الثلاثة هو $44$. / The three scores sum to $44$.
- نحتاج $44+x\ge64$. / We need $44+x\ge64$.

**التعويض:** $x\ge20$ / $x\ge20$

**النتيجة والوحدة:** $20$ درجة / $20$ points

**التحقق:** الدرجة $20$ تعطي متوسطاً $16$ والدرجة $19$ تعطي $15.75$. / A score of $20$ gives a mean of $16$; $19$ gives $15.75$.

**الخطأ الشائع:** استخدام المتوسط المطلوب كدرجة الاختبار الرابع. / Using the target mean as the fourth score.

قرار المراجع المخول: PENDING — الاسم والتاريخ: غير مسجلين.

### بلوغ تكرار نسبي مستهدف — Reaching a target relative frequency

`growth-v110-grade-8-success-run-target-frequency` · grade-8 · `frequency`

نجح حساس في $6$ اختبارات من أصل $10$. إذا نجح في كل اختبار تالٍ، فما أقل عدد من الاختبارات الإضافية اللازمة ليبلغ معدل النجاح $75\%$ على الأقل؟

A sensor passed $6$ of $10$ tests. If it passes every subsequent test, what is the fewest additional tests needed to reach a pass rate of at least $75\%$?

**الخيارات:**
1. 2 — يثبت المقام عند عشرة أثناء إضافة النجاحات. / Holds the denominator at ten while adding passes.
2. 4 — هذا عدد الإخفاقات الأصلية. / This is the original number of failures.
3. 6 — **صحيحة**
4. 5 — بعد خمسة اختبارات تكون النسبة أقل من الهدف. / After five more tests the rate is below the target.

**التلميحات:**
- عند كل نجاح جديد يزيد عدد النجاحات وعدد الاختبارات معاً. / Each new pass increases both the pass count and the test count.
- عبّر عن العدد الإضافي بالرمز $k$ وقارن الكسر الجديد بثلاثة أرباع. / Write $k$ for the additional tests and compare the updated fraction with three quarters.

**فكرة الحل:** عند كل نجاح جديد يزيد عدد النجاحات وعدد الاختبارات معاً. / Each new pass increases both the pass count and the test count.

**القانون:** `\frac{6+k}{10+k}\ge\frac34`

**الخطوات:**
- المقام موجب، لذا نضرب الطرفين فنحصل على $4(6+k)\ge3(10+k)$. / The denominator is positive, so cross-multiplying gives $4(6+k)\ge3(10+k)$.
- بالتوسيع والتجميع نحصل على $24+4k\ge30+3k$، ومنه $k\ge6$. / Expanding gives $24+4k\ge30+3k$, hence $k\ge6$.

**التعويض:** $12/16=3/4$ / $12/16=3/4$

**النتيجة والوحدة:** $6$ اختبارات / $6$ tests

**التحقق:** خمسة نجاحات تعطي $11/15<3/4$، وستة تعطي $12/16=3/4$. / Five passes give $11/15<3/4$, while six give $12/16=3/4$.

**الخطأ الشائع:** يثبت المقام عند عشرة أثناء إضافة النجاحات. / Holds the denominator at ten while adding passes.

قرار المراجع المخول: PENDING — الاسم والتاريخ: غير مسجلين.

### حجم السجل الممكن — A possible log size

`growth-v111-grade-8-exact-rate-feasible-size` · grade-8 · `frequency`

كانت نسبة النجاح في سجل تجارب $37.5\%$ بالضبط. أي عدد من الخيارات يمكن أن يكون العدد الكلي للتجارب؟

A test log reports an exact success rate of $37.5\%$. Which option could be the total number of tests?

**الخيارات:**
1. 18 — يستلزم هذا العدد $6.75$ نجاحاً. / This total would require $6.75$ successes.
2. 24 — **صحيحة**
3. 20 — يستلزم هذا العدد $7.5$ نجاحاً. / This total would require $7.5$ successes.
4. 30 — يستلزم هذا العدد $11.25$ نجاحاً. / This total would require $11.25$ successes.

**التلميحات:**
- حوّل النسبة إلى كسر في أبسط صورة. / Write the rate as a fraction in lowest terms.
- عدد النجاحات يجب أن يكون صحيحاً. / The number of successes must be a whole number.

**فكرة الحل:** حوّل النسبة إلى كسر في أبسط صورة. / Write the rate as a fraction in lowest terms.

**القانون:** `h=\frac{3n}{8}`

**الخطوات:**
- النسبة تساوي $3/8$. بما أن $3$ و$8$ أوليان فيما بينهما، يجب أن يكون $n$ من مضاعفات $8$. / The rate equals $3/8$. Since $3$ and $8$ are coprime, $n$ must be a multiple of $8$.
- من بين الأعداد المعروضة، يقبل $24$ وحده القسمة على $8$. / Among the choices, only $24$ is divisible by $8$.

**التعويض:** $3\times24/8=9$ / $3\times24/8=9$

**النتيجة والوحدة:** $24$ اختبارًا / $24$ tests

**التحقق:** تسع تجارب ناجحة من أصل $24$ تعطي النسبة المطلوبة تماماً. / Nine successes in $24$ tests give the exact rate.

**الخطأ الشائع:** يستلزم هذا العدد $11.25$ نجاحاً. / This total would require $11.25$ successes.

قرار المراجع المخول: PENDING — الاسم والتاريخ: غير مسجلين.

### مدة تشغيل مضختين — Two pumps and a time window

`growth-v112-grade-8-growth-drain-window` · grade-8 · `inequality-contexts`

يحوي حوض $31$ لتراً. تدخل مضخة $6$ لترات في الدقيقة وتُخرج أخرى $2$ في الدقيقة في الوقت نفسه بمعدلين ثابتين. بعد كم دقيقة كاملة لأول مرة يصبح الحجم أكبر من $55$ لتراً؟

A tank starts with $31$ litres. One pump adds $6$ litres per minute while another removes $2$ per minute, both at constant rates. At which whole minute does the volume first exceed $55$ litres?

**الخيارات:**
1. 4 — يتجاهل التصريف ويقبل الوصول إلى الحد فقط. / Ignores outflow and accepts merely reaching the threshold.
2. 6 — هذه لحظة المساواة. / This is the time of equality.
3. 8 — يتجاوز أول قراءة صالحة بدقيقة. / Skips the first valid reading by one minute.
4. 7 — **صحيحة**

**التلميحات:**
- احسب التغير الصافي في دقيقة. / Find the net change in one minute.
- اختبر لحظة المساواة والقراءة التالية لها. / Check the equality time and the next reading.

**فكرة الحل:** احسب التغير الصافي في دقيقة. / Find the net change in one minute.

**القانون:** `31+(6-2)t>55`

**الخطوات:**
- يزداد الحجم بمقدار $4$ لترات في الدقيقة. / Volume increases by $4$ litres per minute.
- من $4t>24$ نجد $t>6$، وأول دقيقة كاملة بعدها هي السابعة. / From $4t>24$ we get $t>6$, so the first whole minute afterward is minute seven.

**التعويض:** $31+4\times7=59$ / $31+4\times7=59$

**النتيجة والوحدة:** $7$ دقائق / $7$ minutes

**التحقق:** الحجم عند الدقيقتين السادسة والسابعة هو $55$ ثم $59$ لتراً. / The volumes at minutes six and seven are $55$ and $59$ litres.

**الخطأ الشائع:** يتجاوز أول قراءة صالحة بدقيقة. / Skips the first valid reading by one minute.

قرار المراجع المخول: PENDING — الاسم والتاريخ: غير مسجلين.

### مفتاحان على حامل — Two keys on a holder

`growth-v113-grade-9-locked-pair-keyring` · grade-9 · `sample-spaces`

توجد خمسة مفاتيح مختلفة. نختار مفتاحين لحامل واحد دون اعتبار للترتيب، لكن مفتاحَي المخزن لا يجوز وضعهما معاً. كم اختياراً مسموحاً؟

Five distinct keys are available. Choose two for one holder, ignoring order, but the two storage keys may not be chosen together. How many choices are allowed?

**الخيارات:**
1. 18 — يعد الأزواج المسموحة مرتبة. / Counts allowed pairs in both orders.
2. 9 — **صحيحة**
3. 3 — يستبعد مفتاحَي المخزن تماماً. / Removes both storage keys entirely.
4. 8 — يطرح الزوج المحظور مرتين. / Subtracts the forbidden pair twice.

**التلميحات:**
- احسب أولاً جميع الأزواج غير المرتبة. / Count all unordered pairs first.
- كم زوجاً ممنوعاً تحدد العبارة؟ / How many forbidden pairs does the rule specify?

**فكرة الحل:** احسب أولاً جميع الأزواج غير المرتبة. / Count all unordered pairs first.

**القانون:** `N=\frac{5\times4}{2}-1`

**الخطوات:**
- يوجد $10$ أزواج قبل تطبيق الشرط. / There are $10$ pairs before applying the rule.
- نستبعد زوج مفتاحَي المخزن فقط. يجوز استخدام أحدهما مع مفتاح آخر. / Exclude just the pair of storage keys. Either may still be paired with a different key.

**التعويض:** $10-1=9$ / $10-1=9$

**النتيجة والوحدة:** $9$ اختيارات / $9$ choices

**التحقق:** توجد ثلاثة أزواج من المفاتيح الأخرى و$2\times3=6$ أزواج مختلطة. / There are three pairs of other keys and $2\times3=6$ mixed pairs.

**الخطأ الشائع:** يطرح الزوج المحظور مرتين. / Subtracts the forbidden pair twice.

قرار المراجع المخول: PENDING — الاسم والتاريخ: غير مسجلين.

### نتيجة اختبار بمعامل مضاعف — A double-weighted assessment

`growth-v114-grade-9-missing-average-score` · grade-9 · `solve-linear-inequalities`

حصل طالب على درجتين $65$ و$80$ في اختبارين وزن كل منهما واحد، ووزن الاختبار النهائي اثنان. ما أصغر عدد صحيح يمكن أن يحصل عليه في الاختبار النهائي ليصبح المتوسط الموزون $78$ على الأقل؟

A student scored $65$ and $80$ on two tests with weight one each. The final test has weight two. What is the least integer final score giving a weighted mean of at least $78$?

**الخيارات:**
1. 83 — يقرّب إلى الأسفل فيخالف الحد الأدنى. / Rounds down below the threshold.
2. 89 — يعامل الاختبارات الثلاثة بأوزان متساوية. / Gives all tests equal weight.
3. 84 — **صحيحة**
4. 78 — يساوي الدرجة المطلوبة بالمتوسط المستهدف. / Equates the required score with the target mean.

**التلميحات:**
- اضرب كل درجة في وزنها. / Multiply each score by its weight.
- اقسم المجموع الموزون على مجموع الأوزان. / Divide the weighted total by the sum of the weights.

**فكرة الحل:** اضرب كل درجة في وزنها. / Multiply each score by its weight.

**القانون:** `(65+80+2x)/4\ge78`

**الخطوات:**
- نضرب في أربعة فنحصل على $145+2x\ge312$. / Multiplying by four gives $145+2x\ge312$.
- ينتج $x\ge83.5$، فنختار أصغر عدد صحيح يحقق الحد. / This gives $x\ge83.5$; choose the smallest qualifying integer.

**التعويض:** $167/2=83.5$ / $167/2=83.5$

**النتيجة والوحدة:** $84$ درجة / $84$ points

**التحقق:** الدرجة $83$ تعطي $77.75$، والدرجة $84$ تعطي $78.25$. / A score of $83$ gives $77.75$, while $84$ gives $78.25$.

**الخطأ الشائع:** يساوي الدرجة المطلوبة بالمتوسط المستهدف. / Equates the required score with the target mean.

قرار المراجع المخول: PENDING — الاسم والتاريخ: غير مسجلين.

### توزيع المقاعد بين مجموعتين — Allocating seats between two groups

`growth-v114-grade-9-integer-budget-two-groups` · grade-9 · `solve-linear-inequalities`

تشارك مجموعتان في نشاط يضم $42$ طالباً. يجب أن يكون عدد طلاب المجموعة الأولى أكبر من ضعف عدد الثانية. ما أكبر عدد ممكن لطلاب المجموعة الثانية؟

Two groups contain $42$ students in total. The first must have strictly more than twice as many students as the second. What is the greatest possible size of the second group?

**الخيارات:**
1. 21 — يفترض مجموعتين متساويتين. / Assumes equal groups.
2. 14 — يقبل المساواة الممنوعة. / Allows the forbidden equality.
3. 28 — يعطي حجم المجموعة الأكبر عند المساواة. / Gives the larger group's size at equality.
4. 13 — **صحيحة**

**التلميحات:**
- اكتب عدد طلاب الأولى بدلالة عدد طلاب الثانية. / Express the first group's size using the second's size.
- تساوي الأولى مع ضعف الثانية لا يكفي. / Equality with twice the second size is insufficient.

**فكرة الحل:** اكتب عدد طلاب الأولى بدلالة عدد طلاب الثانية. / Express the first group's size using the second's size.

**القانون:** `42-x>2x`

**الخطوات:**
- نضيف $x$ إلى الطرفين فنجد $42>3x$. / Adding $x$ to both sides gives $42>3x$.
- إذن $x<14$، وأكبر عدد صحيح مسموح هو $13$. / Thus $x<14$, and the largest allowed integer is $13$.

**التعويض:** $42/3=14$ / $42/3=14$

**النتيجة والوحدة:** $13$ طالبًا / $13$ students

**التحقق:** عند $13$ تكون الأولى $29>26$، وعند $14$ تكون $28=28$. / With $13$ the first has $29>26$; with $14$ it has $28=28$.

**الخطأ الشائع:** يعطي حجم المجموعة الأكبر عند المساواة. / Gives the larger group's size at equality.

قرار المراجع المخول: PENDING — الاسم والتاريخ: غير مسجلين.

### كم قطعة يجب تجهيزها؟ — Allowing for damaged pieces

`growth-v114-grade-9-breakage-guarantee` · grade-9 · `solve-linear-inequalities`

يحتاج عرض مدرسي إلى $50$ قطعة سليمة على الأقل. تُصنع القطع في دفعات من $8$، وقد تتلف حتى $3$ قطع من الإنتاج كله. ما أقل عدد من الدفعات يضمن كفاية القطع؟

A school display needs at least $50$ intact pieces. Pieces are made in batches of $8$, and up to $3$ pieces from the entire run may be damaged. What is the least number of batches that guarantees enough intact pieces?

**الخيارات:**
1. 6 — يقرّب إلى الأسفل فلا يضمن الكفاية. / Rounds down and fails the guarantee.
2. 7 — **صحيحة**
3. 10 — يضيف ثلاث دفعات كاملة تعويضاً عن ثلاث قطع. / Adds three whole batches to compensate for three pieces.
4. 53 — هذا عدد القطع المطلوبة قبل التلف، لا عدد الدفعات. / This is the required number of pieces before damage, rather than batches.

**التلميحات:**
- اختبر الحالة التي تتلف فيها أكبر كمية مسموحة. / Test the case with the greatest allowed damage.
- عدد الدفعات عدد صحيح. / The batch count is an integer.

**فكرة الحل:** اختبر الحالة التي تتلف فيها أكبر كمية مسموحة. / Test the case with the greatest allowed damage.

**القانون:** `8b-3\ge50`

**الخطوات:**
- نحتاج إلى إنتاج $53$ قطعة على الأقل قبل التلف. / At least $53$ pieces must be produced before damage.
- نقسم على ثمانية ونأخذ أصغر عدد صحيح يحقق المتباينة. / Divide by eight and take the least integer satisfying the inequality.

**التعويض:** $b\ge53/8=6.625$ / $b\ge53/8=6.625$

**النتيجة والوحدة:** $7$ دفعات / $7$ batches

**التحقق:** تبقى $45$ قطعة فقط من ست دفعات في أسوأ حالة، و$53$ من سبع دفعات. / Six batches leave only $45$ in the worst case, while seven leave $53$.

**الخطأ الشائع:** يضيف ثلاث دفعات كاملة تعويضاً عن ثلاث قطع. / Adds three whole batches to compensate for three pieces.

قرار المراجع المخول: PENDING — الاسم والتاريخ: غير مسجلين.

### متوسط بعد تحويل الوحدة — Mean after a unit conversion

`growth-v115-grade-10-baseline-index` · grade-10 · `secondary-arithmetic-mean`

حُوِّلت جميع قراءات درجة الحرارة من الدرجة المئوية إلى الفهرنهايت بالعلاقة $F=1.8C+32$. إذا كان متوسط القراءات بالفهرنهايت $68$، فما متوسط القراءات الأصلية بالدرجة المئوية؟

Every temperature reading was converted from Celsius using $F=1.8C+32$. If the mean in Fahrenheit is $68$, what was the original Celsius mean?

**الخيارات:**
1. 20 — **صحيحة**
2. 36 — يطرح الثابت فقط. / Subtracts the constant only.
3. 64.8 — يضرب في معامل التحويل بدلاً من القسمة عليه. / Multiplies by the scale factor instead of dividing.
4. 154.4 — يحوّل بالاتجاه المعاكس للمطلوب. / Converts in the opposite direction.

**التلميحات:**
- طبّق العلاقة على متوسط القراءات. / Apply the conversion to the mean.
- اعكس الإضافة قبل عكس الضرب. / Undo the addition before undoing multiplication.

**فكرة الحل:** طبّق العلاقة على متوسط القراءات. / Apply the conversion to the mean.

**القانون:** `\bar F=1.8\bar C+32`

**الخطوات:**
- يضاف $32$ إلى كل قراءة، لذلك يضاف $32$ إلى المتوسط أيضاً. / Adding $32$ to every reading adds $32$ to the mean.
- بعد طرح $32$ يتبقى $36$ وهو $1.8$ مرة المتوسط الأصلي. / Subtracting $32$ leaves $36$, or $1.8$ times the original mean.

**التعويض:** $36/1.8=20$ / $36/1.8=20$

**النتيجة والوحدة:** $20$ درجة مئوية / $20$ degrees Celsius

**التحقق:** بالتعويض $1.8\times20+32=68$. / Substitution gives $1.8\times20+32=68$.

**الخطأ الشائع:** يضرب في معامل التحويل بدلاً من القسمة عليه. / Multiplies by the scale factor instead of dividing.

قرار المراجع المخول: PENDING — الاسم والتاريخ: غير مسجلين.

## P1-05 (10)

[المصدر](BANK_GOAL1_CLOSEOUT_P1_05_CHECKPOINT_20261201.json) · Git blob `20f399bbe81b0c9703d12f877b382ef02aa8a712`

### استنتاج عدد المشاركين — Inferring the original count

`growth-v115-grade-10-mean-change-infer-count` · grade-10 · `secondary-arithmetic-mean`

متوسط نقاط فريق $14$. عند انضمام مشارك حصل على $26$ نقطة ارتفع المتوسط إلى $15$. كم مشاركاً كان في الفريق أصلاً؟

A team's mean score was $14$. After a participant with $26$ points joined, the mean rose to $15$. How many participants were originally on the team?

**الخيارات:**
1. 12 — يعطي العدد بعد الانضمام. / Gives the count after joining.
2. 11 — **صحيحة**
3. 26 — يستخدم نقاط المشارك بوصفها عدداً للمشاركين. / Uses the new score as a count.
4. 15 — يستخدم المتوسط الجديد بوصفه عدداً للمشاركين. / Uses the new mean as a count.

**التلميحات:**
- عبّر عن المجموع الأصلي باستخدام عدد مجهول. / Write the old total using an unknown count.
- يزداد المقام واحداً بانضمام المشارك. / Adding a participant increases the denominator by one.

**فكرة الحل:** عبّر عن المجموع الأصلي باستخدام عدد مجهول. / Write the old total using an unknown count.

**القانون:** `14n+26=15(n+1)`

**الخطوات:**
- المجموع الجديد هو $14n+26$ لعدد $n+1$ مشاركاً. / The new total is $14n+26$ for $n+1$ participants.
- نفك القوس ونطرح $14n+15$ من الطرفين. / Expand and subtract $14n+15$ from both sides.

**التعويض:** $n=26-15=11$ / $n=26-15=11$

**النتيجة والوحدة:** $11$ مشاركًا / $11$ participants

**التحقق:** $(11\times14+26)/12=15$. / The new mean is $(11\times14+26)/12=15$.

**الخطأ الشائع:** يستخدم نقاط المشارك بوصفها عدداً للمشاركين. / Uses the new score as a count.

قرار المراجع المخول: PENDING — الاسم والتاريخ: غير مسجلين.

### متوسط معروض بعد التقريب — A rounded mean

`growth-v115-grade-10-rounding-feasible-total` · grade-10 · `secondary-arithmetic-mean`

سُجّلت ست درجات صحيحة. قُرِّب متوسطها إلى أقرب عُشر فظهر $7.3$. ما مجموع الدرجات؟

Six integer scores have a mean displayed as $7.3$ after rounding to the nearest tenth. What is their sum?

**الخيارات:**
1. 43 — متوسطه يقرّب إلى $7.2$. / Its mean rounds to $7.2$.
2. 43.8 — ضرب متوسطاً مقرّباً وعدّه دقيقاً. / Treats the rounded mean as exact.
3. 45 — متوسطه $7.5$. / Its mean is $7.5$.
4. 44 — **صحيحة**

**التلميحات:**
- حدّد مجال المتوسط قبل التقريب. / Find the interval of unrounded means.
- المجموع يجب أن يكون عدداً صحيحاً. / The total must be an integer.

**فكرة الحل:** حدّد مجال المتوسط قبل التقريب. / Find the interval of unrounded means.

**القانون:** `7.25\le S/6<7.35`

**الخطوات:**
- يقع المجموع بين $43.5$ و$44.1$ تقريباً وفق حدود التقريب. / The rounding bounds put the total between $43.5$ and $44.1$.
- العدد الصحيح الوحيد داخل المجال هو $44$؛ اختيار قاعدة التعادل لا يؤثر هنا. / The only integer in the interval is $44$; the tie convention cannot affect this result.

**التعويض:** $44/6\approx7.333$ / $44/6\approx7.333$

**النتيجة والوحدة:** $44$ نقطة / $44$ points

**التحقق:** للمجموعين المجاورين متوسطان $43/6$ و$45/6$، ولا يقرّب أي منهما إلى $7.3$. / The neighbouring totals give $43/6$ and $45/6$, neither of which rounds to $7.3$.

**الخطأ الشائع:** متوسطه $7.5$. / Its mean is $7.5$.

قرار المراجع المخول: PENDING — الاسم والتاريخ: غير مسجلين.

### نقاط شبكية على قطعة — Lattice points on a segment

`growth-v117-grade-10-grid-integer-points` · grade-10 · `coordinate-lines`

كم نقطة ذات إحداثيين صحيحين تقع على القطعة من $(1,2)$ إلى $(7,6)$، بما في ذلك الطرفان؟

How many points with two integer coordinates lie on the segment from $(1,2)$ to $(7,6)$, including both endpoints?

**الخيارات:**
1. 2 — يحصي الخطوات دون نقطة البداية. / Counts steps without the starting point.
2. 3 — **صحيحة**
3. 5 — يفترض نقطة صحيحة لكل قيمة رأسية صحيحة. / Assumes every integer vertical coordinate yields a lattice point.
4. 7 — يفترض نقطة صحيحة لكل قيمة أفقية صحيحة. / Assumes every integer horizontal coordinate yields a lattice point.

**التلميحات:**
- اختزل نسبة التغير الرأسي إلى الأفقي. / Reduce the ratio of rise to run.
- حدّد أصغر خطوة صحيحة على المستقيم. / Find the smallest integer step along the line.

**فكرة الحل:** اختزل نسبة التغير الرأسي إلى الأفقي. / Reduce the ratio of rise to run.

**القانون:** `\Delta y/\Delta x=4/6=2/3`

**الخطوات:**
- كل انتقال بين نقطتين شبكيتين على المستقيم يحتاج إلى تغير أفقي من مضاعفات $3$. / Moving between lattice points on this line requires a horizontal change divisible by $3$.
- تتسع القطعة لخطوتين $(3,2)$، أي لثلاث نقاط مع نقطة البداية. / Two steps of $(3,2)$ fit on the segment, giving three points including the start.

**التعويض:** $(1,2),(4,4),(7,6)$ / $(1,2),(4,4),(7,6)$

**النتيجة والوحدة:** $3$ نقاط / $3$ points

**التحقق:** عند القيم الأفقية الأخرى بين الطرفين لا يكون $2+2(x-1)/3$ صحيحاً. / At the other integer horizontal coordinates, $2+2(x-1)/3$ is not an integer.

**الخطأ الشائع:** يفترض نقطة صحيحة لكل قيمة رأسية صحيحة. / Assumes every integer vertical coordinate yields a lattice point.

قرار المراجع المخول: PENDING — الاسم والتاريخ: غير مسجلين.

### الحضور من عدد المصافحات — Attendance from handshakes

`growth-v120-grade-11-reverse-handshakes` · grade-11 · `secondary-combinations`

صافح كل مشارك كل مشارك آخر مرة واحدة، فبلغت المصافحات $45$. كم شخصاً حضر؟

Every participant shook hands once with every other participant. There were $45$ handshakes. How many attended?

**الخيارات:**
1. 10 — **صحيحة**
2. 9 — يعطي شركاء الشخص الواحد. / Counts one person's partners.
3. 45 — يعطي عدد الأزواج. / Gives the pair count.
4. 90 — يعد طرفي كل مصافحة. / Counts both ends of each handshake.

**التلميحات:**
- كل مصافحة تقابل زوجاً غير مرتب. / Each handshake is an unordered pair.
- ابحث عن عددين متتاليين حاصل ضربهما ضعف عدد المصافحات. / Find consecutive positive factors of twice the handshake count.

**فكرة الحل:** كل مصافحة تقابل زوجاً غير مرتب. / Each handshake is an unordered pair.

**القانون:** `\binom n2=n(n-1)/2`

**الخطوات:**
- ابحث عن عددين متتاليين حاصل ضربهما ضعف عدد المصافحات. $n(n-1)=90=10\times9$ / Find consecutive positive factors of twice the handshake count. $n(n-1)=90=10\times9$
- بذلك تكون النتيجة $10$. / This gives $10$.

**التعويض:** $\binom{10}{2}=45$ / $\binom{10}{2}=45$

**النتيجة والوحدة:** $10$ مشاركين / $10$ participants

**التحقق:** $\binom{10}{2}=45$ / $\binom{10}{2}=45$

**الخطأ الشائع:** يعطي عدد الأزواج. / Gives the pair count.

قرار المراجع المخول: PENDING — الاسم والتاريخ: غير مسجلين.

### اختيار داخل اختيار — Choosing within a selection

`growth-v120-grade-11-nested-selection` · grade-11 · `secondary-combinations`

نختار ثلاث لوحات من خمس مختلفة للمعرض، ثم اثنتين من المعروضات لغلاف الدليل. نهمل الترتيب. كم نتيجة مختلفة للمعرض والغلاف معاً؟

Choose three of five distinct paintings to exhibit, then two of the exhibits for a cover. Ignore order. How many exhibition-and-cover outcomes are possible?

**الخيارات:**
1. 10 — يهمل الغلاف. / Omits the cover.
2. 30 — **صحيحة**
3. 13 — يجمع عددَي الاختيارين. / Adds the counts.
4. 100 — يسمح بلوحة غير معروضة على الغلاف. / Allows unexhibited paintings on the cover.

**التلميحات:**
- حدّد المعروضات أولاً. / Choose the exhibits first.
- اضرب عدد المعارض في عدد الأغلفة الممكنة لكل معرض. / Multiply the exhibit choices by the cover choices for each.

**فكرة الحل:** حدّد المعروضات أولاً. / Choose the exhibits first.

**القانون:** `N=\binom53\binom32`

**الخطوات:**
- اضرب عدد المعارض في عدد الأغلفة الممكنة لكل معرض. $N=10\times3=30$ / Multiply the exhibit choices by the cover choices for each. $N=10\times3=30$
- بذلك تكون النتيجة $30$. / This gives $30$.

**التعويض:** $\binom52\binom31=30$ / $\binom52\binom31=30$

**النتيجة والوحدة:** $30$ اختيارًا / $30$ outcomes

**التحقق:** $\binom52\binom31=30$ / $\binom52\binom31=30$

**الخطأ الشائع:** يسمح بلوحة غير معروضة على الغلاف. / Allows unexhibited paintings on the cover.

قرار المراجع المخول: PENDING — الاسم والتاريخ: غير مسجلين.

### فريقان بلا أسماء — Two unnamed teams

`growth-v120-grade-11-unnamed-teams` · grade-11 · `secondary-combinations`

بكم طريقة يُقسَّم ستة طلاب مختلفين إلى فريقين غير مسمّيين من ثلاثة؟

How many ways can six distinct students be split into two unnamed teams of three?

**الخيارات:**
1. 10 — **صحيحة**
2. 20 — يسمّي الفريقين. / Labels the teams.
3. 5 — يختار زميلاً واحداً فقط. / Chooses only one teammate.
4. 40 — يضاعف حتى عدد الفرق المسماة. / Doubles even the labelled count.

**التلميحات:**
- ثبّت طالباً في فريقه. / Fix one student on their team.
- اختر زميلي الطالب من الخمسة الباقين، فيتحدد الفريق الثاني. / Choose the fixed student's two teammates; the other team is then forced.

**فكرة الحل:** ثبّت طالباً في فريقه. / Fix one student on their team.

**القانون:** `N=\binom52`

**الخطوات:**
- اختر زميلي الطالب من الخمسة الباقين، فيتحدد الفريق الثاني. $5\times4/2=10$ / Choose the fixed student's two teammates; the other team is then forced. $5\times4/2=10$
- بذلك تكون النتيجة $10$. / This gives $10$.

**التعويض:** $\binom63/2=10$ / $\binom63/2=10$

**النتيجة والوحدة:** $10$ طرق / $10$ ways

**التحقق:** $\binom63/2=10$ / $\binom63/2=10$

**الخطأ الشائع:** يضاعف حتى عدد الفرق المسماة. / Doubles even the labelled count.

قرار المراجع المخول: PENDING — الاسم والتاريخ: غير مسجلين.

### شرط التوأمين — Both twins or neither

`growth-v120-grade-11-both-or-neither` · grade-11 · `secondary-combinations`

نختار أربعة من ثمانية طلاب. يجب أن يشارك توأمان محددان معاً أو يغيبا معاً. كم مجموعة ممكنة؟

Choose four of eight students. A specified pair of twins must both be included or both excluded. How many groups qualify?

**الخيارات:**
1. 15 — يعد حالة واحدة. / Counts one case.
2. 40 — يعد وجود توأم واحد فقط. / Counts exactly one twin.
3. 30 — **صحيحة**
4. 70 — يهمل الشرط. / Ignores the condition.

**التلميحات:**
- افصل حالتي المشاركة والغياب. / Split into the cases of inclusion and exclusion.
- عند مشاركتهما نختار اثنين آخرين وعند غيابهما نختار أربعة. / With the twins choose two more, and without them choose four.

**فكرة الحل:** افصل حالتي المشاركة والغياب. / Split into the cases of inclusion and exclusion.

**القانون:** `N=\binom62+\binom64`

**الخطوات:**
- عند مشاركتهما نختار اثنين آخرين وعند غيابهما نختار أربعة. $15+15=30$ / With the twins choose two more, and without them choose four. $15+15=30$
- بذلك تكون النتيجة $30$. / This gives $30$.

**التعويض:** $\binom84-2\binom63=30$ / $\binom84-2\binom63=30$

**النتيجة والوحدة:** $30$ مجموعات / $30$ groups

**التحقق:** $\binom84-2\binom63=30$ / $\binom84-2\binom63=30$

**الخطأ الشائع:** يعد وجود توأم واحد فقط. / Counts exactly one twin.

قرار المراجع المخول: PENDING — الاسم والتاريخ: غير مسجلين.

### نكهتان بالضبط — Exactly two flavours

`growth-v120-grade-11-two-flavours` · grade-11 · `secondary-combinations`

نختار ثلاث كرات مثلجات من أربع نكهات متاحة دون حد، مع إهمال الترتيب. كم اختياراً يستخدم نكهتين بالضبط؟

Choose three scoops from four unlimited flavours, ignoring order. How many selections use exactly two flavours?

**الخيارات:**
1. 6 — لا يحدد النكهة المتكررة. / Leaves the repeated flavour unspecified.
2. 12 — **صحيحة**
3. 24 — يضاعف العد بعد تحديد النكهة المتكررة. / Doubles the count after identifying the repeated flavour.
4. 4 — يختار نكهة واحدة فقط. / Chooses just one flavour.

**التلميحات:**
- إحدى النكهتين ستظهر مرتين. / One flavour must appear twice.
- اختر زوج النكهات ثم حدّد النكهة التي تتكرر. / Choose the flavour pair and designate the repeated flavour.

**فكرة الحل:** إحدى النكهتين ستظهر مرتين. / One flavour must appear twice.

**القانون:** `N=\binom42\times2`

**الخطوات:**
- اختر زوج النكهات ثم حدّد النكهة التي تتكرر. $6\times2=12$ / Choose the flavour pair and designate the repeated flavour. $6\times2=12$
- بذلك تكون النتيجة $12$. / This gives $12$.

**التعويض:** $4\times3=12$ / $4\times3=12$

**النتيجة والوحدة:** $12$ اختيارًا / $12$ selections

**التحقق:** $4\times3=12$ / $4\times3=12$

**الخطأ الشائع:** يضاعف العد بعد تحديد النكهة المتكررة. / Doubles the count after identifying the repeated flavour.

قرار المراجع المخول: PENDING — الاسم والتاريخ: غير مسجلين.

### مجموعة كتب زوجية الحجم — An even-sized book set

`growth-v120-grade-11-positive-even-subsets` · grade-11 · `secondary-combinations`

من ستة كتب مختلفة نختار عدداً زوجياً موجباً منها دون ترتيب. كم مجموعة ممكنة؟

From six different books choose a positive even number, ignoring order. How many sets are possible?

**الخيارات:**
1. 32 — يشمل المجموعة الفارغة. / Includes the empty set.
2. 31 — **صحيحة**
3. 30 — يسقط اختيار الكتب كلها. / Excludes all six books together.
4. 63 — يشمل الأحجام الفردية. / Includes odd sizes.

**التلميحات:**
- حدّد الأحجام المسموحة. / List the allowed sizes.
- اجمع أعداد المجموعات ذات الحجم اثنين وأربعة وستة. / Add the counts for sizes two, four and six.

**فكرة الحل:** حدّد الأحجام المسموحة. / List the allowed sizes.

**القانون:** `N=\binom62+\binom64+\binom66`

**الخطوات:**
- اجمع أعداد المجموعات ذات الحجم اثنين وأربعة وستة. $15+15+1=31$ / Add the counts for sizes two, four and six. $15+15+1=31$
- بذلك تكون النتيجة $31$. / This gives $31$.

**التعويض:** $2^5-1=31$ / $2^5-1=31$

**النتيجة والوحدة:** $31$ مجموعات / $31$ sets

**التحقق:** $2^5-1=31$ / $2^5-1=31$

**الخطأ الشائع:** يشمل المجموعة الفارغة. / Includes the empty set.

قرار المراجع المخول: PENDING — الاسم والتاريخ: غير مسجلين.

### تقسيم إلى أزواج — Partition into pairs

`growth-v120-grade-11-pair-partition` · grade-11 · `secondary-combinations`

يُقسَّم ستة مشاركين مختلفين إلى ثلاثة أزواج غير مسمّاة. كم تقسيماً يوجد؟

Six distinct participants are split into three unnamed pairs. How many pairings exist?

**الخيارات:**
1. 90 — يميّز ترتيب الأزواج الثلاثة. / Orders the three pairs.
2. 30 — يميّز اتجاه زوج واحد. / Orders one pair unnecessarily.
3. 45 — يتيح ثلاث إمكانات للزوج الأخير. / Allows three possibilities for the forced last pair.
4. 15 — **صحيحة**

**التلميحات:**
- اختر شريكاً لشخص محدد. / Choose the partner of one fixed person.
- للشخص الأول خمسة شركاء، ولشخص محدد من الأربعة الباقين ثلاثة، ويتحدد الزوج الأخير. / There are five partners for the first person, then three for a fixed remaining person, and the last pair is forced.

**فكرة الحل:** اختر شريكاً لشخص محدد. / Choose the partner of one fixed person.

**القانون:** `N=5\times3\times1`

**الخطوات:**
- للشخص الأول خمسة شركاء، ولشخص محدد من الأربعة الباقين ثلاثة، ويتحدد الزوج الأخير. $5\times3\times1=15$ / There are five partners for the first person, then three for a fixed remaining person, and the last pair is forced. $5\times3\times1=15$
- بذلك تكون النتيجة $15$. / This gives $15$.

**التعويض:** $6!/(2^3\,3!)=15$ / $6!/(2^3\,3!)=15$

**النتيجة والوحدة:** $15$ تقسيمًا إلى أزواج / $15$ pairings

**التحقق:** $6!/(2^3\,3!)=15$ / $6!/(2^3\,3!)=15$

**الخطأ الشائع:** يميّز ترتيب الأزواج الثلاثة. / Orders the three pairs.

قرار المراجع المخول: PENDING — الاسم والتاريخ: غير مسجلين.

## P1-06 (5)

[المصدر](BANK_GOAL1_CLOSEOUT_P1_06_CHECKPOINT_20261201.json) · Git blob `288dc783860f6abde531058bc2169a5ca9c99556`

### متجهات ذات مركبات صحيحة — Vectors with integer components

`growth-v121-grade-11-integer-circle` · grade-11 · `magnitude`

كم متجهاً مستوياً $(a,b)$ له مركبتان صحيحتان ومقدار إقليدي $5$، بما فيها المتجهات الواقعة على المحورين؟

How many plane vectors $(a,b)$ have integer components and Euclidean magnitude $5$, including vectors on the axes?

**الخيارات:**
1. 8 — يغفل المحورين. / Omits axis vectors.
2. 10 — يعد متجهين فقط على المحورين. / Counts only two axis vectors.
3. 12 — **صحيحة**
4. 16 — يعد للصفر إشارتين. / Assigns two signs to zero.

**التلميحات:**
- ابحث عن أزواج مربعات مجموعها خمسة وعشرون. / Find pairs of squares summing to twenty-five.
- الأزواج المطلقة غير المرتبة هي $(0,5)$ و$(3,4)$؛ احسب الترتيب والإشارات لكل حالة. / The unordered absolute pairs are $(0,5)$ and $(3,4)$; count orders and signs separately.

**فكرة الحل:** ابحث عن أزواج مربعات مجموعها خمسة وعشرون. / Find pairs of squares summing to twenty-five.

**القانون:** `a^2+b^2=25`

**الخطوات:**
- الأزواج المطلقة غير المرتبة هي $(0,5)$ و$(3,4)$؛ احسب الترتيب والإشارات لكل حالة. $4+2\times4=12$ / The unordered absolute pairs are $(0,5)$ and $(3,4)$; count orders and signs separately. $4+2\times4=12$
- بذلك تكون النتيجة $12$. / This gives $12$.

**التعويض:** $25=0^2+5^2=3^2+4^2$ / $25=0^2+5^2=3^2+4^2$

**النتيجة والوحدة:** $12$ متجهًا / $12$ vectors

**التحقق:** $25=0^2+5^2=3^2+4^2$ / $25=0^2+5^2=3^2+4^2$

**الخطأ الشائع:** يعد للصفر إشارتين. / Assigns two signs to zero.

قرار المراجع المخول: PENDING — الاسم والتاريخ: غير مسجلين.

### درجات حرية اختبار مزدوج — Degrees of freedom for paired data

`growth-v123-university-level-2-paired-df` · university-level-2 · `hypothesis-testing`

قيس كل من $18$ شخصاً قبل تدريب وبعده. غابت القراءة البعدية لشخصين. إذا استُخدمت الأزواج المكتملة فقط في اختبار $t$ المزدوج، فما درجات الحرية؟

Eighteen people were measured before and after training; two lack an after measurement. What are the degrees of freedom for a paired $t$ test using complete pairs only?

**الخيارات:**
1. 17 — يعد الأزواج الناقصة. / Includes incomplete pairs.
2. 16 — يعطي عدد الفروق. / Gives the number of differences.
3. 30 — يعامل القياسات كعينتين مستقلتين. / Treats measurements as two independent samples.
4. 15 — **صحيحة**

**التلميحات:**
- وحدة التحليل فرق واحد لكل زوج مكتمل. / The analysis uses one difference per complete pair.
- احسب عدد الفروق المتاحة ثم اطرح واحداً. / Count available differences and subtract one.

**فكرة الحل:** وحدة التحليل فرق واحد لكل زوج مكتمل. / The analysis uses one difference per complete pair.

**القانون:** `df=n_{pairs}-1`

**الخطوات:**
- احسب عدد الفروق المتاحة ثم اطرح واحداً. / Count available differences and subtract one.
- $18-2-1=15$ / $18-2-1=15$

**التعويض:** $18-2-1=15$ / $18-2-1=15$

**النتيجة والوحدة:** $15$ درجات حرية / $15$ degrees of freedom

**التحقق:** $15+1=16$ / $15+1=16$

**الخطأ الشائع:** يعد الأزواج الناقصة. / Includes incomplete pairs.

قرار المراجع المخول: PENDING — الاسم والتاريخ: غير مسجلين.

### أول قراءة تحت العتبة — First reading below threshold

`growth-v124-grade-12-crossing` · grade-12 · `decay-half-life`

يسجل عدّاد القيمة $96\cdot2^{-t/2}$ عند نهاية كل ساعة صحيحة. ما أول ساعة تكون فيها القراءة أقل من $12$ تماماً؟

A counter records $96\cdot2^{-t/2}$ at each whole hour. What is the first whole hour with a reading strictly below $12$?

**الخيارات:**
1. 3 — يعطي عدد الفترات النصفية. / Gives the number of half-lives.
2. 6 — يقبل المساواة. / Includes equality.
3. 7 — **صحيحة**
4. 8 — يتجاوز أول ساعة صالحة. / Skips the first valid hour.

**التلميحات:**
- حدّد زمن المساواة أولاً. / Find the equality time first.
- عند ست ساعات يتحقق الحد؛ الدالة متناقصة والشرط صارم. / Equality occurs at six hours; the function decreases and the threshold is strict.

**فكرة الحل:** حدّد زمن المساواة أولاً. / Find the equality time first.

**القانون:** `96\cdot2^{-t/2}=12`

**الخطوات:**
- عند ست ساعات يتحقق الحد؛ الدالة متناقصة والشرط صارم. / Equality occurs at six hours; the function decreases and the threshold is strict.
- $2^{-t/2}<1/8\Rightarrow t>6$ / $2^{-t/2}<1/8\Rightarrow t>6$

**التعويض:** $2^{-t/2}<1/8\Rightarrow t>6$ / $2^{-t/2}<1/8\Rightarrow t>6$

**النتيجة والوحدة:** $7$ ساعة من بدء التوقيت / $7$ hours from time zero

**التحقق:** $96\cdot2^{-7/2}<12$ / $96\cdot2^{-7/2}<12$

**الخطأ الشائع:** يعطي عدد الفترات النصفية. / Gives the number of half-lives.

قرار المراجع المخول: PENDING — الاسم والتاريخ: غير مسجلين.

### قيمة مستبعدة من اختزال — An excluded angle after cancellation

`growth-v126-grade-12-forbidden-cancellation` · grade-12 · `secondary-pythagorean-trig-identity`

نريد كتابة $\sin^2t/(1-\cos t)=1+\cos t$ لكل زاوية يُعرّف عندها الطرف الأول. أي زاوية من الآتية يجب استبعادها؟

In simplifying $\sin^2t/(1-\cos t)=1+\cos t$, which listed angle must be excluded from the original domain?

**الخيارات:**
1. \pi/2 — مقامه واحد. / Its denominator is one.
2. 2\pi — **صحيحة**
3. \pi — مقامه اثنان. / Its denominator is two.
4. 3\pi/2 — جيب تمامها صفر. / Its cosine is zero.

**التلميحات:**
- افحص مقام التعبير الأصلي. / Inspect the original denominator.
- الاختزال مشروط بألا يساوي العامل المحذوف صفراً. / Cancellation requires a nonzero cancelled factor.

**فكرة الحل:** افحص مقام التعبير الأصلي. / Inspect the original denominator.

**القانون:** `\sin^2t=(1-\cos t)(1+\cos t)`

**الخطوات:**
- الاختزال مشروط بألا يساوي العامل المحذوف صفراً. / Cancellation requires a nonzero cancelled factor.
- $1-\cos t=0\iff\cos t=1$ / $1-\cos t=0\iff\cos t=1$

**التعويض:** $1-\cos t=0\iff\cos t=1$ / $1-\cos t=0\iff\cos t=1$

**النتيجة والوحدة:** $2\pi$ راديان / $2\pi$ radians

**التحقق:** $1-\cos(2\pi)=0$ / $1-\cos(2\pi)=0$

**الخطأ الشائع:** مقامه واحد. / Its denominator is one.

قرار المراجع المخول: PENDING — الاسم والتاريخ: غير مسجلين.

### شرط الزاوية الحادة — Acute-angle condition

`growth-v127-grade-12-angle-threshold` · grade-12 · `dot-product`

كم عدداً صحيحاً $k$ من $-3$ إلى $3$ يجعل الزاوية بين $(k,1)$ و$(2,-1)$ حادة؟

How many integers $k$ from $-3$ through $3$ make the angle between $(k,1)$ and $(2,-1)$ acute?

**الخيارات:**
1. 4 — يشمل الصفر. / Includes zero.
2. 2 — يسقط أحد الطرفين المقبولين. / Drops an allowed endpoint.
3. 3 — **صحيحة**
4. 7 — يهمل شرط الزاوية. / Ignores the angle condition.

**التلميحات:**
- الزاوية الحادة لها جداء سلمي موجب. / An acute angle has a positive dot product.
- حل الشرط ثم عدّ القيم في المجال المحدد. / Solve the sign condition and count allowed integers.

**فكرة الحل:** الزاوية الحادة لها جداء سلمي موجب. / An acute angle has a positive dot product.

**القانون:** `(k,1)\cdot(2,-1)=2k-1`

**الخطوات:**
- حل الشرط ثم عدّ القيم في المجال المحدد. / Solve the sign condition and count allowed integers.
- $k>1/2\Rightarrow k\in\{1,2,3\}$ / $k>1/2\Rightarrow k\in\{1,2,3\}$

**التعويض:** $k>1/2\Rightarrow k\in\{1,2,3\}$ / $k>1/2\Rightarrow k\in\{1,2,3\}$

**النتيجة والوحدة:** $3$ أعداد صحيحة / $3$ integers

**التحقق:** $2(0)-1<0<2(1)-1$ / $2(0)-1<0<2(1)-1$

**الخطأ الشائع:** يشمل الصفر. / Includes zero.

قرار المراجع المخول: PENDING — الاسم والتاريخ: غير مسجلين.

