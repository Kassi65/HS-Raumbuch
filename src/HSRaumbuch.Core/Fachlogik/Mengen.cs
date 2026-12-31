using HubeSoft.Raumbuch.Modell;

namespace HubeSoft.Raumbuch.Fachlogik;

/// <summary>Ein bepreisbares Bauteil mit seinen Mengen. null = Menge aus den Raumdaten nicht bestimmbar.</summary>
public sealed record Mengenposten(Preisart Art, string? Schluessel, Raum? Raum, Gebaeude? Gebaeude, string Bauteil, bool Aussen, decimal? M2 = null, decimal? M = null, int? Stueck = null, Raumeinheit? Raumeinheit = null)
{
    /// <summary>Raumnummer oder Kurzzeichen der Raumeinheit.</summary>
    public string? Ort => Raum?.Nummer ?? Raumeinheit?.Kurz;
    public decimal? Menge(Einheit e) => e switch { Einheit.M2 => M2, Einheit.M => M, _ => Stueck };
}

/// <summary>
/// Mengen aller Bauteile, einmal je Vorkommen im Raumbuch. Flächen und Längen kommen aus <see cref="Berechnung"/>,
/// also aus derselben Rechnung wie der Massenauszug.
/// </summary>
public static class Mengen
{
    /// <summary>Einheiten, in denen eine Bauteilart gemessen werden kann.</summary>
    public static Einheit[] Einheiten(Preisart a) => a switch
    {
        Preisart.Wand => [Einheit.M2, Einheit.M],
        Preisart.Boden or Preisart.Decke or Preisart.Raumflaeche => [Einheit.M2],
        Preisart.Sockel => [Einheit.M],
        Preisart.Fenster or Preisart.Tuer or Preisart.Sonnenschutz => [Einheit.Stueck, Einheit.M2],
        Preisart.Entwaesserung => [Einheit.Stueck, Einheit.M],
        _ => [Einheit.Stueck]
    };

    /// <summary>Katalog, aus dem der Schlüssel einer Preisposition stammt; null = freier Text (z. B. Heizkörpermodell).</summary>
    public static string? Katalog(Preisart a) => a switch
    {
        Preisart.Wand => "Wandaufbau", Preisart.Boden => "Bodenaufbau", Preisart.Decke => "Deckenaufbau", Preisart.Tuer => "Tuertyp", Preisart.Sanitaerobjekt => "Sanitaerobjekt",
        Preisart.Medienanschluss => "Medium", Preisart.Leuchte => "Leuchtentyp", Preisart.Elektroanschluss => "Elektroanschluss", Preisart.Datenanschluss => "Datenanschluss",
        Preisart.Brandmelder => "Brandmelder", Preisart.Entwaesserung => "Entwaesserung", Preisart.Entnahmestelle => "Entnahmestelle", Preisart.Raumflaeche => "Nutzungsart", Preisart.Sonnenschutz => "Sonnenschutz", _ => null
    };

    public static IEnumerable<Mengenposten> Von(Projektdaten d)
    {
        foreach (var r in d.Raeume)
        {
            Mengenposten P(Preisart a, string? s, string bauteil, decimal? m2 = null, decimal? m = null, int? stueck = null, bool aussen = false) =>
                new(a, string.IsNullOrWhiteSpace(s) ? null : s.Trim(), r, r.Gebaeude, bauteil, aussen, m2, m, stueck);
            string Kat(string art, string s) => d.Werte.KatalogText(art, s);

            yield return P(Preisart.Raumflaeche, r.Nutzungsart, Texte.T("F_Flaeche"), r.Flaeche);
            yield return P(Preisart.Boden, r.Bodenaufbau, Texte.T("F_Bodenaufbau"), r.Flaeche);
            yield return P(Preisart.Decke, r.Deckenaufbau, Texte.T("F_Deckenaufbau"), r.Flaeche);
            yield return P(Preisart.Sockel, null, Texte.T("B_UmfangNetto"), m: r.Waende.Any(w => w.LaengeMm > 0) ? Berechnung.UmfangNetto(r, d.Abzug) : null);
            if (r.ZuluftAuslassAnzahl > 0) yield return P(Preisart.ZuluftAuslass, r.ZuluftAuslass, Texte.T("F_ZuluftAuslass"), stueck: r.ZuluftAuslassAnzahl);
            if (r.AbluftAuslassAnzahl > 0) yield return P(Preisart.AbluftAuslass, r.AbluftAuslass, Texte.T("F_AbluftAuslass"), stueck: r.AbluftAuslassAnzahl);
            foreach (var w in r.Waende)
            {
                yield return P(Preisart.Wand, w.Aufbau, $"{Texte.Art(typeof(Wand))} {w.Nummer}", Berechnung.WandflaecheNetto(w, d.Abzug), w.LaengeMm / 1000m, aussen: w.Aussenwand);
                foreach (var f in w.Fenster) yield return P(Preisart.Fenster, f.Fensterart, $"{Texte.Art(typeof(Fenster))} {f.Nummer}", Berechnung.Fensterflaeche(f), stueck: 1, aussen: w.Aussenwand);
                foreach (var f in w.Fenster) if (f.Sonnenschutz is not null) yield return P(Preisart.Sonnenschutz, f.Sonnenschutz, $"{Texte.T("F_Sonnenschutz")} {f.Nummer}", Berechnung.Fensterflaeche(f), stueck: 1, aussen: w.Aussenwand);
                foreach (var h in w.Heizkoerper) yield return P(Preisart.Heizkoerper, h.Modell, Fristen.Name(h, d.Werte), stueck: 1);
                foreach (var x in w.Sanitaerobjekte) yield return P(Preisart.Sanitaerobjekt, x.Art, Kat("Sanitaerobjekt", x.Art), stueck: x.Anzahl);
                foreach (var x in w.Medienanschluesse) yield return P(Preisart.Medienanschluss, x.Art, Kat("Medium", x.Art), stueck: x.Anzahl);
            }
            foreach (var x in r.Leuchten) yield return P(Preisart.Leuchte, x.Art, Kat("Leuchtentyp", x.Art), stueck: x.Anzahl);
            foreach (var x in r.Elektroanschluesse) yield return P(Preisart.Elektroanschluss, x.Art, Kat("Elektroanschluss", x.Art), stueck: x.Anzahl);
            foreach (var x in r.Datenanschluesse) yield return P(Preisart.Datenanschluss, x.Art, Kat("Datenanschluss", x.Art), stueck: x.Anzahl);
            foreach (var x in r.Brandmelder) yield return P(Preisart.Brandmelder, x.Art, Kat("Brandmelder", x.Art), stueck: x.Anzahl);
            foreach (var x in r.Entwaesserungen) yield return P(Preisart.Entwaesserung, x.Art, Kat("Entwaesserung", x.Art), m: x.LaengeMm / 1000m * x.Anzahl, stueck: x.Anzahl);
            foreach (var x in r.Entnahmestellen) yield return P(Preisart.Entnahmestelle, x.Art, Kat("Entnahmestelle", x.Art), stueck: x.Anzahl);
            foreach (var x in r.Ausstattungen) yield return P(Preisart.Ausstattung, x.Bezeichnung, x.Bezeichnung, stueck: x.Anzahl);
        }
        // Gemeinsame Ausstattung einmal je Einheit, gleich wie viele Räume dazugehören
        foreach (var e in d.Einheiten)
            foreach (var x in e.Ausstattungen) yield return new(Preisart.Ausstattung, x.Bezeichnung.Trim(), null, e.Gebaeude, x.Bezeichnung, false, Stueck: x.Anzahl, Raumeinheit: e);
        // Türen einmal je Tür, nicht je Türseite. Zugeordnet werden sie dem Raum auf der Bandseite.
        var raeume = d.Raeume.ToDictionary(r => r.Id);
        foreach (var t in d.Tueren)
        {
            var seite = t.Seiten.OrderByDescending(s => s.Bandseite == true).ThenBy(s => s.Id).FirstOrDefault(s => s.Wand is not null);
            yield return new(Preisart.Tuer, t.Tuertyp, seite is null ? null : raeume.GetValueOrDefault(seite.Wand!.RaumId) ?? seite.Wand.Raum, t.Gebaeude, $"{Texte.Art(typeof(Tuer))} {t.Nummer}",
                t.Seiten.Any(s => s.Wand?.Aussenwand == true), Berechnung.FlaecheM2(t.BreiteMm, t.HoeheMm), null, 1);
        }
    }
}
