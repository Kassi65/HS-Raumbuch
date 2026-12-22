using HubeSoft.Raumbuch.Fachlogik;
using HubeSoft.Raumbuch.Modell;

namespace HubeSoft.Raumbuch.Tests;

public class KostenTests
{
    /// <summary>
    /// Zwei Räume 4 × 5 m, 3 m hoch, mit gemeinsamer Wand (5 m) und einer Tür darin (1,0 × 2,0 m, unter der Abzugsgrenze).
    /// Raum 1 hat zusätzlich eine Außenwand (4 m).
    /// </summary>
    private static Projektdaten Beispiel()
    {
        var geb = new Gebaeude { Id = 1, Kurz = "A", Name = "Haus" }; var eg = new Geschoss { Id = 1, Kurz = "EG", Name = "Erdgeschoss" };
        var t = new Tuer { Id = 1, GebaeudeId = 1, Gebaeude = geb, Nummer = "T1", BreiteMm = 1000, HoeheMm = 2000, Tuertyp = "Normal" };
        Raum R(int id, params Wand[] w) { var r = new Raum { Id = id, Nummer = id.ToString(), Gebaeude = geb, GebaeudeId = 1, Geschoss = eg, Flaeche = 20, HoeheMm = 3000, Waende = [.. w] }; foreach (var x in w) { x.Raum = r; x.RaumId = id; } return r; }
        Wand W(string nr, int l, bool aussen = false) => new() { Nummer = nr, LaengeMm = l, HoeheMm = 3000, Aufbau = "M", Aussenwand = aussen };
        var (a, b, n) = (W("O", 5000), W("W", 5000), W("N", 4000, true));
        foreach (var (w, band) in new[] { (a, false), (b, true) }) { var s = new Tuerseite { Id = band ? 2 : 1, Tuer = t, TuerId = 1, Wand = w, Bandseite = band }; w.Tuerseiten.Add(s); t.Seiten.Add(s); }
        var p = new Projekt
        {
            Mehrwertsteuer = 19, Preisanpassung = 10, Unvorhergesehenes = 5,
            Preise =
            [
                new() { Bauteilart = Preisart.Wand, Schluessel = "m", Bezeichnung = "Kern", Kostengruppe = "341", Einheit = Einheit.M2, Einheitspreis = 100, Zaehlweise = Zaehlweise.GeteiltesBauteil },
                new() { Bauteilart = Preisart.Wand, Schluessel = "M", Bezeichnung = "Putz", Kostengruppe = "345", Einheit = Einheit.M2, Einheitspreis = 20 },
                new() { Bauteilart = Preisart.Wand, Bezeichnung = "allgemein", Kostengruppe = "349", Einheit = Einheit.M2, Einheitspreis = 999 },
                new() { Bauteilart = Preisart.Tuer, Schluessel = "Normal", Bezeichnung = "Blatt", Kostengruppe = "344", Einheit = Einheit.Stueck, Einheitspreis = 400 },
                new() { Bauteilart = Preisart.Tuer, Schluessel = "Normal", Bezeichnung = "Zarge", Kostengruppe = "344", Einheit = Einheit.Stueck, Einheitspreis = 250 }
            ]
        };
        return new(p, [R(1, a, n), R(2, b)], [t], new([]), true);
    }

    [Fact]
    public void Handrechnung_KernUndTuerEinmal_PutzJeSeite()
    {
        var b = Kostenrechnung.Berechnen(Beispiel());
        decimal S(string bez, string kg) => b.Zeilen.Where(z => z.Position.Bezeichnung == bez && z.Kostengruppe == kg).Sum(z => z.Betrag);
        Assert.Equal(1500, S("Kern", "341"));   // gemeinsame Wand 15 m² × 100, je Raum die Hälfte
        Assert.Equal(1200, S("Kern", "331"));   // Außenwand 12 m² × 100, ganz
        Assert.Equal(600, S("Putz", "345"));    // 2 Seiten × 15 m² × 20
        Assert.Equal(240, S("Putz", "336"));    // Außenwand innen 12 m² × 20
        Assert.Equal(400, S("Blatt", "344")); Assert.Equal(250, S("Zarge", "344"));
        Assert.DoesNotContain(b.Zeilen, z => z.Position.Bezeichnung == "allgemein");
        Assert.Equal(new Kostensumme(4190, 419, 230.45m, 4839.45m, 919.50m, 5758.95m), b.Summe);
        Assert.Equal("2", b.Zeilen.First(z => z.Posten.Art == Preisart.Tuer).Posten.Raum!.Nummer); // Bandseite
        // Boden, Decke und Sockel haben keinen Preis und werden genannt statt mit 0 gerechnet
        Assert.Equal([Preisart.Boden, Preisart.Decke, Preisart.Sockel], b.OhnePreis.Select(f => f.Art)); Assert.Equal(40, b.OhnePreis[0].M2);
    }

    [Fact]
    public void AlleGliederungen_HabenDieselbeSumme()
    {
        var d = Beispiel(); var b = Kostenrechnung.Berechnen(d);
        decimal Blaetter(IEnumerable<Kostenknoten> k) => k.Sum(x => x.Zeilen.Sum(z => z.Betrag) + Blaetter(x.Kinder));
        foreach (var g in Enum.GetValues<Gliederung>()) { var baum = Kostenrechnung.Baum(b.Zeilen, g, d.Werte); Assert.Equal(4190, baum.Sum(k => k.Betrag)); Assert.Equal(4190, Blaetter(baum)); }
        Assert.Equal([1440m, 2750m], Kostenrechnung.Baum(b.Zeilen, Gliederung.Kostengruppe, d.Werte).Single().Kinder.Select(k => k.Betrag)); // 330 und 340
        // Dieselben Wandflächen wie im Massenauszug
        Assert.Equal((decimal)Massenauszug.Von(d)[1].Zeilen.Last()[2]!, Mengen.Von(d).Where(m => m.Art == Preisart.Wand).Sum(m => m.M2));
    }

    [Fact]
    public void FehlendeMenge_WirdGenannt()
    {
        var d = Beispiel(); d.Raeume[1].Waende[0].HoeheMm = null;
        var b = Kostenrechnung.Berechnen(d);
        Assert.Equal(2, b.OhneMenge.Count); Assert.All(b.OhneMenge, x => Assert.Equal("2", x.Posten.Raum!.Nummer));
    }

    [Fact]
    public void Rahmen_AusBedarfMalKennwert()
    {
        var p = new Projekt { Mehrwertsteuer = null, Raumtypen = [new() { Id = 1, Name = "Büro", MinFlaeche = 12, Kostenkennwert = 2000 }, new() { Id = 2, Name = "Lager", MinFlaeche = 5 }], Bedarfe = [new() { RaumtypId = 1, Anzahl = 3 }, new() { RaumtypId = 2, Anzahl = 1 }] };
        var r = Kostenrechnung.Rahmen(p);
        Assert.Equal([72000m, null], r.Zeilen.Select(z => z.Betrag)); Assert.Equal(72000, r.Summe.Brutto);
    }

    [Fact]
    public void Abgleich_ErkenntNeuAbweichendGleich()
    {
        Preisposition P(string b, decimal e, int id = 0) => new() { Id = id, Version = id, Bezeichnung = b, Kostengruppe = "345", Einheitspreis = e };
        var v = Preisabgleich.Vergleichen([P("a", 1), P("b", 2), P("c", 3)], [P("A", 1, 5), P("b", 9, 6)]);
        Assert.Equal([Abgleichart.Unveraendert, Abgleichart.Abweichend, Abgleichart.Neu], v.Select(x => x.Art));
        var s = Preisabgleich.Uebernehmen(v, 7).Cast<Preisposition>().ToList();
        Assert.Equal([(6, 2m, 7), (0, 3m, 7)], s.Select(x => (x.Id, x.Einheitspreis, x.ProjektId!.Value)));
    }

    [Fact]
    public void Preis_PruefungPasstZurBauteilart()
    {
        List<string> F(Preisart a, Einheit e, Zaehlweise z = default) => [.. Pruefung.Pruefen(new Preisposition { Bauteilart = a, Einheit = e, Zaehlweise = z, Bezeichnung = "x", Kostengruppe = "345" }).Select(m => m.Feld)];
        Assert.Empty(F(Preisart.Wand, Einheit.M2, Zaehlweise.GeteiltesBauteil));
        Assert.Equal(["Einheit"], F(Preisart.Leuchte, Einheit.M2)); Assert.Equal(["Zaehlweise"], F(Preisart.Tuer, Einheit.Stueck, Zaehlweise.GeteiltesBauteil));
    }
}
