using MathWorldAPI.Models;

namespace MathWorldAPI.Services;

public static class OptionalEmailPolicy
{
    public static bool HasVerifiedAddress(AppUser u)=>!string.IsNullOrWhiteSpace(u.Email)&&
        string.Equals(u.Email,u.VerifiedNotificationEmail,StringComparison.Ordinal);
    public static bool Allows(AppUser u,string key)=>u.IsActive&&u.Role=="Student"&&HasVerifiedAddress(u)&&
        (key switch {
            "certificate-issued"=>u.EmailLearningUpdates,
            "premium-granted" or "premium-renewed" or "premium-expired"=>u.EmailSubscriptionUpdates,
            "announcement"=>u.EmailImportantAnnouncements,
            _=>false
        });
    public static TransactionalEmail Render(PlatformBrandView brand,string locale,string key)
    {
        var ar=locale=="ar";
        var nl=locale=="nl";
        var (title,body,path)=key switch {
            "certificate-issued"=>(
                ar?"شهادتك التعليمية جاهزة":nl?"Je leercertificaat staat klaar":"Your learning certificate is ready",
                ar?"يمكنك عرض شهادتك وتنزيلها من حسابك.":nl?"Bekijk en download je certificaat vanuit je account.":"View and download your certificate from your account.",
                "/dashboard/certificates"),
            "premium-granted"=>(
                ar?"تم تفعيل Premium":nl?"Premium geactiveerd":"Premium activated",
                ar?"راجع تفاصيل اشتراكك من حسابك.":nl?"Bekijk de details van je abonnement in je account.":"Review your subscription details in your account.",
                "/dashboard"),
            "premium-renewed"=>(
                ar?"تم تجديد Premium":nl?"Premium verlengd":"Premium renewed",
                ar?"راجع تاريخ انتهاء اشتراكك من حسابك.":nl?"Bekijk de nieuwe vervaldatum van je abonnement in je account.":"Review your updated subscription expiry in your account.",
                "/dashboard"),
            "premium-expired"=>(
                ar?"انتهى اشتراك Premium":nl?"Premium verlopen":"Premium expired",
                ar?"تبقى إنجازاتك محفوظة. راجع خطتك الحالية.":nl?"Je prestaties blijven bewaard. Bekijk je huidige abonnement.":"Your achievements remain saved. Review your current plan.",
                "/dashboard"),
            "announcement"=>(
                ar?"إشعار من المنصة":nl?"Platformmelding":"Platform notice",
                ar?"راجع صندوق الإشعارات داخل حسابك.":nl?"Bekijk het meldingenoverzicht in je account.":"Review the notification inbox in your account.",
                "/dashboard"),
            _=>throw new ArgumentException("Unknown optional email template.")
        };
        var urlLocale=nl?"en":locale;
        return MathWorldEmailLayout.Render(brand,locale,title,body,ar?"فتح المنصة":nl?"MathWorld openen":"Open MathWorld",brand.WebsiteUrl+"/"+urlLocale+path);
    }
}
