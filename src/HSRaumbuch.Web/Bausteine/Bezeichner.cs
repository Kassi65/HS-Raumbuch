using HubeSoft.Raumbuch.Modell;

namespace HubeSoft.Raumbuch.Web.Bausteine;

public static class Bezeichner
{
    /// <summary>Kurzer lesbarer Name eines Datensatzes.</summary>
    public static string Von(Datensatz s, Werte w) => s switch
    {
        Raum r => $"{r.Nummer} {r.Bezeichnung}",
        Projekt p => string.Join(" ", new[] { p.Nummer, p.Name }.Where(x => !string.IsNullOrEmpty(x))),
        Gebaeude g => $"{g.Kurz} {g.Name}", Geschoss g => $"{g.Kurz} {g.Name}", Bereich g => $"{g.Kurz} {g.Name}", Raumeinheit e => $"{e.Kurz} {e.Name}", Raumtyp t => t.Name, Merkmaldefinition m => m.Name, Preisposition p => p.Bezeichnung, Bedarf b => b.Raumtyp?.Name ?? Texte.Art(typeof(Bedarf)),
        Raumstand x => w.KatalogText("Gewerk", x.Gewerk), Mangel x => $"{x.Nummer} {w.KatalogText("Gewerk", x.Gewerk)}", Pruefergebnis x => x.Text(Texte.Sprache),
        Wand x => x.Nummer, Fenster x => x.Nummer, Tuer x => x.Nummer, Tuerseite x => x.Tuer?.Nummer ?? "",
        Heizkoerper h => $"{h.Hersteller} {h.Modell}".Trim() is { Length: > 0 } t ? t : Texte.Art(typeof(Heizkoerper)),
        Ausstattung a => a.Bezeichnung, Wartung x => x.Beschreibung, Anhang a => a.Dateiname, Katalogeintrag k => k.Text(Texte.Sprache),
        _ => s.GetType().GetProperty("Art")?.GetValue(s) is string art && Feld.Von(s.GetType(), "Art").Angaben.Katalog is { } k ? w.KatalogText(k, art) : Texte.Art(s.GetType())
    };
}
