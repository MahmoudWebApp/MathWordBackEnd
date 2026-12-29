namespace MathWorldAPI.Services;

/// <summary>
/// Canonical Dutch (nl-NL) system copy for non-bank UI/chrome elements:
/// notifications, badges, certificates, leaderboard fallbacks, and report/export labels.
/// Never contains mathematical bank content (questions, options, hints, or solutions).
/// Active only when DutchContent preview is explicitly enabled and requested.
/// </summary>
internal static class DutchSystemCopy
{
    internal const string AnonymousLearner = "Leerling";

    internal static string NormalizeLocale(string? locale) =>
        locale switch
        {
            _ when locale is not null && (string.Equals(locale, "nl", StringComparison.OrdinalIgnoreCase) || string.Equals(locale, "nl-NL", StringComparison.OrdinalIgnoreCase)) => "nl",
            _ when locale is not null && (string.Equals(locale, "en", StringComparison.OrdinalIgnoreCase) || locale.StartsWith("en-", StringComparison.OrdinalIgnoreCase) || locale.StartsWith("en_", StringComparison.OrdinalIgnoreCase)) => "en",
            _ => "ar"
        };

    internal sealed record NotificationText(string Title, string Body);

    private static readonly Dictionary<string, NotificationText> NotificationsByEnglishTitle =
        new(StringComparer.Ordinal)
        {
            ["Daily challenge"] = new(
                "Dagelijkse uitdaging",
                "Oefen vandaag met de opgaven van je leerjaar of niveau en zet je voortgang voort."),
            ["Premium expired"] = new(
                "Premium verlopen",
                "Je prestaties blijven bewaard. Bekijk je abonnement in je account."),
            ["Your learning certificate is ready"] = new(
                "Je leercertificaat staat klaar",
                "Bekijk en download je certificaat bij Mijn leercertificaten."),
            ["Password changed"] = new(
                "Wachtwoord gewijzigd",
                "Je wachtwoord is gewijzigd. Was jij dit niet? Neem contact op met ondersteuning."),
            ["Password reset"] = new(
                "Wachtwoord opnieuw ingesteld",
                "Je wachtwoord is opnieuw ingesteld. Was jij dit niet? Neem contact op met ondersteuning.")
        };

    internal static NotificationText? LocalizeNotification(string? titleEn) =>
        titleEn is not null && NotificationsByEnglishTitle.TryGetValue(titleEn, out var localized)
            ? localized
            : null;

    private static readonly Dictionary<string, string> BadgeTitles = new(StringComparer.Ordinal)
    {
        ["first_step"] = "Eerste stap",
        ["getting_started"] = "Sterke start",
        ["steady_solver"] = "Vaste doorzetter",
        ["problem_explorer"] = "Opgavenverkenner",
        ["century_club"] = "Honderd opgaven",
        ["number_master"] = "Getallenmeester",
        ["math_champion"] = "Wiskundekampioen",
        ["legend"] = "Wiskundelegende",
        ["all_stages_explorer"] = "Verkenner van alle niveaus",
        ["grade_scholar"] = "Uitblinker van het leerjaar",
        ["stage_scholar"] = "Uitblinker van het niveau",
        ["grade_champion"] = "Kampioen van het leerjaar",
        ["stage_champion"] = "Kampioen van het niveau",
        ["grade_master"] = "Meester van het leerjaar",
        ["stage_master"] = "Meester van het niveau",
        ["category_expert"] = "Categorie-expert",
        ["multi_skilled"] = "Veelzijdig",
        ["perfect_solver"] = "Perfecte oplosser",
        ["week_streak"] = "Toegewijde leerling",
        ["month_streak"] = "Maanduitdaging",
        ["first-practice"] = "Eerste oefensessie",
        ["first-daily"] = "Eerste dagelijkse uitdaging",
        ["seven-daily-days"] = "Zeven uitdagingsdagen",
        ["persistence"] = "Doorzettingsvermogen"
    };

    private static readonly Dictionary<string, string> CertificateLabels = new(StringComparer.Ordinal)
    {
        ["exam_certificate_title"] = "Certificaat van geslaagd examen",
        ["completion_certificate_title"] = "Certificaat van voltooiing en beheersing",
        ["platform_subtitle"] = "Interactief wiskundeplatform",
        ["awarded_to"] = "Met trots toegekend aan",
        ["recognition"] = "Ter erkenning van deze leerprestatie",
        ["score"] = "Score",
        ["pass_threshold"] = "Slaaggrens",
        ["completed_problems"] = "Voltooide opgaven",
        ["independent_skills"] = "Zelfstandige vaardigheden",
        ["issued"] = "Uitgegeven",
        ["verification_code"] = "Verificatiecode",
        ["platform_seal"] = "Platformzegel",
        ["issued_by"] = "Uitgegeven door de platformadministratie",
        ["disclaimer"] = "Leerprestatie; geen formele academische accreditatie."
    };

    private static readonly Dictionary<string, string> ExportLabels = new(StringComparer.Ordinal)
    {
        ["category"] = "Categorie",
        ["total_problems"] = "Totaal opgaven",
        ["solved_of_total"] = "Opgelost / Totaal",
        ["solved"] = "Opgelost",
        ["mastered"] = "Beheerst",
        ["mastery_percent"] = "Beheersing %",
        ["attempts"] = "Pogingen",
        ["correct_count"] = "Juist",
        ["accuracy"] = "Nauwkeurigheid",
        ["points"] = "Punten",
        ["problem"] = "Opgave",
        ["result"] = "Resultaat",
        ["date_utc"] = "Datum (UTC)",
        ["recent_attempts"] = "Recente pogingen",
        ["no_attempts"] = "Geen pogingen",
        ["correct"] = "Juist",
        ["incorrect"] = "Onjuist",
        ["ordinary_time"] = "Reguliere tijd",
        ["ordinary_time_seconds"] = "Reguliere oefentijd (seconden)"
    };

    internal static IReadOnlyDictionary<string, string> BadgeTitleCatalog => BadgeTitles;
    internal static IReadOnlyDictionary<string, string> CertificateLabelCatalog => CertificateLabels;
    internal static IReadOnlyDictionary<string, string> ExportLabelCatalog => ExportLabels;

    internal static string BadgeTitle(string key, string englishFallback) =>
        BadgeTitles.TryGetValue(key, out var dutch) ? dutch : englishFallback;

    internal static string BadgeDescription(string key, int requiredCount, string englishFallback, string? scopeNameNl = null) =>
        key switch
        {
            "milestone" => $"Los {requiredCount} verschillende opgaven op in alle leerpaden van dit niveau, inclusief eerdere oplossingen.",
            "all_stages_explorer" => "Los minstens één opgave op in elk niveau.",
            "grade_scholar" or "stage_scholar" when !string.IsNullOrWhiteSpace(scopeNameNl) =>
                $"Voltooi ten minste 50% van de opgaven in {scopeNameNl}.",
            "grade_champion" or "stage_champion" when !string.IsNullOrWhiteSpace(scopeNameNl) =>
                $"Voltooi alle opgaven in {scopeNameNl}.",
            "grade_master" or "stage_master" when !string.IsNullOrWhiteSpace(scopeNameNl) =>
                $"Beheers alle opgaven in {scopeNameNl}.",
            "category_expert" => "Voltooi alle opgaven in één categorie.",
            "multi_skilled" => "Voltooi drie verschillende categorieën.",
            "perfect_solver" => "Los 10 verschillende opgaven op bij de eerste poging zonder hints.",
            "week_streak" => "Registreer een echte poging op 7 opeenvolgende UTC-dagen.",
            "month_streak" => "Registreer een echte poging op 30 opeenvolgende UTC-dagen.",
            _ => englishFallback
        };

    internal static string CertificateLabel(string key, string englishFallback) =>
        CertificateLabels.TryGetValue(key, out var dutch) ? dutch : englishFallback;

    internal static string ExportLabel(string key, string englishFallback) =>
        ExportLabels.TryGetValue(key, out var dutch) ? dutch : englishFallback;
}
