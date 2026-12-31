using HubeSoft.Raumbuch.Modell;

namespace HubeSoft.Raumbuch.Fachlogik;

/// <summary>Eine Position an einem Bauteil. Beträge sind auf Cent gerundet, damit alle Summen übereinstimmen.</summary>
public sealed record Kostenzeile(Preisposition Position, string Kostengruppe, Mengenposten Posten, decimal Menge)
{
    public decimal Betrag { get; } = Math.Round(Menge * Position.Einheitspreis, 2, MidpointRounding.AwayFromZero);
    public string? Gewerk => Position.Gewerk ?? Leistungsverzeichnis.Gewerk(Posten.Art, Posten.Schluessel);
}

public sealed record FehlenderPreis(Preisart Art, string? Schluessel, int Bauteile, decimal? M2, decimal? M, int? Stueck);

/// <summary>Zuschläge des Projekts auf die Summe der Einzelkosten.</summary>
public sealed record Kostensumme(decimal Einzelkosten, decimal Anpassung, decimal Unvorhergesehenes, decimal Netto, decimal Mehrwertsteuer, decimal Brutto)
{
    public static Kostensumme Von(decimal einzel, Projekt p)
    {
        static decimal Anteil(decimal von, decimal? prozent) => Math.Round(von * (prozent ?? 0) / 100m, 2, MidpointRounding.AwayFromZero);
        var a = Anteil(einzel, p.Preisanpassung); var u = Anteil(einzel + a, p.Unvorhergesehenes); var n = einzel + a + u; var m = Anteil(n, p.Mehrwertsteuer);
        return new(einzel, a, u, n, m, n + m);
    }
}

public sealed record Kostenberechnung(IReadOnlyList<Kostenzeile> Zeilen, IReadOnlyList<FehlenderPreis> OhnePreis, IReadOnlyList<(Preisposition Position, Mengenposten Posten)> OhneMenge, Kostensumme Summe);

/// <summary>Betrag null = Kennwert oder Sollfläche fehlt.</summary>
public sealed record Rahmenzeile(Bedarfszeile Bedarf, decimal? Kennwert, decimal? Betrag);
public sealed record Kostenrahmen(IReadOnlyList<Rahmenzeile> Zeilen, Kostensumme Summe);

public enum Gliederung { Kostengruppe, Gebaeude, Geschoss, Raum }

public sealed record Kostenknoten(string Schluessel, string Titel, decimal Betrag, IReadOnlyList<Kostenknoten> Kinder, IReadOnlyList<Kostenzeile> Zeilen);

public static class Kostenrechnung
{
    /// <summary>Kostenberechnung: Mengen aus dem Raumbuch mal Einheitspreise des Projekts.</summary>
    public static Kostenberechnung Berechnen(Projektdaten d)
    {
        static string K(string? s) => (s ?? "").Trim().ToUpperInvariant();
        var preise = d.Projekt.Preise.ToLookup(p => (p.Bauteilart, K(p.Schluessel)));
        var (zeilen, ohnePreis, ohneMenge) = (new List<Kostenzeile>(), new List<Mengenposten>(), new List<(Preisposition, Mengenposten)>());
        foreach (var m in Mengen.Von(d))
        {
            var passend = m.Schluessel is not null ? preise[(m.Art, K(m.Schluessel))].ToList() : [];
            if (passend.Count == 0) passend = [.. preise[(m.Art, "")]]; // allgemeine Positionen nur, wenn der Schlüssel keine eigenen hat
            if (passend.Count == 0) { if (m.Art != Preisart.Raumflaeche) ohnePreis.Add(m); continue; } // Raumfläche ist ein freiwilliger Pauschalansatz
            foreach (var p in passend)
                if (m.Menge(p.Einheit) is { } menge)
                    zeilen.Add(new(p, Gruppe(p.Kostengruppe, m), m, m.Art == Preisart.Wand && p.Zaehlweise == Zaehlweise.GeteiltesBauteil && !m.Aussen ? menge / 2 : menge));
                else ohneMenge.Add((p, m));
        }
        var fehlend = ohnePreis.GroupBy(m => (m.Art, Schluessel: K(m.Schluessel))).OrderBy(g => g.Key.Art).ThenBy(g => g.Key.Schluessel, Nummern.Natuerlich)
            .Select(g => new FehlenderPreis(g.Key.Art, g.First().Schluessel, g.Count(), Summe(g.Select(m => m.M2)), Summe(g.Select(m => m.M)), g.Any(m => m.Stueck is not null) ? g.Sum(m => m.Stueck ?? 0) : null)).ToList();
        return new(zeilen, fehlend, ohneMenge, Kostensumme.Von(zeilen.Sum(z => z.Betrag), d.Projekt));
        static decimal? Summe(IEnumerable<decimal?> w) { var l = w.OfType<decimal>().ToList(); return l.Count > 0 ? l.Sum() : null; }
    }

    /// <summary>Kostenrahmen: Sollflächen des Bedarfsprogramms mal Kennwert des Raumtyps. Wird nie mit der Kostenberechnung addiert.</summary>
    public static Kostenrahmen Rahmen(Projekt p)
    {
        var l = Bedarfsrechnung.Von(p).Where(z => z.SollAnzahl > 0).Select(z => new Rahmenzeile(z, z.Typ?.Kostenkennwert,
            z.SollFlaeche * z.Typ?.Kostenkennwert is { } b ? Math.Round(b, 2, MidpointRounding.AwayFromZero) : null)).ToList();
        return new(l, Kostensumme.Von(l.Sum(z => z.Betrag ?? 0), p));
    }

    /// <summary>
    /// Wand- und Türpreise tragen eine Kostengruppe; an Außenwänden gilt die entsprechende der Gruppe 330, an Innenwänden die der Gruppe 340.
    /// So genügt eine Position „Putz“ für beide Seiten des Gebäudes.
    /// </summary>
    internal static string Gruppe(string kg, Mengenposten m) => m.Art is not (Preisart.Wand or Preisart.Tuer) ? kg : m.Aussen
        ? kg switch { "340" => "330", "341" => "331", "342" => "332", "343" => "333", "344" => "334", "345" => "336", "346" => "337", "347" => "338", "349" => "339", _ => kg }
        : kg switch { "330" => "340", "331" => "341", "332" => "342", "333" => "343", "334" => "344", "335" or "336" => "345", "337" => "346", "338" => "347", "339" => "349", _ => kg };

    /// <summary>Summen als aufklappbarer Baum; die Blätter tragen die Einzelmengen.</summary>
    public static List<Kostenknoten> Baum(IEnumerable<Kostenzeile> zeilen, Gliederung g, Werte werte)
    {
        IEnumerable<string> Kg(string k, int stufen) => new[] { k[..1] + "00", k.Length > 1 ? k[..2] + "0" : k, k }.Take(stufen).Distinct();
        (string Schluessel, string Titel)[] Pfad(Kostenzeile z)
        {
            var geb = z.Posten.Gebaeude; var ge = z.Posten.Raum?.Geschoss; var r = z.Posten.Raum;
            var ohne = Texte.T("A_OhneRaum"); var ohneGeschoss = Texte.T("A_OhneGeschoss");
            var (a, b, c) = (($"g{geb?.Kurz}", $"{geb?.Kurz} {geb?.Name}"), (ge is null ? "~" : $"{ge.HoehenlageMm + 1000000:D8}{ge.Kurz}", ge is null ? ohneGeschoss : $"{ge.Kurz} {ge.Name}"), (r is null ? "~" : r.Nummer, r is null ? ohne : $"{r.Nummer} {r.Bezeichnung}"));
            return g switch
            {
                Gliederung.Gebaeude => [a, .. Kg(z.Kostengruppe, 2).Select(k => (k, werte.KatalogText("Kostengruppe", k)))],
                Gliederung.Geschoss => [a, b, .. Kg(z.Kostengruppe, 2).Skip(1).Select(k => (k, werte.KatalogText("Kostengruppe", k)))],
                Gliederung.Raum when z.Posten.Raumeinheit is { } e => [a, ("~" + e.Kurz, $"{e.Kurz} {e.Name}")],
                Gliederung.Raum => [a, b, c],
                _ => [.. Kg(z.Kostengruppe, 3).Select(k => (k, werte.KatalogText("Kostengruppe", k)))]
            };
        }
        List<Kostenknoten> Bauen(List<((string Schluessel, string Titel)[] Pfad, Kostenzeile Zeile)> l, int stufe, string davor) =>
            [.. l.GroupBy(x => x.Pfad[stufe].Schluessel).OrderBy(x => x.Key, Nummern.Natuerlich).Select(x =>
            {
                var s = davor + "/" + x.Key;
                return new Kostenknoten(s, x.First().Pfad[stufe].Titel, x.Sum(y => y.Zeile.Betrag), Bauen([.. x.Where(y => y.Pfad.Length > stufe + 1)], stufe + 1, s), [.. x.Where(y => y.Pfad.Length == stufe + 1).Select(y => y.Zeile)]);
            })];
        return Bauen([.. zeilen.Select(z => (Pfad(z), z))], 0, "");
    }

    // ---------- Ausgabe ----------

    private static string T(string s) => Texte.T(s);

    public static Auswertung Zusammenfassung(string titel, Kostensumme s, Projekt p) => new(titel, [T("U_Kosten"), T("A_Betrag") + " [€]"],
    [
        [T("A_Einzelkosten"), s.Einzelkosten], [$"{T("F_Preisanpassung")} {p.Preisanpassung ?? 0:0.##} %", s.Anpassung], [$"{T("F_Unvorhergesehenes")} {p.Unvorhergesehenes ?? 0:0.##} %", s.Unvorhergesehenes],
        [T("A_Netto"), s.Netto], [$"{T("F_Mehrwertsteuer")} {p.Mehrwertsteuer ?? 0:0.##} %", s.Mehrwertsteuer], [T("A_Brutto"), s.Brutto]
    ]);

    public static Auswertung Gegliedert(Kostenberechnung b, Gliederung g, Werte w)
    {
        var l = new List<object?[]>();
        void Dazu(IEnumerable<Kostenknoten> knoten, int stufe) { foreach (var k in knoten) { l.Add([new string('\u2003', stufe) + k.Titel, k.Betrag]); Dazu(k.Kinder, stufe + 1); } }
        Dazu(Baum(b.Zeilen, g, w), 0);
        l.Add([T("A_Summe"), b.Summe.Einzelkosten]);
        return new($"{T("A_KostenJe")} {Texte.Wert(g)}", [Texte.Wert(g), T("A_Betrag") + " [€]"], l);
    }

    public static Auswertung Einzelmengen(Kostenberechnung b, Werte w) => new(T("A_Einzelmengen"),
        [T("F_Kostengruppe"), T("Typ_Gebaeude"), T("Typ_Geschoss"), T("Typ_Raum"), T("A_Bauteil"), T("F_Bezeichnung"), T("A_Menge"), T("F_Einheit"), T("F_Einheitspreis") + " [€]", T("A_Betrag") + " [€]"],
        [.. b.Zeilen.OrderBy(z => z.Kostengruppe, StringComparer.Ordinal).Select(z => new object?[] { w.KatalogText("Kostengruppe", z.Kostengruppe), z.Posten.Gebaeude?.Kurz, z.Posten.Raum?.Geschoss?.Kurz, z.Posten.Ort, z.Posten.Bauteil, z.Position.Bezeichnung, z.Menge, Texte.Wert(z.Position.Einheit), z.Position.Einheitspreis, z.Betrag })]);

    public static Auswertung OhnePreis(Kostenberechnung b, Werte w) => new(T("A_OhnePreis"), [T("F_Bauteilart"), T("F_Preisposition_Schluessel"), T("A_AnzahlBauteile"), "m²", "m", T("E_Einheit_Stueck")],
        [.. b.OhnePreis.Select(f => new object?[] { Texte.Wert(f.Art), Bezeichnung(f.Art, f.Schluessel, w), f.Bauteile, f.M2, f.M, f.Stueck })]);

    public static Auswertung OhneMenge(Kostenberechnung b) => new(T("A_OhneMenge"), [T("Typ_Raum"), T("A_Bauteil"), T("F_Bezeichnung"), T("F_Einheit")],
        [.. b.OhneMenge.Select(x => new object?[] { x.Posten.Ort, x.Posten.Bauteil, x.Position.Bezeichnung, Texte.Wert(x.Position.Einheit) })]);

    public static Auswertung RahmenJeTyp(Kostenrahmen r) => new(T("A_Kostenrahmen"), [T("Typ_Raumtyp"), T("Typ_Gebaeude"), T("F_Anzahl"), T("A_Soll") + " [m²]", T("F_Kostenkennwert") + " [€/m²]", T("A_Betrag") + " [€]"],
        [.. r.Zeilen.Select(z => new object?[] { z.Bedarf.Typ?.Name, z.Bedarf.Gebaeude?.Kurz, z.Bedarf.SollAnzahl, z.Bedarf.SollFlaeche, z.Kennwert, z.Betrag })]);

    public static string Bezeichnung(Preisart a, string? schluessel, Werte w) => schluessel is null ? "–" : Mengen.Katalog(a) is { } k && w.KatalogText(k, schluessel) is var t && t != schluessel ? $"{schluessel} – {t}" : schluessel;

    /// <summary>Kostenberechnung und Kostenrahmen als getrennte Blätter bzw. Abschnitte.</summary>
    public static List<Auswertung> Auswertungen(Projektdaten d, bool einzeln)
    {
        var b = Berechnen(d); var r = Rahmen(d.Projekt); var l = new List<Auswertung> { Zusammenfassung(T("A_Kostenberechnung"), b.Summe, d.Projekt), Gegliedert(b, Gliederung.Kostengruppe, d.Werte), Gegliedert(b, Gliederung.Geschoss, d.Werte) };
        if (einzeln) { l.Add(Gegliedert(b, Gliederung.Raum, d.Werte)); l.Add(Einzelmengen(b, d.Werte)); }
        l.Add(OhnePreis(b, d.Werte)); l.Add(OhneMenge(b));
        if (r.Zeilen.Count > 0) { l.Add(RahmenJeTyp(r)); l.Add(Zusammenfassung(T("A_KostenrahmenSumme"), r.Summe, d.Projekt)); }
        return l;
    }
}

public enum Abgleichart { Neu, Abweichend, Unveraendert }
public sealed record Preisvergleich(Preisposition Quelle, Preisposition? Ziel, Abgleichart Art);

/// <summary>Überträgt Preise zwischen zentraler Liste und Projekt. Gleich ist, was in Bauteilart, Schlüssel und Bezeichnung übereinstimmt.</summary>
public static class Preisabgleich
{
    private static (Preisart, string, string) K(Preisposition p) => (p.Bauteilart, (p.Schluessel ?? "").ToUpperInvariant(), p.Bezeichnung.ToUpperInvariant());

    public static List<Preisvergleich> Vergleichen(IEnumerable<Preisposition> quelle, IEnumerable<Preisposition> ziel)
    {
        var da = ziel.GroupBy(K).ToDictionary(g => g.Key, g => g.First());
        return [.. quelle.Select(q => new Preisvergleich(q, da.GetValueOrDefault(K(q)) is { } z ? z : null,
            da.GetValueOrDefault(K(q)) is not { } a ? Abgleichart.Neu : Feld.Von<Preisposition>().All(f => Equals(f.Lesen(q), f.Lesen(a)) || f.Name is nameof(Preisposition.Schluessel) or nameof(Preisposition.Bezeichnung)) ? Abgleichart.Unveraendert : Abgleichart.Abweichend))];
    }

    /// <summary>Speicherbare Sätze für das Ziel (projektId null = zentrale Liste).</summary>
    public static List<Datensatz> Uebernehmen(IEnumerable<Preisvergleich> auswahl, int? projektId) => [.. auswahl.Where(v => v.Art != Abgleichart.Unveraendert).Select(v =>
    {
        var n = new Preisposition { ProjektId = projektId, Id = v.Ziel?.Id ?? 0, Version = v.Ziel?.Version ?? 0 };
        foreach (var f in Feld.Von<Preisposition>()) f.Schreiben(n, f.Lesen(v.Quelle));
        return (Datensatz)n;
    })];
}
