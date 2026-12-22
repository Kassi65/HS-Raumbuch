namespace HubeSoft.Raumbuch.Web.Dienste;

/// <summary>Kurzform T("…") und F("…") in Razor-Dateien.</summary>
public static class Kurz
{
    public static string T(string schluessel) => Texte.T(schluessel);
    public static string F(string schluessel, params object?[] werte) => Texte.F(schluessel, werte);
}
