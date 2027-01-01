using System.Globalization;
using System.Threading;
using MathWorldAPI.Controllers;
using QuestPDF.Drawing;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using SkiaSharp;

namespace MathWorldAPI.Services;

/// <summary>
/// Creates a real, directly downloadable, searchable PDF in the requested
/// language. Data is exclusively from the authorized student report.
/// </summary>
public static class PremiumAnalyticsPdfExporter
{
    // A restrained professional reporting palette. The official MathSuper
    // logo above remains unchanged and embedded in both localized PDFs.
    private const string Navy = "#223047";
    private const string Teal = "#0F766E";
    private const string Green = "#15803D";
    private const string Red = "#B91C1C";
    private const string Amber = "#A16207";
    private const string Blue = "#1D4ED8";
    private const string Ink = "#273345";
    private const string Light = "#F8FAFC";
    private const string Border = "#DDE5EE";

    private static readonly Lazy<bool> Initialized = new(() =>
    {
        // Community eligibility must be re-evaluated if the project's license
        // or organization circumstances change.
        QuestPDF.Settings.License = LicenseType.Community;
        FontManager.RegisterFontFromEmbeddedResource("MathWorld.Brand.PdfArabicRegular.ttf");
        FontManager.RegisterFontFromEmbeddedResource("MathWorld.Brand.PdfArabicSemiBold.ttf");
        return true;
    }, LazyThreadSafetyMode.ExecutionAndPublication);

    internal static void EnsureFontsInitialized() => _ = Initialized.Value;

    public static byte[] Create(
        StudentPremiumAnalyticsController.StudentAnalyticsReport report, bool ar)
        => Create(report, ar ? "ar" : "en");

    public static byte[] Create(
        StudentPremiumAnalyticsController.StudentAnalyticsReport report, string locale)
    {
        ArgumentNullException.ThrowIfNull(report);
        _ = Initialized.Value;
        var norm = DutchSystemCopy.NormalizeLocale(locale);
        var ar = norm == "ar";
        var nl = norm == "nl";
        string T(string a, string e, string n) => ar ? a : nl ? n : e;
        using var imageStream = typeof(PremiumAnalyticsPdfExporter).Assembly
            .GetManifestResourceStream("MathWorld.Brand.Logo.png")
            ?? throw new InvalidOperationException("MathSuper approved report logo missing");
        using var imageBuffer = new MemoryStream();
        imageStream.CopyTo(imageBuffer);
        var logo = imageBuffer.ToArray();
        var accuracy = report.Attempts == 0 ? 0 :
            (int)Math.Round(100.0 * report.CorrectAttempts / report.Attempts);
        var review = report.Categories.Sum(x => x.ErrorNotebookProblems);
        var top = report.Categories.OrderByDescending(x => x.SolvedProblems)
            .ThenBy(x => x.CategoryId).Take(9).ToArray();
        var maxSolved = Math.Max(1, top.Select(x => x.SolvedProblems).DefaultIfEmpty(0).Max());
        var maxAttempts = Math.Max(1, top.Select(x => x.Attempts).DefaultIfEmpty(0).Max());

        var document = Document.Create(document =>
        {
            document.Page(page =>
            {
                page.Size(PageSizes.A4.Landscape());
                page.Margin(28);
                page.PageColor(Colors.White);
                page.DefaultTextStyle(text => text.FontFamily("IBM Plex Sans Arabic")
                    .FontSize(9).FontColor(Ink));

                page.Header().BorderBottom(1).BorderColor(Border).PaddingBottom(13).Row(row =>
                {
                    row.ConstantItem(56).Height(56).Image(logo);
                    row.RelativeItem().PaddingLeft(14).Column(column =>
                    {
                        column.Item().Text("MathSuper").FontSize(20).Bold().FontColor(Navy);
                        column.Item().Text(T("منصة الرياضيات التفاعلية",
                            "Interactive mathematics learning",
                            "Interactief wiskundeplatform")).FontSize(9).FontColor(Teal);
                        column.Item().Text(T("تقرير التقدم في الرياضيات",
                            "Mathematics progress report",
                            "Voortgangsrapport wiskunde")).FontSize(14).SemiBold().FontColor(Navy);
                    });
                    row.ConstantItem(138).AlignRight().Column(column =>
                    {
                        column.Item().Text(T("تاريخ التقرير", "Report date", "Rapportdatum"))
                            .FontColor("#6B6078");
                        column.Item().Text(report.GeneratedAtUtc.ToString(
                            "yyyy-MM-dd", CultureInfo.InvariantCulture)).SemiBold();
                    });
                });

                var root = page.Content();
                if (ar) root = root.ContentFromRightToLeft();
                else root = root.ContentFromLeftToRight();
                root.Column(column =>
                {
                    column.Spacing(13);
                    column.Item().Border(1).BorderColor(Border).Padding(9).Column(context=>{
                        context.Spacing(2);
                        foreach(var line in PremiumAnalyticsReportContext.Lines(report,norm))
                            context.Item().Text(line).FontSize(9);
                    });
                    column.Item().Background(Light).Border(1).BorderColor(Border)
                        .Padding(10).Row(row =>
                        {
                            row.Spacing(8);
                            row.RelativeItem().Element(c => Metric(c,
                                T("المحلولة / الإجمالي", "Solved / total", DutchSystemCopy.ExportLabel("solved_of_total", "Solved / total")), $"{report.SolvedProblems}/{report.TotalProblems}", Green));
                            row.RelativeItem().Element(c => Metric(c,
                                T("المحاولات", "Attempts", DutchSystemCopy.ExportLabel("attempts", "Attempts")), report.Attempts, Blue));
                            row.RelativeItem().Element(c => Metric(c,
                                T("الصحيحة", "Correct", DutchSystemCopy.ExportLabel("correct_count", "Correct")), report.CorrectAttempts, Green));
                            row.RelativeItem().Element(c => Metric(c,
                                T("النقاط", "Points", DutchSystemCopy.ExportLabel("points", "Points")), report.AwardedPoints, Amber));
                            row.RelativeItem().Element(c => Metric(c,
                                T("الدقة", "Accuracy", DutchSystemCopy.ExportLabel("accuracy", "Accuracy")), accuracy.ToString() + "%", Teal));
                            row.RelativeItem().Element(c => Metric(c,
                                T("دفتر الأخطاء", "Review errors", "Foutenschrift"), review, Red));
                        });

                    column.Item().Text(T("ملخص إحصائي حسب الفئة",
                        "Category performance charts",
                        "Prestatie-overzicht per categorie")).Bold().FontSize(14).FontColor(Navy);

                    if (top.Length == 0)
                        column.Item().Text(T("لا توجد محاولات حتى الآن.",
                            "No attempts have been recorded yet.",
                            "Er zijn nog geen pogingen geregistreerd."));
                    else
                    {
                        column.Item().Border(1).BorderColor(Border).Padding(12).Column(chart =>
                        {
                            chart.Spacing(7);
                            chart.Item().Text(T("المسائل المحلولة", "Solved problems", "Opgeloste opgaven"))
                                .SemiBold().FontColor(Green);
                            foreach (var item in top)
                                chart.Item().Element(c => MetricBar(c,
                                    ar ? item.CategoryNameAr : item.CategoryNameEn,
                                    item.SolvedProblems, maxSolved, Green));
                        });

                        column.Item().Border(1).BorderColor(Border).Padding(12).Column(chart =>
                        {
                            chart.Spacing(7);
                            chart.Item().Text(T("إجمالي المحاولات", "Total attempts", "Totaal aantal pogingen"))
                                .SemiBold().FontColor(Teal);
                            foreach (var item in top)
                                chart.Item().Element(c => MetricBar(c,
                                    ar ? item.CategoryNameAr : item.CategoryNameEn,
                                    item.Attempts, maxAttempts, Teal));
                        });
                    }

                    column.Item().PaddingTop(6).Text(T("التفاصيل حسب المرحلة والفئة",
                        "Detailed results by stage and category",
                        "Gedetailleerde resultaten per niveau en categorie")).Bold().FontSize(14).FontColor(Navy);
                    column.Item().Table(table =>
                    {
                        table.ColumnsDefinition(cols =>
                        {
                            cols.RelativeColumn(1.6f);
                            cols.RelativeColumn(2.6f);
                            for (var i = 0; i < 5; i++) cols.RelativeColumn(0.9f);
                        });

                        var titles = ar
                            ? new[] { "المرحلة", "الفئة", "محلولة / الإجمالي", "محاولات", "صحيحة", "أخطاء للمراجعة", "النقاط" }
                            : nl
                                ? new[] { "Onderwijsniveau", DutchSystemCopy.ExportLabel("category", "Category"), DutchSystemCopy.ExportLabel("solved_of_total", "Solved / total"), DutchSystemCopy.ExportLabel("attempts", "Attempts"), DutchSystemCopy.ExportLabel("correct_count", "Correct"), "Herhalen", DutchSystemCopy.ExportLabel("points", "Points") }
                                : new[] { "Stage", "Category", "Solved / total", "Attempts", "Correct", "Review", "Points" };
                        table.Header(header =>
                        {
                            foreach (var title in titles)
                                header.Cell().Background(Navy).PaddingVertical(8)
                                    .PaddingHorizontal(5).Text(title).FontColor(Colors.White)
                                    .SemiBold().FontSize(8);
                        });
                        foreach (var item in report.Categories)
                        {
                            AddCell(table, ar ? item.StageNameAr : item.StageNameEn);
                            AddCell(table, ar ? item.CategoryNameAr : item.CategoryNameEn);
                            AddCell(table, $"{item.SolvedProblems}/{item.TotalProblems}");
                            AddCell(table, item.Attempts.ToString(CultureInfo.InvariantCulture));
                            AddCell(table, item.CorrectAttempts.ToString(CultureInfo.InvariantCulture));
                            AddCell(table, item.ErrorNotebookProblems.ToString(CultureInfo.InvariantCulture));
                            AddCell(table, item.AwardedPoints.ToString(CultureInfo.InvariantCulture));
                        }
                    });
                    column.Item().Text(T("آخر المحاولات", "Recent attempts", DutchSystemCopy.ExportLabel("recent_attempts", "Recent attempts"))).Bold().FontSize(14).FontColor(Navy);
                    if(report.RecentAttempts.Count==0)
                        column.Item().Text(T("لا توجد محاولات","No attempts",DutchSystemCopy.ExportLabel("no_attempts", "No attempts")));
                    else column.Item().Table(table=>{
                        table.ColumnsDefinition(cols=>{cols.RelativeColumn(3);cols.RelativeColumn();cols.RelativeColumn(1.4f);});
                        table.Header(header=>{
                            var attemptHeaders = ar
                                ? new[]{"المسألة","النتيجة","التاريخ (UTC)"}
                                : nl
                                    ? new[]{DutchSystemCopy.ExportLabel("problem", "Problem"),DutchSystemCopy.ExportLabel("result", "Result"),DutchSystemCopy.ExportLabel("date_utc", "Date (UTC)")}
                                    : new[]{"Problem","Result","Date (UTC)"};
                            foreach(var title in attemptHeaders)
                                header.Cell().Background(Navy).Padding(6).Text(title).FontColor(Colors.White);
                        });
                        foreach(var attempt in report.RecentAttempts)
                        {
                            AddCell(table,ar?attempt.TitleAr:attempt.TitleEn);
                            AddCell(table,attempt.IsCorrect?T("صحيحة","Correct",DutchSystemCopy.ExportLabel("correct","Correct")):T("خاطئة","Incorrect",DutchSystemCopy.ExportLabel("incorrect","Incorrect")));
                            AddCell(table,attempt.SubmittedAtUtc.ToString("yyyy-MM-dd HH:mm",CultureInfo.InvariantCulture));
                        }
                    });
                    column.Item().Text(T(
                        "جميع الأرقام مأخوذة من تقدّم الطالب الفعلي. ولا تُعرض معرّفات داخلية.",
                        "All figures come from your actual recorded progress. Internal IDs are omitted.",
                        "Alle cijfers zijn afkomstig van je werkelijke voortgang. Interne ID's worden niet weergegeven."))
                        .FontSize(8).FontColor("#746783");
                });

                page.Footer().PaddingTop(8).BorderTop(1).BorderColor(Border).Row(row =>
                {
                    row.RelativeItem().Text("MathSuper").FontColor(Navy).SemiBold();
                    row.RelativeItem().AlignRight().ContentFromLeftToRight().Row(footer =>
                    {
                        footer.Spacing(3);
                        if (!ar) footer.AutoItem().Text(nl ? "Pagina" : "Page");
                        footer.AutoItem().ContentFromLeftToRight().Text(text =>
                        {
                            text.CurrentPageNumber();
                            text.Span(" / ");
                            text.TotalPages();
                        });
                        if (ar) footer.AutoItem().ContentFromRightToLeft().Text("الصفحة");
                    });
                });
            });
        });
        return document.GeneratePdf();
    }


    // The current-grade screen and both downloads consume exactly the same DTO.
    // Retain the report palette, logo and Arabic typography without inventing
    // lifetime metrics that are not present in the grade report.
    public static byte[] CreateGrade(CurrentGradeReportsController.GradeReport report,bool ar)
        => CreateGrade(report, ar ? "ar" : "en");

    public static byte[] CreateGrade(CurrentGradeReportsController.GradeReport report,string locale)
    {
        _ = Initialized.Value;
        var norm=DutchSystemCopy.NormalizeLocale(locale);
        var ar=norm=="ar";
        var nl=norm=="nl";
        using var resource=typeof(PremiumAnalyticsPdfExporter).Assembly.GetManifestResourceStream("MathWorld.Brand.Logo.png")
            ?? throw new InvalidOperationException("MathSuper approved report logo missing");
        using var buffer=new MemoryStream();
        resource.CopyTo(buffer);
        var logo=buffer.ToArray();
        string T(string a,string e,string n)=>ar?a:nl?n:e;
        string B(string a,string e)=>ar?a:e;
        string N(long n)=>n.ToString(CultureInfo.InvariantCulture);
        string P(double? n)=>n.HasValue?n.Value.ToString("0.0",CultureInfo.InvariantCulture)+"%":"—";
        var document=Document.Create(doc=>doc.Page(page=>{
            page.Size(PageSizes.A4.Landscape());
            const string journeyPurple="#5C24FF", journeyInk="#251747", journeyTint="#F5F0FF";
            page.Margin(28);
            page.PageColor(Colors.White);
            page.DefaultTextStyle(s=>s.FontFamily("IBM Plex Sans Arabic").FontSize(9).FontColor(Ink));
            page.Header().BorderBottom(1).BorderColor(Border).PaddingBottom(13).Row(row=>{
                row.ConstantItem(56).Height(56).Image(logo);
                row.RelativeItem().PaddingLeft(14).Column(c=>{
                    c.Item().Text("MathSuper").FontSize(20).Bold().FontColor(journeyPurple);
                    c.Item().Text(T("تقدم رحلتك الرياضية","Your math journey progress","Voortgang van je wiskundeleertraject")).FontSize(14).SemiBold().FontColor(journeyInk);
                    c.Item().Text(B(report.Track.NameAr,report.Track.NameEn)).FontColor(journeyInk);
                });
                row.ConstantItem(138).AlignRight().Text(DateTime.UtcNow.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture));
            });
            var root=page.Content();
            root=ar?root.ContentFromRightToLeft():root.ContentFromLeftToRight();
            root.Column(col=>{
                col.Spacing(13);
                col.Item().Border(1).BorderColor(Border).Padding(9).Text(report.TrackPracticeIsolationEnabled
                    ?T("التقدم الحالي للصف، والمحاولات المسجلة فيه.","Current grade progress and recorded attempts.","Huidige leerjaarvoortgang en geregistreerde pogingen.")
                    :T("التقدم من التدريب المشترك للمرحلة ضمن مسائل الصف؛ المحاولات من التدريب المشترك والجلسات المسجلة للصف.","Shared-stage practice for grade problems; attempts include shared practice and recorded grade sessions.","Gedeelde niveau-oefening voor leerjaaropgaven; pogingen omvatten gedeelde oefening en geregistreerde leerjaarsessies."));
                col.Item().Background(journeyTint).Border(1).BorderColor("#E2D9FF").Padding(10).Row(row=>{
                    row.Spacing(8);
                    row.RelativeItem().Element(c=>Metric(c,T("المحلولة / الإجمالي","Solved / total",DutchSystemCopy.ExportLabel("solved_of_total","Solved / total")),$"{report.Solved}/{report.ProblemsCount}",Green));
                    row.RelativeItem().Element(c=>Metric(c,T("الإنجاز","Completion","Voltooiing"),P(report.CompletionPercent),journeyPurple));
                    row.RelativeItem().Element(c=>Metric(c,T("المحاولات","Attempts",DutchSystemCopy.ExportLabel("attempts","Attempts")),report.Attempts,Blue));
                    row.RelativeItem().Element(c=>Metric(c,T("الدقة","Accuracy",DutchSystemCopy.ExportLabel("accuracy","Accuracy")),P(report.AccuracyPercent),journeyPurple));
                    row.RelativeItem().Element(c=>Metric(c,T("النقاط","Points",DutchSystemCopy.ExportLabel("points","Points")),report.Points,Amber));
                });
                if(report.Categories.Count>0)
                {
                    var top=report.Categories.OrderByDescending(c=>c.Solved).ThenBy(c=>c.CategoryId).Take(9).ToArray();
                    col.Item().Border(1).BorderColor(Border).Padding(12).Column(chart=>{
                        chart.Spacing(7);
                        chart.Item().Text(T("محطات رحلتك — نسبة إنجاز الفئات","Your journey stations — topic completion","Je leerstations — voltooiing per onderwerp")).SemiBold().FontColor(journeyPurple);
                        if(report.Categories.Count>top.Length)
                            chart.Item().Text(T("عرض أبرز تسع فئات؛ جميع الفئات في الجدول أدناه.","Top nine topics shown; all topics are listed below.","Top negen onderwerpen getoond; alle onderwerpen staan hieronder.")).FontSize(8).FontColor(Ink);
                        foreach(var c in top)chart.Item().Element(b=>JourneyCompletionBar(b,B(c.NameAr,c.NameEn),c.Solved,c.ProblemsCount,journeyPurple));
                    });
                }
                col.Item().Text(T("تفاصيل الفئات","Topic details","Details per onderwerp")).Bold().FontSize(14).FontColor(journeyInk);
                col.Item().Table(table=>{
                    table.ColumnsDefinition(c=>{c.RelativeColumn(2.5f);for(var i=0;i<7;i++)c.RelativeColumn();});
                    var headers=ar
                        ?new[]{"الفئة","المحلولة / الإجمالي","الإتقان","الإتقان %","المحاولات","الصحيحة","الدقة","النقاط"}
                        :nl
                            ?new[]{"Onderwerp",DutchSystemCopy.ExportLabel("solved_of_total","Solved / total"),DutchSystemCopy.ExportLabel("mastered","Mastered"),DutchSystemCopy.ExportLabel("mastery_percent","Mastery %"),DutchSystemCopy.ExportLabel("attempts","Attempts"),DutchSystemCopy.ExportLabel("correct_count","Correct"),DutchSystemCopy.ExportLabel("accuracy","Accuracy"),DutchSystemCopy.ExportLabel("points","Points")}
                            :new[]{"Topic","Solved / total","Mastered","Mastery %","Attempts","Correct","Accuracy","Points"};
                    table.Header(h=>{foreach(var label in headers)
                        h.Cell().Background(journeyInk).Padding(6).Text(label).FontColor(Colors.White).SemiBold().FontSize(8);});
                    foreach(var c in report.Categories){
                        AddCell(table,B(c.NameAr,c.NameEn));AddCell(table,$"{c.Solved}/{c.ProblemsCount}");AddCell(table,N(c.Mastered));
                        AddCell(table,P(c.MasteryPercent));AddCell(table,N(c.Attempts));AddCell(table,N(c.Correct));AddCell(table,P(c.AccuracyPercent));AddCell(table,N(c.Points));
                    }
                });
                col.Item().Text(T("آخر المحاولات","Recent attempts",DutchSystemCopy.ExportLabel("recent_attempts","Recent attempts"))).Bold().FontSize(14).FontColor(journeyInk);
                if(report.RecentAttempts.Count==0)col.Item().Text(T("لا توجد محاولات مسجلة","No recorded attempts","Geen geregistreerde pogingen"));
                else col.Item().Table(table=>{
                    table.ColumnsDefinition(c=>{c.RelativeColumn(3);c.RelativeColumn();c.RelativeColumn();c.RelativeColumn(1.4f);});
                    var attemptHeaders=ar
                        ?new[]{"المسألة","النتيجة","النقاط","التاريخ (UTC)"}
                        :nl
                            ?new[]{DutchSystemCopy.ExportLabel("problem","Problem"),DutchSystemCopy.ExportLabel("result","Result"),DutchSystemCopy.ExportLabel("points","Points"),DutchSystemCopy.ExportLabel("date_utc","Date (UTC)")}
                            :new[]{"Problem","Result","Points","Date (UTC)"};
                    table.Header(h=>{foreach(var label in attemptHeaders)
                        h.Cell().Background(journeyInk).Padding(6).Text(label).FontColor(Colors.White);});
                    foreach(var a in report.RecentAttempts){
                        AddCell(table,B(a.TitleAr,a.TitleEn));AddCell(table,a.IsCorrect?T("صحيحة","Correct",DutchSystemCopy.ExportLabel("correct","Correct")):T("خاطئة","Incorrect",DutchSystemCopy.ExportLabel("incorrect","Incorrect")));
                        AddCell(table,N(a.PointsEarned));AddCell(table,a.SubmittedAtUtc.ToString("yyyy-MM-dd HH:mm",CultureInfo.InvariantCulture));
                    }
                });
            });
            page.Footer().PaddingTop(8).BorderTop(1).BorderColor(Border).Row(row=>{
                row.RelativeItem().Text("MathSuper").FontColor(journeyInk).SemiBold();
                row.RelativeItem().AlignRight().Text(t=>{t.CurrentPageNumber();t.Span(" / ");t.TotalPages();});
            });
        }));
        return document.GeneratePdf();
    }

    /// <summary>Printable authoring contract for editors and generation tools.</summary>
    public static byte[] CreateAuthoringGuide(bool ar)
    {
        _ = Initialized.Value;
        using var imageStream=typeof(PremiumAnalyticsPdfExporter).Assembly.GetManifestResourceStream("MathWorld.Brand.Logo.png")
            ?? throw new InvalidOperationException("MathSuper approved logo missing");
        using var buffer=new MemoryStream();imageStream.CopyTo(buffer);var logo=buffer.ToArray();
        string T(string a,string e)=>ar?a:e;
        var groups=new (string Title,string[] Lines)[]
        {
            (T("1. التصنيف والبنية","1. Classification and structure"),new[]{
                T("استخدم معرفات حقيقية ومتوافقة للمرحلة والفئة والمهارة الأساسية. اختر من 1 إلى 50 مساراً فريداً من المرحلة نفسها، وحتى 30 مهارة مساندة لا تشمل الأساسية.","Use real compatible stage, category and primary skill IDs. Select 1–50 unique tracks from the same stage and at most 30 distinct secondary skills excluding the primary."),
                "StageId · CategoryId · PrimarySkillId · SecondarySkillIds · TrackIds",
                T("الصعوبة من 1 إلى 5؛ النقاط من 1 إلى 100000 وفق العقد. العنوان حتى 250 حرفاً والسؤال حتى 5000 لكل لغة. الحقول الثنائية تحتوي Ar وEn.","Difficulty 1–5; points 1–100000 under the contract. Title up to 250 and question up to 5000 characters per language. Bilingual objects contain Ar and En."),
                T("لا تخترع معرفات أو مستويات صعوبة. تأكد من تطابق السؤال مع الفئة والمهارات والمنهج المنشور.","Never invent identifiers or difficulty levels. Verify that the question matches the published curriculum and skills.")
            }),
            (T("2. LaTeX والخيارات والتلميحات","2. LaTeX, options and hints"),new[]{
                T("في النصوص، استخدم علامتي الدولار للمعادلة داخل السطر ودولارين مزدوجين للمعادلة المستقلة. في LatexCode وFormulaLatex اكتب LaTeX دون دولارات. استخدم x وy وa وb، وليس رموزاً عربية للمتغيرات.","Use dollar delimiters for inline and double dollar delimiters for display math in text. LatexCode and FormulaLatex contain raw LaTeX. Use Latin mathematical variables."),
                @"$2x+3=11$  |  $$a^2+b^2=c^2$$  |  \frac{3}{4}  |  \sqrt{x}  |  x^{2}",
                @"\int_a^b f(x)\,dx  |  \lim_{x\to0} f(x)  |  JSON: ""LatexCode"": ""\\frac{3}{4}""",
                T("أربعة خيارات مختلفة رياضياً ونصياً؛ صحيح واحد فقط. LatexCode حتى 3000 حرف. لكل مشتت ErrorType حتى 80 حرفاً وReason باللغتين حتى 1000 حرف؛ في الشرح اليدوي المعتمد يمكن تركهما فارغين.","Four mathematically and textually distinct options, exactly one correct. LatexCode max 3000. Each distractor needs ErrorType max 80 and bilingual Reason max 1000; approved manual explanations can omit them."),
                T("تلميحان مختلفان باللغتين، حتى 1000 حرف لكل لغة. الأول يوجه للفكرة والثاني للخطوة التالية، دون كشف الإجابة.","Two distinct bilingual hints, max 1000 characters per language. First guides the idea, second the next step, neither reveals the answer.")
            }),
            (T("3. الحل والفيديو","3. Solution and video"),new[]{
                T("الحل المنظم: Idea (2000)، Steps (من 1 إلى 20، كل خطوة 2000)، Result (1000) إلزامية باللغتين.","Structured solution requires bilingual Idea (2000), Steps (1–20, 2000 per step) and Result (1000)."),
                T("في الإضافة والتعديل التفاعلي فقط: FormulaLatex وSubstitution وVerification وCommonError حتى 2000، وUnit حتى 200، اختيارية عند عدم الانطباق. الحقل الثنائي إما فارغ باللغتين أو مكتمل باللغتين. الاستيراد الجماعي يحتفظ بالتحقق الصارم.","Interactive authoring only: FormulaLatex, Substitution, Verification and CommonError up to 2000, Unit up to 200, are optional if inapplicable. Bilingual optional fields must be empty in both languages or complete in both. Bulk imports retain strict validation."),
                T("الشرح المرن ManualExplanation متاح للأدمن وفق الصلاحيات، حتى 12000 حرف لكل لغة. لا تتجاوز هذه الحدود في الحل المسطح. استخدم خطوات برهانية عند الحاجة دون اختراع قانون أو وحدة.","Admin-authorized ManualExplanation allows up to 12000 characters per language. Flattened solutions must also stay within that limit. Use proof steps when appropriate, never invent a formula or unit."),
                T("YoutubeSolutionUrl اختياري: رابط HTTPS صالح لفيديو YouTube، بطول لا يتجاوز 2048 حرفاً. تحقق من المعاينة قبل الحفظ.","Optional YoutubeSolutionUrl: valid HTTPS YouTube video URL, max 2048 characters. Verify preview before saving.")
            }),
            (T("4. مثال صالح رياضياً","4. Mathematically valid example"),new[]{
                T("أوجد قيمة x إذا كان 2x+3=11. الخيارات: 3، 4 (صحيح)، 7، 8.","Find x if 2x+3=11. Options: 3, 4 (correct), 7, 8."),
                T("المشتتات: 3 خطأ حسابي عند طرح 3؛ 7 جمع 3 بدلاً من طرحها؛ 8 تجاهل القسمة على 2.","Distractors: 3 arithmetic error when subtracting 3; 7 added rather than subtracted 3; 8 omitted division by 2."),
                T("تلميح 1: اعزل الحد الذي يحتوي x. تلميح 2: اطرح 3 من الطرفين.","Hint 1: isolate the term containing x. Hint 2: subtract 3 from both sides."),
                T("الحل: حافظ على تساوي الطرفين. 2x=8 ثم x=4. تحقق: 2(4)+3=11. لا وحدة لهذه المسألة.","Solution: preserve equality. 2x=8, then x=4. Check: 2(4)+3=11. No unit applies."),
                "Title: { Ar, En }; Question: { Ar, En }; Options: [{ LatexCode, IsCorrect, ErrorType, Reason: { Ar, En } }]; Hints: [{ Ar, En }, { Ar, En }]; Solution: { Idea, FormulaLatex, Steps, Substitution, Result, Unit, Verification, CommonError }."
            }),
            (T("5. تعليمات جاهزة لأدوات الذكاء الاصطناعي","5. Prompt for generation tools"),new[]{
                T("ولّد مسائل أصلية وفق عقد WizardProblem. استخدم العربية والإنجليزية ورموزاً رياضية لاتينية. استخدم حصراً معرفات التصنيف التي يزودك بها المستخدم. أخرج JSON صحيحاً، بأربعة خيارات غير متكافئة وصحيح واحد، وأسباب للمشتتات وتلميحين متدرجين وحل قابل للتحقق. في الاستيراد الجماعي أكمل حقول الحل المطلوبة؛ لا تترك حقلاً اختيارياً إلا إذا كان المسار التفاعلي يسمح بذلك. لا تخترع محتوى غير منطبق؛ أشر للمراجع البشري إلى الحالات التي تستلزم شرحاً مرناً.","Generate original problems conforming to WizardProblem. Write Arabic and English with Latin math variables. Use only supplied curriculum identifiers. Output valid JSON, four inequivalent options with one correct answer, distractor reasons, two progressive hints and a verifiable solution. Complete strict solution fields for bulk imports; omit optional fields only when the interactive workflow permits. Flag non-applicable fields for human review rather than inventing content."),
                T("قبل الاعتماد: تحقق مستقلاً من الحساب والبرهان، عدم التكافؤ، تطابق اللغتين، LaTeX، التصنيف والتلميحات. احفظ كمسودة ثم اتبع صلاحيات المراجعة والنشر. لا تغير معرفات الخيارات أو سجل الطالب عند تعديل مسألة منشورة.","Before approval: independently verify math, option inequivalence, translations, LaTeX, classification and hints. Save as a draft and follow review/publication permissions. Never alter option identities or learner history when amending published content.")
            })
        };
        return Document.Create(doc=>doc.Page(page=>{
            page.Size(PageSizes.A4);page.Margin(34);page.PageColor(Colors.White);
            page.DefaultTextStyle(t=>t.FontFamily("IBM Plex Sans Arabic").FontSize(11).FontColor(Navy));
            page.Header().Row(row=>{row.ConstantItem(44).Height(44).Image(logo);row.RelativeItem().PaddingHorizontal(12).AlignMiddle().Text(T("MathSuper | دليل إضافة المسائل","MathSuper | Problem authoring guide")).FontSize(18).Bold().FontColor(Teal);});
            var root=page.Content().PaddingTop(14);root=ar?root.ContentFromRightToLeft():root.ContentFromLeftToRight();
            root.Column(col=>{
                col.Spacing(10);
                foreach(var group in groups){
                    col.Item().EnsureSpace(50).Background(Light).Padding(9).Text(group.Title).FontSize(15).Bold().FontColor(Teal);
                    foreach(var line in group.Lines)col.Item().PaddingHorizontal(6).Text(line);
                }
            });
            page.Footer().AlignCenter().Text(t=>{t.Span("MathSuper • ");t.CurrentPageNumber();t.Span(" / ");t.TotalPages();});
        })).GeneratePdf();
    }

    public static byte[] CreateExamCertificate(MathWorldAPI.Models.CustomExam exam,bool ar,string? publicOrigin=null)
        => CreateExamCertificate(exam, ar ? "ar" : "en", publicOrigin);

    public static byte[] CreateExamCertificate(MathWorldAPI.Models.CustomExam exam,string locale,string? publicOrigin=null)
    {
        var norm=DutchSystemCopy.NormalizeLocale(locale);
        var ar=norm=="ar";
        var nl=norm=="nl";
        var metrics=new (string Label,string Value)[]{
            (ar?"النتيجة":nl?DutchSystemCopy.CertificateLabel("score","Score"):"Score",$"{exam.Score} / {exam.Total}"),
            (ar?"حد النجاح":nl?DutchSystemCopy.CertificateLabel("pass_threshold","Pass threshold"):"Pass threshold",$"{exam.PassPercent}%"),
            (ar?"تاريخ الإصدار":nl?DutchSystemCopy.CertificateLabel("issued","Issued"):"Issued",exam.FinishedAtUtc!.Value.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture))
        };
        var title=ar?"شهادة اجتياز امتحان":nl?DutchSystemCopy.CertificateLabel("exam_certificate_title","Exam achievement certificate"):"Exam achievement certificate";
        return CertificateDocument(norm,title,
            exam.CertificateStudentName??"",ar?exam.TitleAr:exam.TitleEn,exam.StageId,
            metrics,exam.VerificationCode??"",true,publicOrigin);
    }

    public static byte[] CreateCertificate(MathWorldAPI.Models.LearningCertificate certificate,bool ar,string? publicOrigin=null)
        => CreateCertificate(certificate, ar ? "ar" : "en", publicOrigin);

    public static byte[] CreateCertificate(MathWorldAPI.Models.LearningCertificate certificate,string locale,string? publicOrigin=null)
    {
        var norm=DutchSystemCopy.NormalizeLocale(locale);
        var ar=norm=="ar";
        var nl=norm=="nl";
        var metrics=new (string Label,string Value)[]{
            (ar?"المسائل المكتملة":nl?DutchSystemCopy.CertificateLabel("completed_problems","Completed problems"):"Completed problems",certificate.TotalProblems.ToString(CultureInfo.InvariantCulture)),
            (ar?"مهارات الحل المستقل":nl?DutchSystemCopy.CertificateLabel("independent_skills","Independent skills"):"Independent skills",certificate.RequiredSkills.ToString(CultureInfo.InvariantCulture)),
            (ar?"تاريخ الإصدار":nl?DutchSystemCopy.CertificateLabel("issued","Issued"):"Issued",certificate.IssuedAtUtc.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture))
        };
        var title=ar?"شهادة إكمال وإتقان":nl?DutchSystemCopy.CertificateLabel("completion_certificate_title","Certificate of completion and mastery"):"Certificate of completion and mastery";
        return CertificateDocument(norm,title,
            certificate.StudentName,ar?certificate.TitleAr:certificate.TitleEn,certificate.StageId,
            metrics,certificate.VerificationCode,false,publicOrigin);
    }

    // Decorative elements are independent of the learner's data. All actual
    // certificate fields stay native PDF text, and the mark is our own brand.
    private static byte[] CertificateArtwork()
    {
        using var bitmap = new SKBitmap(1684, 1190);
        using var canvas = new SKCanvas(bitmap);
        canvas.Scale(2);
        canvas.Clear(SKColor.Parse("#FFFCF6"));
        using var paint = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke };
        void Frame(float inset,string color,float width)
        {
            paint.Color=SKColor.Parse(color);paint.StrokeWidth=width;
            canvas.DrawRect(new SKRect(inset,inset,842-inset,595-inset),paint);
        }
        Frame(13,"#33204D",2.5f);
        Frame(19,"#AC8A48",.9f);
        Frame(24,"#AC8A48",.5f);
        for(var i=0;i<4;i++)
        {
            canvas.Save();
            canvas.Translate(i%2==0?29:813,i<2?29:566);
            canvas.Scale(i%2==0?1:-1,i<2?1:-1);
            paint.Color=SKColor.Parse("#AC8A48");paint.StrokeWidth=1;
            using var corner=new SKPath();
            corner.MoveTo(0,49);corner.LineTo(0,0);corner.LineTo(49,0);
            corner.MoveTo(7,28);corner.QuadTo(7,7,28,7);
            corner.MoveTo(7,18);corner.QuadTo(18,18,18,7);
            canvas.DrawPath(corner,paint);
            canvas.Restore();
        }
        using var img=SKImage.FromBitmap(bitmap);using var png=img.Encode(SKEncodedImageFormat.Png,100);return png.ToArray();
    }

    private static byte[] CertificateSeal(byte[] logo)
    {
        using var bitmap=new SKBitmap(420,420);
        using var canvas=new SKCanvas(bitmap);canvas.Clear(SKColors.Transparent);
        using var paint=new SKPaint{IsAntialias=true,Color=SKColor.Parse("#493064"),Style=SKPaintStyle.Stroke,StrokeWidth=5};
        canvas.DrawCircle(210,210,195,paint);
        paint.StrokeWidth=2;canvas.DrawCircle(210,210,182,paint);
        canvas.DrawCircle(210,210,129,paint);
        paint.Style=SKPaintStyle.Fill;
        using var fontStream=typeof(PremiumAnalyticsPdfExporter).Assembly.GetManifestResourceStream("MathWorld.Brand.PdfArabicSemiBold.ttf")
            ?? throw new InvalidOperationException("MathSuper certificate seal font missing");
        using var typeface=SKTypeface.FromStream(fontStream)??throw new InvalidOperationException("MathSuper certificate seal font invalid");
        paint.Typeface=typeface;
        paint.TextAlign=SKTextAlign.Center;paint.TextSize=29;paint.FakeBoldText=true;
        canvas.DrawText("MathSuper",210,88,paint);
        paint.TextSize=19;paint.FakeBoldText=false;
        canvas.DrawText("ISSUED BY",210,345,paint);
        using var brand=SKBitmap.Decode(logo)??throw new InvalidOperationException("MathSuper approved logo invalid");
        var scale=Math.Min(146f/brand.Width,146f/brand.Height);var w=brand.Width*scale;var h=brand.Height*scale;
        paint.Color=SKColors.White;paint.FilterQuality=SKFilterQuality.High;
        canvas.DrawBitmap(brand,new SKRect(210-w/2,210-h/2,210+w/2,210+h/2),paint);
        using var img=SKImage.FromBitmap(bitmap);using var png=img.Encode(SKEncodedImageFormat.Png,100);return png.ToArray();
    }

    // Never derive a verification link from the inbound Host header.
    public static string? CertificateVerificationUrl(string code,bool exam,string? publicOrigin=null)
    {
        if(code.Length!=32||code.Any(c=>!Uri.IsHexDigit(c)))return null;
        var origin=string.IsNullOrWhiteSpace(publicOrigin)?"https://mathwordbackend.onrender.com":publicOrigin;
        if(!Uri.TryCreate(origin,UriKind.Absolute,out var uri)||uri.Scheme!="https"||
            uri.AbsolutePath!="/"||uri.Query.Length!=0||uri.Fragment.Length!=0||uri.UserInfo.Length!=0)
            throw new InvalidOperationException("Invalid certificate verification origin");
        return uri.GetLeftPart(UriPartial.Authority)+
            (exam?"/api/exam-certificates/verify/":"/api/certificates/verify/")+code.ToLowerInvariant();
    }

    private static byte[] CertificateDocument(string locale,string title,string student,string scope,int stageId,
        (string Label,string Value)[] metrics,string code,bool exam,string? publicOrigin)
    {
        _=Initialized.Value;
        var norm=DutchSystemCopy.NormalizeLocale(locale);
        var ar=norm=="ar";
        var nl=norm=="nl";
        string T(string a,string e,string key)=>ar?a:nl?DutchSystemCopy.CertificateLabel(key,e):e;
        using var stream=typeof(PremiumAnalyticsPdfExporter).Assembly.GetManifestResourceStream("MathWorld.Brand.Logo.png")
            ?? throw new InvalidOperationException("MathSuper approved report logo missing");
        using var buffer=new MemoryStream();stream.CopyTo(buffer);var logo=buffer.ToArray();
        var seal=CertificateSeal(logo);var artwork=CertificateArtwork();
        var verificationUrl=CertificateVerificationUrl(code,exam,publicOrigin);
        var qr=verificationUrl is null?null:QRCoder.PngByteQRCodeHelper.GetQRCode(verificationUrl,QRCoder.QRCodeGenerator.ECCLevel.Q,8);
        const string accent="#33204D";
        const string royal="#33204D",gold="#AC8A48";
        return Document.Create(doc=>doc.Page(page=>{
            page.Size(PageSizes.A4.Landscape());page.MarginHorizontal(88);page.MarginVertical(40);
            page.PageColor(Colors.White);
            page.Background().Image(artwork).FitArea();
            page.DefaultTextStyle(t=>t.FontFamily("IBM Plex Sans Arabic").FontSize(12).FontColor(Navy));
            var root=page.Content();
            root=ar?root.ContentFromRightToLeft():root.ContentFromLeftToRight();
            // A single bounded sheet; scaling preserves all text even for long
            // bilingual names/scopes and prevents spilling the seal onto page 2.
            root.ScaleToFit().Column(col=>{
                col.Spacing(8);
                col.Item().AlignCenter().Width(40).Height(40).Image(logo).FitArea();
                col.Item().AlignCenter().Text("MathSuper").FontSize(20).Bold().FontColor(royal);
                col.Item().AlignCenter().Text(T("منصة الرياضيات التفاعلية","Interactive mathematics platform","platform_subtitle")).FontSize(10).FontColor(royal);
                col.Item().AlignCenter().Text(title).FontSize(31).Bold().FontColor(royal);
                col.Item().AlignCenter().Width(200).Height(1).Background(gold);
                col.Item().AlignCenter().Text(T("تُمنح هذه الشهادة بكل فخر إلى","Proudly awarded to","awarded_to")).FontSize(13).FontColor("#536377");
                col.Item().PaddingHorizontal(12).PaddingVertical(3).AlignCenter()
                    .Text(student).FontSize(student.Length>100?20:34).Bold().FontColor(royal);
                col.Item().AlignCenter().Text(T("تقديراً لإنجازه التعليمي","In recognition of this learning achievement","recognition")).FontSize(12).FontColor(royal);
                col.Item().Padding(4).AlignCenter()
                    .Text(scope).FontSize(scope.Length>150?13:19).SemiBold().FontColor(accent);
                col.Item().Row(row=>{
                    row.Spacing(8);
                    foreach(var metric in metrics)
                    {
                        row.RelativeItem().Padding(5).AlignCenter().Column(c=>{
                            c.Item().AlignCenter().Text(metric.Label).FontSize(10).FontColor("#536377");
                            c.Item().ContentFromLeftToRight().AlignCenter().Text(metric.Value).FontSize(17).Bold().FontColor(accent);
                        });
                    }
                });
                col.Item().AlignCenter().Width(440).Height(1).Background(gold);
                col.Item().PaddingTop(4).ContentFromLeftToRight().Row(row=>{
                    row.Spacing(10);
                    row.RelativeItem().AlignMiddle().Column(c=>{
                        if(qr!=null)c.Item().AlignCenter().Width(74).Height(74).Image(qr).FitArea();
                        c.Item().AlignCenter().Text(T("رمز التحقق","Verification code","verification_code")).FontSize(10).SemiBold().FontColor(royal);
                        c.Item().ContentFromLeftToRight().AlignCenter().Text(code).FontSize(9);
                    });
                    row.ConstantItem(92).AlignMiddle().Column(c=>{
                        c.Item().AlignCenter().Width(78).Height(78).Image(seal).FitArea();
                        c.Item().AlignCenter().Text(T("ختم المنصة","Platform seal","platform_seal")).FontSize(9).FontColor(royal);
                    });
                    row.RelativeItem().AlignMiddle().Column(c=>{
                        c.Item().AlignCenter().Text("MathSuper").FontSize(13).Bold().FontColor(royal);
                        c.Item().PaddingTop(3).AlignCenter().Width(132).Height(1).Background(gold);
                        c.Item().AlignCenter().Text(T("صادرة عن إدارة المنصة","Issued by platform administration","issued_by")).FontSize(10);
                    });
                });
                col.Item().AlignCenter().Text(T("شهادة إنجاز تعليمية، وليست اعتماداً أكاديمياً رسمياً.","Learning achievement; not formal academic accreditation.","disclaimer")).FontSize(9).FontColor("#536377");
            });
        })).GeneratePdf();
    }

    private static void Metric(IContainer container, string label, object value, string accent)
    {
        container.Column(column =>
        {
            column.Item().Text(label).FontSize(8).FontColor("#536377");
            column.Item().Text(Convert.ToString(value, CultureInfo.InvariantCulture) ?? "")
                .FontSize(15).Bold().FontColor(accent);
        });
    }

    // Each journey station uses its own catalogue denominator. A zero value
    // has no coloured fill; a fully completed station fills the whole track.
    private static void JourneyCompletionBar(IContainer container, string label, int solved, int total, string color)
    {
        var ratio = total > 0 ? Math.Clamp((double)solved / total, 0d, 1d) : 0d;
        var percentage = total > 0 ? (ratio * 100).ToString("0.0", CultureInfo.InvariantCulture) + "%" : "—";
        container.Row(row =>
        {
            row.ConstantItem(200).Text(label).FontSize(8);
            row.RelativeItem().Height(9).Background("#EAF1F6").Row(fill =>
            {
                if (ratio > 0) fill.RelativeItem((float)ratio).Background(color);
                if (ratio < 1) fill.RelativeItem((float)(1 - ratio));
            });
            row.ConstantItem(100).AlignRight().Text($"{solved}/{total}  ·  {percentage}")
                .SemiBold().FontSize(8);
        });
    }

    private static void MetricBar(
        IContainer container, string label, int count, int maximum, string color)
    {
        var ratio = Math.Min(100, 100.0 * count / Math.Max(1, maximum));
        container.Row(row =>
        {
            row.ConstantItem(200).Text(label).FontSize(8);
            row.RelativeItem().Height(9).Background("#EAF1F6").Row(fill =>
            {
                fill.RelativeItem((float)Math.Max(0.01, ratio)).Background(color);
                fill.RelativeItem((float)Math.Max(0.01, 100.0 - ratio));
            });
            row.ConstantItem(36).AlignRight().Text(count.ToString(CultureInfo.InvariantCulture))
                .SemiBold().FontSize(8);
        });
    }

    private static void AddCell(TableDescriptor table, string text)
    {
        table.Cell().BorderBottom(1).BorderColor(Border).Padding(5)
            .Text(text).FontSize(8);
    }
}
