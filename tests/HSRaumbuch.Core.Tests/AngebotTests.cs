using HubeSoft.Raumbuch.Fachlogik;
using HubeSoft.Raumbuch.Modell;

namespace HubeSoft.Raumbuch.Tests;

public class AngebotTests
{
    private static Preisposition P(int id, decimal preis = 10, Einheit e = Einheit.M2) => new() { Id = id, Version = 3, ProjektId = 1, Bezeichnung = "P" + id, Kostengruppe = "345", Einheit = e, Einheitspreis = preis, Langtext = "lang" };
    private static Leistung L(string oz, int id) => new(oz, "P" + id, null, 24, Einheit.M2, id, 10);
    private static Angebot A(params Angebotsposition[] p) => new("Muster", null, [], false, p);

    [Fact]
    public void Abgleich_NenntJedenGrundUndUebernimmtNurEindeutiges()
    {
        List<Leistungsgruppe> lv = [new("a", "A", [L("01.0010", 1), L("01.0020", 2), L("01.0030", 3), L("01.0040", 4), L("01.0050", 5), L("01.0060", 6), L("01.0070", 7), L("01.0080", 8)]), new("b", "B", [L("02.0010", 7), L("02.0020", 1)])];
        var z = Angebotsabgleich.Vergleichen(lv, A(new("01.0010", 12.5m), new("01.0020", 10), new("01.0030", null), new("01.0040", 9, 24, "qm"), new("01.0050", 9, 25), new("01.0060", 9), new("01.0070", 8), new("02.0010", 9), new("02.0020", 12.5m), new("01.0080", 5), new("09.0010", 5)),
            [P(1), P(2), P(3), P(4), P(5), P(7), P(8, e: Einheit.Stueck)]); // Preis 6 ist gelöscht, Preis 8 hat inzwischen eine andere Einheit
        Assert.Equal([Angebotsart.Uebernehmbar, Angebotsart.Unveraendert, Angebotsart.NichtAngeboten, Angebotsart.Uebernehmbar, Angebotsart.Abweichend, Angebotsart.PreisGeloescht, Angebotsart.Widerspruch, Angebotsart.Abweichend, Angebotsart.Widerspruch, Angebotsart.Uebernehmbar, Angebotsart.Unbekannt], z.Select(x => x.Art));
        var s = Angebotsabgleich.Uebernehmen(z, new(2026, 2, 3)).Cast<Preisposition>().ToList();
        Assert.Equal([(1, 3, 12.5m), (4, 3, 9m)], s.Select(x => (x.Id, x.Version, x.Einheitspreis))); // Position 1 steht in zwei Gewerken und wird einmal gespeichert
        Assert.All(s, x => Assert.Equal((new DateOnly(2026, 2, 3), "lang", 1), (x.Preisstand, x.Langtext, x.ProjektId)));
    }

    [Fact]
    public void DoppelteOrdnungszahl_IstEinWiderspruch() =>
        Assert.Equal(Angebotsart.Widerspruch, Angebotsabgleich.Vergleichen([new("a", "A", [L("01.0010", 1)])], A(new("01.0010", 5), new("01.0010", 5)), [P(1)]).Single().Art);

    [Theory, InlineData("0123456789abcdef0123456789abcdef", true), InlineData("{01234567-89AB-CDEF-0123-456789ABCDEF}", true), InlineData("V-4711", false)]
    public void Vergabeschluessel_WirdErkannt(string zurueck, bool soll) => Assert.Equal(soll, Angebotsabgleich.Gehoert(A() with { Kennungen = [zurueck] }, "0123456789abcdef0123456789abcdef"));
    [Fact] public void OhneSchluessel_IstOffen() => Assert.Null(Angebotsabgleich.Gehoert(A(), "x"));

    [Fact]
    public void Leistungsverzeichnis_FiltertGewerkeUndSortiertAuchVielePositionen()
    {
        var preise = Enumerable.Range(1, 1200).Select(i => new Preisposition { Id = i, Bauteilart = Preisart.Boden, Bezeichnung = $"B{i}", Kostengruppe = "350", Einheit = Einheit.M2, Einheitspreis = 1, Gewerk = i <= 1100 ? "Viel" : i <= 1199 ? "Rest" : null }).ToList();
        var d = new Projektdaten(new() { Preise = preise }, [new() { Id = 1, Nummer = "1", Flaeche = 10, Gebaeude = new() { Kurz = "A" } }], [], new([]), true); var b = Kostenrechnung.Berechnen(d);
        var alle = Leistungsverzeichnis.Von(b, d.Werte); var oz = alle.SelectMany(g => g.Positionen).Select(p => p.Oz).ToList();
        Assert.Equal(1200, oz.Distinct().Count()); Assert.Equal(oz.Order(StringComparer.Ordinal), oz); Assert.Single(oz.Select(x => x.Length).Distinct());
        var rest = Assert.Single(Leistungsverzeichnis.Von(b, d.Werte, ["Rest"])); Assert.Equal(("Rest", 99, "01.0010"), (rest.Gewerk, rest.Positionen.Count, rest.Positionen[0].Oz));
        Assert.Empty(Leistungsverzeichnis.Von(b, d.Werte, []));
    }
}
