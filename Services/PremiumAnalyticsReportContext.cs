using System.Globalization;
using MathWorldAPI.Controllers;

namespace MathWorldAPI.Services;

/// <summary>Shared localized interpretation of the report's actual filters and measurement basis.</summary>
public static class PremiumAnalyticsReportContext
{
    public static IReadOnlyList<string> Lines(StudentPremiumAnalyticsController.StudentAnalyticsReport report,bool ar)
        => Lines(report, ar ? "ar" : "en");

    public static IReadOnlyList<string> Lines(StudentPremiumAnalyticsController.StudentAnalyticsReport report,string locale)
    {
        var norm=DutchSystemCopy.NormalizeLocale(locale);
        var ar=norm=="ar";
        var nl=norm=="nl";
        string T(string a,string e,string n)=>ar?a:nl?n:e;
        string Name(string? name,bool selected)=>!string.IsNullOrWhiteSpace(name)?name:
            selected?T("اختيار محدد","Selected filter","Geselecteerd filter"):T("الكل","All","Alle");
        string Day(DateTime date)=>date.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture);
        var lines=new List<string>{
            T("المرحلة: ","Stage: ","Onderwijsniveau: ")+Name(ar?report.FilterStageNameAr:report.FilterStageNameEn,report.FilterStageId.HasValue),
            T("الصف / المساق: ","Grade / course: ","Leerjaar / cursus: ")+Name(ar?report.FilterTrackNameAr:report.FilterTrackNameEn,report.FilterTrackId.HasValue),
            T("الفئة: ","Category: ","Categorie: ")+Name(ar?report.FilterCategoryNameAr:report.FilterCategoryNameEn,report.FilterCategoryId.HasValue),
            T("الفترة (UTC): ","Period (UTC): ","Periode (UTC): ")+(report.WindowStartUtc.HasValue?
                Day(report.WindowStartUtc.Value)+" — "+Day(report.GeneratedAtUtc):
                T("كل السجل حتى ","All records through ","Alle gegevens tot en met ")+Day(report.GeneratedAtUtc))};
        if(report.SharedPractice)lines.Add(T(
            "التدريب العادي مشترك ضمن المرحلة، مفلتر على مسائل الصف المختار، وليس منسوباً حصراً إليه.",
            "Ordinary practice is shared within the stage and filtered to the selected grade’s problems; it is not exclusively attributed to that grade.",
            "Reguliere oefening wordt binnen het niveau gedeeld en gefilterd op de opgaven van het gekozen leerjaar; deze wordt niet uitsluitend aan dat leerjaar toegeschreven."));
        if(report.ScoreBasis=="PermanentAchievements")
        {
            if(report.SharedPractice)lines.Add(T(
                "المحلولة والنقاط: إنجازات دائمة فريدة ضمن نطاق التدريب المشترك والجلسات المسجلة للصف.",
                "Solved and points: unique permanent credits within the shared practice scope and recorded grade sessions.",
                "Opgelost en punten: unieke permanente prestaties binnen de gedeelde oefening en geregistreerde leerjaarsessies."));
            else lines.Add(T(
                "المحلولة والنقاط: إنجازات فريدة دائمة وفق الفترة؛ تُنسب للمساق الذي حصل فيه الإنجاز الأول عند التصفية.",
                "Solved and points: unique permanent credits within the period; a track filter attributes the credit to its original earning track.",
                "Opgelost en punten: unieke permanente prestaties binnen de periode; een filter wijst de prestatie toe aan het oorspronkelijke leerpad."));
            lines.Add(T(
                "دفتر الأخطاء: الحالة الحالية، وليس سجلاً تاريخياً للفترة.",
                "Review errors: current state, not historical errors within the period.",
                "Foutenschrift: huidige status, geen historisch overzicht van de periode."));
            lines.Add(T("المحاولات في الجلسات الموجهة: ","Guided-session attempts: ","Pogingen in begeleide sessies: ")+report.GuidedAttempts.ToString(CultureInfo.InvariantCulture)+
                T("؛ الوقت المسجل للتدريب العادي فقط.","; measured time covers ordinary practice only.","; gemeten tijd geldt alleen voor reguliere oefening."));
        }
        else lines.Add(T(
            "المحلولة: التقدم الحالي؛ المحاولات: السجل المسجل.",
            "Solved: active progress; attempts: recorded history.",
            "Opgelost: huidige voortgang; pogingen: geregistreerde geschiedenis."));
        return lines;
    }
}
