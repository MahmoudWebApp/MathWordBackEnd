namespace MathWorldAPI.Services;

/// <summary>Fixed, bilingual, non-sensitive previews and allowlisted test messages.
/// Never generates a live authentication token or claims a real event occurred.
/// All variants use the shared platform layout and official-origin CTA.</summary>
public static class EmailTemplateSamples
{
    public static readonly IReadOnlyList<string> Keys=Array.AsReadOnly(new[]{
        "test","password-reset","password-changed","supervisor-invite","welcome",
        "premium-granted","premium-renewed","premium-expired","announcement","certificate-issued"
    });
    public static bool Contains(string? key)=>key!=null&&Keys.Contains(key,StringComparer.Ordinal);
    public static TransactionalEmail Render(PlatformBrandView brand,string language,string key,bool test)
    {
        if(language is not ("ar" or "en" or "nl")||!Contains(key))throw new ArgumentException("Unknown email sample.");
        var ar=language=="ar";
        var nl=language=="nl";
        var (title,body,path)=key switch
        {
            "password-reset"=>(
                ar?"استعادة كلمة المرور":nl?"Wachtwoord opnieuw instellen":"Reset your password",
                ar?"استخدم الرابط خلال 20 دقيقة. تجاهل الرسالة إذا لم تطلب الاستعادة.":nl?"Gebruik de link binnen 20 minuten. Negeer deze e-mail als je dit niet hebt aangevraagd.":"Use the link within 20 minutes. Ignore this email if you did not request a reset.",
                "/reset-password"),
            "password-changed"=>(
                ar?"تم تغيير كلمة المرور":nl?"Wachtwoord gewijzigd":"Password changed",
                ar?"تم تغيير كلمة مرور حسابك. إذا لم تكن أنت، تواصل مع الدعم.":nl?"Het wachtwoord van je account is gewijzigd. Was jij dit niet? Neem contact op met ondersteuning.":"Your account password changed. If this was not you, contact support.",
                "/contact"),
            "supervisor-invite"=>(
                ar?"دعوة للانضمام كمشرف":nl?"Uitnodiging als begeleider":"Supervisor invitation",
                ar?"دعاك مسؤول المنصة لتعيين كلمة مرور حساب المشرف. استخدم الرابط خلال 20 دقيقة.":nl?"De platformbeheerder heeft je uitgenodigd om je wachtwoord in te stellen. Gebruik de link binnen 20 minuten.":"The platform administrator invited you to set your supervisor password. Use the link within 20 minutes.",
                "/reset-password"),
            "welcome"=>(
                ar?"أهلاً بك في MathSuper":nl?"Welkom bij MathSuper":"Welcome to MathSuper",
                ar?"أكّد بريد حسابك خلال 20 دقيقة لتتمكن من اختيار رسائل المنصة الاختيارية.":nl?"Bevestig je e-mailadres binnen 20 minuten om optionele platformberichten te kunnen kiezen.":"Verify your account email within 20 minutes to choose optional platform messages.",
                "/verify-email"),
            "premium-granted"=>(
                ar?"تم تفعيل Premium":nl?"Premium geactiveerd":"Premium activated",
                ar?"يمكنك الاطلاع على مزايا اشتراكك وتاريخ انتهائه من حسابك.":nl?"Bekijk de voordelen en de vervaldatum van je abonnement in je account.":"See your subscription benefits and expiry date in your account.",
                "/dashboard"),
            "premium-renewed"=>(
                ar?"تم تجديد Premium":nl?"Premium verlengd":"Premium renewed",
                ar?"راجع تاريخ انتهاء اشتراكك الجديد في حسابك.":nl?"Bekijk de bijgewerkte vervaldatum van je abonnement in je account.":"Check the updated subscription expiry in your account.",
                "/dashboard"),
            "premium-expired"=>(
                ar?"انتهى اشتراك Premium":nl?"Premium verlopen":"Premium expired",
                ar?"تبقى إنجازاتك محفوظة. راجع تفاصيل خطتك الحالية من حسابك.":nl?"Je prestaties blijven bewaard. Bekijk je huidige abonnement in je account.":"Your achievements remain saved. Review your current plan in your account.",
                "/dashboard"),
            "announcement"=>(
                ar?"إشعار من المنصة":nl?"Platformmelding":"Platform announcement",
                ar?"راجع صندوق الإشعارات داخل حسابك.":nl?"Open het meldingenoverzicht in je account.":"Open the notification inbox in your account.",
                "/dashboard"),
            "certificate-issued"=>(
                ar?"شهادتك التعليمية جاهزة":nl?"Je leercertificaat staat klaar":"Your learning certificate is ready",
                ar?"يمكنك فتح شهاداتك وتنزيلها من حسابك.":nl?"Open en download je certificaten vanuit je account.":"Open your certificates and download them from your account.",
                "/dashboard/certificates"),
            _=>(
                ar?"رسالة اختبار MathSuper":nl?"MathSuper-testbericht":"MathSuper test email",
                ar?"هذه رسالة تجريبية من إعدادات الإدارة.":nl?"Dit is een testbericht vanuit de beheerinstellingen.":"This is a test email from administration settings.",
                "/")
        };
        // Sample messages are always marked, including previews. No reset
        // fragment, live identity, verification code or student data.
        var prefix=test?(ar?"[اختبار] ":"[TEST] "):(ar?"[معاينة] ":nl?"[VOORBEELD] ":"[PREVIEW] ");
        var disclaimer=ar?"هذه رسالة تجريبية لا تمثل حدثاً حقيقياً، ولا تحتوي رمزاً صالحاً لاستعادة الحساب."
            :nl?"Dit voorbeeld vertegenwoordigt geen echte gebeurtenis en bevat geen geldige herstelcode."
            :"This sample does not represent a real event and contains no valid account recovery token.";
        // Use /en route segment for nl until public /nl web routes are activated.
        var urlLocale=nl?"en":language;
        return MathWorldEmailLayout.Render(brand,language,prefix+title,disclaimer+"\n\n"+body,
            ar?"زيارة المنصة":nl?"MathSuper bezoeken":"Visit MathSuper",brand.WebsiteUrl+"/"+urlLocale+(path=="/"?"":path));
    }
}
