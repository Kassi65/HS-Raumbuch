using HubeSoft.Raumbuch.Fachlogik;
using HubeSoft.Raumbuch.Modell;

namespace HubeSoft.Raumbuch.Tests;

public class EntwicklungTests
{
    private static readonly Gebaeude Haus = new() { Id = 1, Kurz = "A", Name = "Haus" };
    private static readonly Werte Werte = new([]);

    private static Standdaten Stand(decimal preis, params (int Id, string Nummer, int LaengeMm)[] raeume)
    {
        var d = new Projektdaten(new() { Preise = [new() { Id = 1, Bauteilart = Preisart.Wand, Schluessel = "WA M 1", Bezeichnung = "Putz", Kostengruppe = "345", Einheit = Einheit.M2, Einheitspreis = preis }] },
            [.. raeume.Select(x => new Raum { Id = x.Id, Nummer = x.Nummer, Bezeichnung = "Büro", Gebaeude = Haus, Geschoss = new() { Kurz = "EG" }, Waende = [new() { Nummer = "1", LaengeMm = x.LaengeMm, HoeheMm = 3000, Aufbau = "WA M 1" }] })], [], Werte, true);
        return Standdaten.Entpacken(Entwicklung.Erfassen(d, Kostenrechnung.Berechnen(d)).Packen()); // Rundlauf durch das Speicherformat
    }

    [Fact]
    public void Vergleich_NeuEntfallenGeaendert_NummernwechselIstKeinNeuerRaum()
    {
        var (a, b) = (Stand(10, (1, "1", 4000), (2, "2", 4000)), Stand(10, (1, "101", 5000), (3, "3", 2000)));
        var l = Entwicklung.Kosten(a, b, Standsicht.Raum, Werte);
        Assert.Equal([("3 Büro", Entwicklungsart.Neu, 60m), ("2 Büro", Entwicklungsart.Entfallen, -120m), ("101 Büro", Entwicklungsart.Geaendert, 30m)], l.Select(u => (u.Titel, u.Art, u.Differenz)).OrderBy(x => x.Art));
        var kg = Assert.Single(Entwicklung.Kosten(a, b, Standsicht.Kostengruppe, Werte));
        Assert.Equal((240m, 210m), (kg.Vorher, kg.Nachher));
    }

    [Fact]
    public void Preisaenderung_AendertKostenAberKeineMengen()
    {
        var (a, b) = (Stand(10, (1, "1", 4000)), Stand(12, (1, "1", 4000)));
        Assert.Equal(24m, Assert.Single(Entwicklung.Kosten(a, b, Standsicht.Gewerk, Werte)).Differenz);
        Assert.All(Entwicklung.Mengen(a, b, true, Werte), u => Assert.Equal(Entwicklungsart.Gleich, u.Art));
    }

    [Fact]
    public void Leistungsverzeichnis_FasstPositionenJeGewerkZusammen()
    {
        var p = new Preisposition { Id = 1, Bauteilart = Preisart.Wand, Schluessel = "WA M 1", Bezeichnung = "Putz", Kostengruppe = "345", Einheit = Einheit.M2, Einheitspreis = 10, Langtext = "lang" };
        var maler = new Preisposition { Id = 2, Bauteilart = Preisart.Wand, Schluessel = "WA M 1", Bezeichnung = "Anstrich", Kostengruppe = "345", Einheit = Einheit.M2, Einheitspreis = 5, Gewerk = "Maler" };
        Wand W() => new() { Nummer = "1", LaengeMm = 4000, HoeheMm = 3000, Aufbau = "WA M 1" };
        var d = new Projektdaten(new() { Preise = [p, maler] }, [new() { Id = 1, Nummer = "1", Gebaeude = Haus, Waende = [W()] }, new() { Id = 2, Nummer = "2", Gebaeude = Haus, Waende = [W()] }], [], Werte, true);
        var l = Leistungsverzeichnis.Von(Kostenrechnung.Berechnen(d), Werte);
        Assert.Equal(["Maler", Baustelle.Mauerwerk], l.Select(g => g.Gewerk));
        Assert.Equal(new Leistung("02.0010", "Putz", "lang", 24, Einheit.M2, 1, 10), Assert.Single(l[1].Positionen));
    }

    [Fact]
    public void Termine_ZeitraumFortschrittUndVerzug()
    {
        var heute = new DateOnly(2026, 3, 10);
        Raum R(int id, Baustand s, int? von, int? bis) => new() { Id = id, Staende = [new() { Gewerk = "Maler", Stand = s, SollBeginn = von is { } v ? heute.AddDays(v) : null, SollEnde = bis is { } b ? heute.AddDays(b) : null }] };
        var z = Assert.Single(Baustelle.Termine([R(1, Baustand.Abgenommen, -9, -5), R(2, Baustand.Geplant, -4, -1), R(3, Baustand.Geplant, 0, 0), R(4, Baustand.Ausgefuehrt, null, null)], Werte, heute));
        Assert.Equal(new Terminzeile("Maler", heute.AddDays(-9), heute, 4, 2, 1, 1, 1), z); // am letzten Tag noch kein Verzug
    }
}
