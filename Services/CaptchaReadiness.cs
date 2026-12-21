// File: MathWorldAPI/Services/CaptchaReadiness.cs
// Description: v004 — startup configuration-readiness diagnostic for the
// Turnstile CAPTCHA feature.
//
// Purpose: the independent production review found the Render service
// directly configuring ONLY MathWorldCaptcha__Enabled, MathWorldCaptcha__
// SecretKey and MathWorldCaptcha__Hostname, while MathWorldCaptcha__SiteKey
// and the MathWorldCaptcha__Hostnames__N entries were absent from the direct
// listing (linked environment groups could not be inspected). Each missing
// name has a concrete, silent failure mode:
//
//   SiteKey missing  -> the backend-hosted /captcha-challenge page renders
//                       its "unavailable" notice, so a demanded challenge can
//                       never complete for the Flutter app.
//   Hostnames missing-> tokens rendered on the WEB frontend origin (the
//                       Next.js widget renders inline on the Vercel origin)
//                       fail the hostname check and answer CAPTCHA_INVALID.
//
// The diagnostic states, from the SAME code path verification uses
// (AuthCaptchaService.AllowedHostnames), what is configured and what will
// happen — WITHOUT printing a single value: booleans, counts and verdicts
// only. The secret key, the site key and the hostname values are never
// logged. The check is read-only and changes no behaviour: mandatory
// challenges keep failing closed exactly as before.
using Microsoft.Extensions.Configuration;

namespace MathWorldAPI.Services;

public static class CaptchaReadiness
{
    public sealed record Report(
        bool Enabled,
        bool SecretKeySet,
        int AllowListCount,
        bool SiteKeySet);

    /// <summary>Reads the configuration; never throws for missing values.</summary>
    public static Report Inspect(AuthCaptchaService service, IConfiguration config)
    {
        var allowList = service.AllowedHostnames();
        return new Report(
            Enabled: config.GetValue<bool>("MathWorldCaptcha:Enabled"),
            SecretKeySet: !string.IsNullOrWhiteSpace(
                config["MathWorldCaptcha:SecretKey"]),
            AllowListCount: allowList.Length,
            SiteKeySet: !string.IsNullOrWhiteSpace(service.SiteKey));
    }

    /// <summary>
    /// One startup log line. Contains only booleans, counts and verdicts —
    /// never the secret, the site key or any hostname value.
    /// </summary>
    public static string Describe(Report report)
    {
        if (!report.Enabled)
        {
            return "CAPTCHA readiness: Enabled=False; optional legacy " +
                "verification passes through and mandatory challenges fail " +
                "closed. No further CAPTCHA settings are required while off.";
        }

        if (!report.SecretKeySet || report.AllowListCount == 0)
        {
            return "CAPTCHA readiness: CONFIGURATION OUTAGE — Enabled=True but " +
                (report.SecretKeySet ? "the hostname allow-list is EMPTY" : "SecretKey is MISSING") +
                "; every verification reports Unavailable and every mandatory " +
                "challenge fails closed (CAPTCHA_UNAVAILABLE).";
        }

        var verdict = "CAPTCHA readiness: Enabled=True; SecretKey=SET; " +
            $"hostname allow-list entries={report.AllowListCount}; " +
            $"SiteKey={(report.SiteKeySet ? "SET" : "MISSING")}.";
        if (!report.SiteKeySet)
        {
            verdict += " NOTE: the backend-hosted /captcha-challenge page will " +
                "render its unavailable notice — the Flutter app cannot " +
                "complete a demanded challenge until MathWorldCaptcha:SiteKey " +
                "is configured.";
        }
        if (report.AllowListCount <= 1)
        {
            verdict += " NOTE: with a single allow-list entry only tokens " +
                "rendered on that origin verify; the web widget renders on the " +
                "frontend origin and needs it listed via " +
                "MathWorldCaptcha:Hostnames__0 (see the deployment checklist).";
        }
        return verdict;
    }
}
