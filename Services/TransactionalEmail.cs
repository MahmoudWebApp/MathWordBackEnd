using System.Net;
using System.Net.Mail;
using System.Text;

namespace MathWorldAPI.Services;

public sealed record TransactionalEmail(string Subject, string PlainText, string Html);
public enum EmailSendResult { Sent, NotConfigured, Failed }

public interface ITransactionalEmailSender
{
    bool IsConfigured { get; }
    Task<EmailSendResult> SendAsync(string recipient, TransactionalEmail email, CancellationToken ct);
}

/// <summary>One HTML/plain-text layout for all transactional emails; no raw HTML input.</summary>
public static class MathWorldEmailLayout
{
    private static string E(string? value) => WebUtility.HtmlEncode(value ?? "");
    private static string TextBlock(string? value) => E(value).Replace("\r\n", "\n").Replace("\r", "\n").Replace("\n", "<br>");
    public static TransactionalEmail Render(PlatformBrandView brand, string locale, string title,
        string body, string? actionLabel = null, string? actionUrl = null)
    {
        if (actionUrl is not null && (!PlatformBrandService.IsSameOrigin(actionUrl, brand.WebsiteUrl) ||
            string.IsNullOrWhiteSpace(actionLabel)))
            throw new ArgumentException("Email actions must target the official platform.");
        var ar = locale == "ar";
        var nl = locale == "nl";
        var p = brand.Profile;
        var name = ar ? p.NameAr : p.NameEn;
        var wordmark = string.Equals(name,PlatformBrandService.BrandName,StringComparison.OrdinalIgnoreCase)
            ? "<span dir=\"ltr\"><span style=\"color:#5C24FF\">Math</span><span style=\"color:#FF2399\">Super</span></span>"
            : E(name);
        var description = ar ? p.DescriptionAr : p.DescriptionEn;
        var address = ar ? p.ContactAddressAr : p.ContactAddressEn;
        var direction = ar ? "rtl" : "ltr";
        var alignment = ar ? "right" : "left";
        var htmlLang = ar ? "ar" : nl ? "nl" : "en";
        var plain = new StringBuilder().AppendLine(name).AppendLine().AppendLine(title).AppendLine(body);
        var html = new StringBuilder()
            .Append($"<!doctype html><html lang=\"{htmlLang}\" dir=\"{direction}\"><head><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width,initial-scale=1\"></head><body style=\"margin:0;background:#f5f3ff;font-family:Arial,sans-serif;color:#1f2937\"><table role=\"presentation\" width=\"100%\" cellspacing=\"0\" cellpadding=\"0\" style=\"background:#f5f3ff\"><tr><td align=\"center\" style=\"padding:16px 8px\"><table role=\"presentation\" width=\"100%\" cellspacing=\"0\" cellpadding=\"0\" style=\"max-width:600px;background:#fff;border:1px solid #e5e7eb;border-radius:0;overflow:hidden\"><tr><td style=\"height:5px;line-height:5px;font-size:0;background:#5c24ff;background-image:linear-gradient(90deg,#5c24ff,#ff2399)\">&nbsp;</td></tr><tr><td style=\"padding:24px;background:#fff;color:#4c1d95;text-align:center;border-bottom:1px solid #e5e7eb\">");
        if (PlatformBrandService.IsSameOrigin(p.LogoUrl, brand.WebsiteUrl))
            html.Append($"<img src=\"{E(p.LogoUrl)}\" alt=\"{E(name)}\" width=\"64\" height=\"64\" style=\"display:block;margin:auto\">");
        html.Append($"<strong style=\"display:block;font-size:22px;line-height:1.4;margin-top:8px\">{wordmark}</strong></td></tr><tr><td dir=\"{direction}\" align=\"{alignment}\" style=\"padding:24px;direction:{direction};text-align:{alignment}\"><h1 style=\"margin:0 0 16px;color:#5c24ff;font-size:22px;line-height:1.5\">{E(title)}</h1><p style=\"font-size:16px;line-height:1.8;margin:0 0 16px\">{TextBlock(body)}</p>");
        if (actionUrl is not null)
        {
            html.Append($"<p><a style=\"display:inline-block;background:#5c24ff;color:#fff;padding:14px 24px;border-radius:0;text-decoration:none;font-weight:bold\" href=\"{E(actionUrl)}\">{E(actionLabel)}</a></p><p dir=\"ltr\" style=\"font-size:12px;overflow-wrap:anywhere;direction:ltr;text-align:{alignment}\">{E(actionUrl)}</p>");
            plain.AppendLine().AppendLine(actionLabel).AppendLine(actionUrl);
        }
        var footerNote = ar ? "هذه رسالة من منصة MathSuper." : nl ? "Dit is een bericht van MathSuper." : "This is a message from MathSuper.";
        html.Append($"</td></tr><tr><td dir=\"{direction}\" align=\"{alignment}\" style=\"direction:{direction};text-align:{alignment};padding:24px;background:#f9fafb;border-top:1px solid #e5e7eb;font-size:13px;line-height:1.8\"><strong>{wordmark}</strong><p>{footerNote}</p>");
        plain.AppendLine().AppendLine(name);
        foreach (var value in new[] { description, address, p.Phone, p.SupportEmail })
            if (!string.IsNullOrWhiteSpace(value)) { html.Append($"<div>{E(value)}</div>"); plain.AppendLine(value); }
        string? Localize(string? value, string page) =>
            !ar && value == brand.WebsiteUrl + "/ar/" + page ? brand.WebsiteUrl + "/en/" + page : value;
        var links = new List<(string Label, string? Url)>
        {
            (ar ? "الموقع الرسمي" : nl ? "Website" : "Website", brand.WebsiteUrl),
            (ar ? "المساعدة" : nl ? "Hulp" : "Help", Localize(p.HelpUrl, "contact")),
            (ar ? "الخصوصية" : nl ? "Privacy" : "Privacy", Localize(p.PrivacyUrl, "privacy")),
            (ar ? "الشروط" : nl ? "Voorwaarden" : "Terms", p.TermsUrl)
        };
        foreach (var link in links)
            if (PlatformBrandService.IsSafeHttpsUrl(link.Url))
            {
                html.Append($"<div><a style=\"color:#5b21b6\" href=\"{E(link.Url)}\">{E(link.Label)}</a></div>");
                plain.AppendLine($"{link.Label}: {link.Url}");
            }
        var social = p.SocialLinks.Where(x => x.IsEnabled && PlatformBrandService.IsSafeHttpsUrl(x.Url))
            .OrderBy(x => x.DisplayOrder).ThenBy(x => x.Platform).ToArray();
        if (social.Length > 0)
        {
            var heading = ar ? "تابعونا على مواقع التواصل الاجتماعي" : nl ? "Volg ons op sociale media" : "Follow us on social media";
            html.Append($"<p style=\"margin:18px 0 8px;font-weight:bold;text-align:center\">{E(heading)}</p><div style=\"text-align:center\">");
            plain.AppendLine().AppendLine(heading);
            foreach (var link in social)
            {
                var label = ar ? link.LabelAr : link.LabelEn;
                // Same-origin PNGs derived from the web footer artwork. PNG
                // works in mail clients that do not support SVG; alt and
                // plain text retain accessible links when images are blocked.
                var icon = link.Platform.Trim().ToLowerInvariant() switch
                {
                    "facebook" => "facebook", "instagram" => "instagram", "youtube" => "youtube",
                    "tiktok" => "tiktok", "linkedin" => "linkedin", "twitter" or "x" or "x (twitter)" => "x",
                    "github" => "github", _ => "link"
                };
                var iconUrl = brand.WebsiteUrl.TrimEnd('/') + "/email-social/" + icon + ".png";
                html.Append($"<a href=\"{E(link.Url)}\" title=\"{E(label)}\" aria-label=\"{E(label)}\" style=\"display:inline-block;margin:4px;padding:10px;border:1px solid #9ca3af;border-radius:0;background:#fff;color:#6b7280;text-decoration:none;vertical-align:middle\"><img src=\"{E(iconUrl)}\" alt=\"{E(label)}\" width=\"20\" height=\"20\" style=\"display:block;border:0;width:20px;height:20px\"></a>");
                plain.AppendLine($"{label}: {link.Url}");
            }
            html.Append("</div>");
        }
        var copyright = ar ? $"© {DateTime.UtcNow.Year} {name}. جميع الحقوق محفوظة." : nl ? $"© {DateTime.UtcNow.Year} {name}. Alle rechten voorbehouden." : $"© {DateTime.UtcNow.Year} {name}. All rights reserved.";
        html.Append($"<p style=\"margin-top:16px;color:#6b7280;font-size:12px\">{E(copyright)}</p>");
        plain.AppendLine().AppendLine(copyright);
        html.Append("</td></tr></table></td></tr></table></body></html>");
        return new TransactionalEmail(title.Replace('\r', ' ').Replace('\n', ' '), plain.ToString(), html.ToString());
    }
}

/// <summary>Adapter for the existing explicit SMTP route. Configuration is server-side only.</summary>
public sealed class SmtpTransactionalEmailSender(IConfiguration configuration) : ITransactionalEmailSender
{
    private sealed record Settings(string Host, int Port, string From, string User, string Password);
    private Settings? ReadSettings()
    {
        var host = configuration["MathWorldEmail:Host"]?.Trim();
        var from = configuration["MathWorldEmail:From"]?.Trim();
        var user = configuration["MathWorldEmail:User"]?.Trim();
        var password = configuration["MathWorldEmail:Password"];
        if (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(from) ||
            string.IsNullOrWhiteSpace(user) || string.IsNullOrWhiteSpace(password) ||
            !int.TryParse(configuration["MathWorldEmail:Port"] ?? "587", out var port) ||
            port is < 1 or > 65535 || !MailAddress.TryCreate(from, out _)) return null;
        return new Settings(host, port, from, user, password);
    }

    public bool IsConfigured => ReadSettings() is not null;
    public async Task<EmailSendResult> SendAsync(string recipient, TransactionalEmail email, CancellationToken ct)
    {
        var settings = ReadSettings();
        if (settings is null) return EmailSendResult.NotConfigured;
        if (!MailAddress.TryCreate(recipient, out var address)) return EmailSendResult.Failed;
        try
        {
            using var message = new MailMessage
            {
                From = new MailAddress(settings.From, PlatformBrandService.BrandName),
                Subject = email.Subject, Body = email.PlainText, IsBodyHtml = false,
                SubjectEncoding = Encoding.UTF8, BodyEncoding = Encoding.UTF8
            };
            message.To.Add(address);
            message.AlternateViews.Add(AlternateView.CreateAlternateViewFromString(email.Html, Encoding.UTF8, "text/html"));
            using var client = new SmtpClient(settings.Host, settings.Port)
            {
                Credentials = new NetworkCredential(settings.User, settings.Password),
                EnableSsl = true, DeliveryMethod = SmtpDeliveryMethod.Network, Timeout = 15000
            };
            await client.SendMailAsync(message, ct);
            return EmailSendResult.Sent;
        }
        catch (Exception ex) when (ex is SmtpException or InvalidOperationException or IOException)
        {
            return EmailSendResult.Failed;
        }
    }
}
