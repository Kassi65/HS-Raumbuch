namespace HubeSoft.Raumbuch.Web.Dienste;

/// <summary>Kurzform T("…") und F("…") in Razor-Dateien.</summary>
public static class Kurz
{
    public static string T(string schluessel) => Texte.T(schluessel);
    /// <summary>Datum für Eingabefelder vom Typ „date“ und zurück.</summary>
    public static string? Tag(DateOnly? d) => d?.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
    public static DateOnly? Tag(object? eingabe) => DateOnly.TryParseExact(eingabe as string, "yyyy-MM-dd", out var t) ? t : null;
    public static string F(string schluessel, params object?[] werte) => Texte.F(schluessel, werte);
}
