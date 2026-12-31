using HubeSoft.Raumbuch.Modell;

namespace HubeSoft.Raumbuch.Fachlogik;

public enum Friststufe { Ueberfaellig, Unbekannt, Tage30, Tage90, Spaeter }

/// <summary>Eine wiederkehrende Wartung oder Spülung. Fällig ist null, wenn kein Startdatum bekannt ist.</summary>
public sealed record Frist(Datensatz Satz, Gebaeude? Gebaeude, string Ort, int? RaumId, string Bauteil, int Intervall, DateOnly? Letzte, DateOnly? Faellig, string? Firma, Friststufe Stufe)
{
    public string Art => Satz.GetType().Name;
}

/// <summary>Leere Angaben schränken nicht ein.</summary>
public sealed record Fristfilter(string? Gebaeude = null, string? Art = null, string? Firma = null, string? Stufe = null)
{
    public bool Passt(Frist f) => (string.IsNullOrEmpty(Gebaeude) || f.Gebaeude?.Kurz == Gebaeude) && (string.IsNullOrEmpty(Art) || f.Art == Art)
        && (string.IsNullOrEmpty(Firma) || f.Firma == Firma) && (string.IsNullOrEmpty(Stufe) || f.Stufe.ToString() == Stufe);
}

public static class Fristen
{
    /// <summary>Alle Bauteile mit Intervall, das Dringendste zuerst. Stillgelegtes entfällt.</summary>
    public static List<Frist> Von(IEnumerable<Datensatz> bauteile, DateOnly heute, Werte werte)
    {
        var l = new List<Frist>();
        foreach (var s in bauteile)
        {
            var raum = RaumVon(s);
            var (geb, ort) = s is Tuer t ? (t.Gebaeude, string.Join(" ↔ ", t.Seiten.Select(x => x.Wand?.Raum?.Nummer))) : s is Ausstattung { Raumeinheit: { } re } ? (re.Gebaeude, $"{re.Kurz} {re.Name}") : (raum?.Gebaeude, $"{raum?.Nummer} {raum?.Bezeichnung}");
            if (s is Entnahmestelle { SpuelintervallTage: { } si } e)
            {
                // Nie gespült gilt aus Hygienegründen als fällig, wie auf der Raumseite
                var n = Berechnung.NaechsteSpuelung(e);
                l.Add(new(s, geb, ort, raum?.Id, Name(s, werte), si, e.LetzteSpuelung, n, null, n is { } f ? Stufe(f, heute) : Friststufe.Ueberfaellig));
            }
            else if (s is IWartbar { WartungsintervallTage: { } wi } w && !(w.Stilllegung <= heute))
            {
                var letzte = w.Wartungen.MaxBy(x => x.Datum); var n = Berechnung.NaechsteWartung(w);
                if (n is null && w.Stilllegung is not null && (letzte is not null || w.InBetriebAb is not null)) continue; // vor der nächsten Wartung stillgelegt
                l.Add(new(s, geb, ort, raum?.Id, Name(s, werte), wi, letzte?.Datum, n, letzte?.Firma, n is { } f ? Stufe(f, heute) : Friststufe.Unbekannt));
            }
        }
        return [.. l.OrderBy(f => f.Stufe).ThenBy(f => f.Faellig ?? DateOnly.MinValue).ThenBy(f => f.Ort, Nummern.Natuerlich).ThenBy(f => f.Bauteil, Nummern.Natuerlich)];
    }

    private static Friststufe Stufe(DateOnly faellig, DateOnly heute) => faellig <= heute ? Friststufe.Ueberfaellig
        : faellig <= heute.AddDays(30) ? Friststufe.Tage30 : faellig <= heute.AddDays(90) ? Friststufe.Tage90 : Friststufe.Spaeter;

    public static Raum? RaumVon(Datensatz s) => s switch
    {
        Ausstattung a => a.Raum, Brandmelder b => b.Raum, Entnahmestelle e => e.Raum, Heizkoerper h => h.Wand?.Raum, _ => null
    };

    /// <summary>Lesbarer Name, zugleich Zuordnung beim Excel-Import.</summary>
    public static string Name(Datensatz? s, Werte w) => s switch
    {
        Ausstattung a => a.Bezeichnung,
        Tuer t => t.Nummer,
        Heizkoerper h => $"{Texte.Art(typeof(Wand))} {h.Wand?.Nummer} {h.Hersteller} {h.Modell}".TrimEnd(),
        Brandmelder b => w.KatalogText("Brandmelder", b.Art),
        Entnahmestelle e => w.KatalogText("Entnahmestelle", e.Art),
        _ => ""
    };

    public static Auswertung Auswertung(IEnumerable<Frist> fristen) => new(Texte.T("Typen_Wartung"),
        [Texte.T("U_Zustand"), Texte.T("B_Faellig"), Texte.T("Typ_Gebaeude"), Texte.T("Typ_Raum"), Texte.T("F_Art"), Texte.T("A_Bauteil"), Texte.T("B_LetzteErledigung"), $"{Texte.T("A_Intervall")} [d]", Texte.T("F_Firma")],
        [.. fristen.Select(f => new object?[] { Texte.Wert(f.Stufe), f.Faellig, f.Gebaeude?.Kurz, f.Ort, Texte.Art(f.Satz.GetType()), f.Bauteil, f.Letzte, f.Intervall, f.Firma })]);
}
