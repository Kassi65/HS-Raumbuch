using System.Globalization;
using HubeSoft.Raumbuch.Fachlogik;
using HubeSoft.Raumbuch.Modell;

namespace HubeSoft.Raumbuch.Tests;

public class RaumeinheitenTests
{
    public RaumeinheitenTests() => CultureInfo.CurrentUICulture = CultureInfo.CurrentCulture = new("de-DE");

    /// <summary>TH-01 über UG, EG und drei Obergeschosse, je 3,20 m; das Dach (Geschoss 6) gehört nicht dazu.</summary>
    private static (Projekt P, Gebaeude G, Raumeinheit E) Haus()
    {
        var g = new Gebaeude { Id = 1, Kurz = "A", Name = "Haus" }; var e = new Raumeinheit { Id = 7, GebaeudeId = 1, Gebaeude = g, Kurz = "TH-01", Name = "Treppenhaus" }; g.Raumeinheiten.Add(e);
        string[] kurz = ["UG", "EG", "1OG", "2OG", "3OG", "DG"];
        for (var i = 0; i < 6; i++) g.Geschosse.Add(new() { Id = i + 1, GebaeudeId = 1, Kurz = kurz[i], Name = kurz[i], HoehenlageMm = (i - 1) * 3200 });
        g.Geschosse.Reverse(); // die Reihenfolge darf nicht von der Eingabe abhängen
        g.Raeume.AddRange(Raumeinheiten.Erzeugen(e, g.Geschosse.Where(x => x.Kurz != "DG").Select(x => (x, Raumeinheiten.Nummer(e, x)))));
        for (var i = 0; i < 5; i++) { var r = g.Raeume[i]; (r.Id, r.Gebaeude, r.Geschoss, r.HoeheMm, r.Flaeche) = (i + 1, g, g.Geschosse.First(x => x.Id == r.GeschossId), 2900, 15); }
        return (new Projekt { Gebaeude = [g] }, g, e);
    }
    private static Raum R(Gebaeude g, string geschoss) => g.Raeume.Single(r => r.Geschoss!.Kurz == geschoss);

    [Fact]
    public void Masse_UeberFuenfGeschosse()
    {
        var (p, g, e) = Haus(); var m = Raumeinheiten.Masse(p, e);
        Assert.Equal(["TH-01-UG", "TH-01-EG", "TH-01-1OG", "TH-01-2OG", "TH-01-3OG"], m.Raeume.Select(r => r.Nummer));
        Assert.All(m.Raeume, r => Assert.Equal((7, "Treppenhaus", "Treppe", Flaechenart.VF), (r.RaumeinheitId, r.Bezeichnung, r.Nutzungsart, r.Flaechenart)));
        Assert.Equal(("UG – 3OG", 4 * 3200 + 2900, 75m, 0, 0), (m.VonBis, m.HoeheMm!.Value, m.Flaeche!.Value, m.OhneFlaeche, m.Fehlend.Count));

        // Zwischengeschosse dürfen ohne Höhe sein, das oberste nicht
        R(g, "EG").HoeheMm = null; Assert.Equal(15700, Raumeinheiten.Masse(p, e).HoeheMm);
        R(g, "3OG").HoeheMm = null; Assert.Null(Raumeinheiten.Masse(p, e).HoeheMm);
        R(g, "3OG").HoeheMm = 2900; R(g, "UG").HoeheMm = 17000; Assert.Equal(17000, Raumeinheiten.Masse(p, e).HoeheMm); // ein hoher Raum ragt über die übrigen hinaus
        g.Geschosse.Single(x => x.Kurz == "1OG").HoehenlageMm = 0; Assert.Null(Raumeinheiten.Masse(p, e).HoeheMm); // zwei Geschosse auf gleicher Höhe: nicht gepflegt
    }

    [Fact]
    public void Masse_LueckeUndFehlendeAngaben()
    {
        var (p, g, e) = Haus(); g.Raeume.Remove(R(g, "1OG")); R(g, "EG").Flaeche = null;
        var m = Raumeinheiten.Masse(p, e); Assert.Equal(["1OG"], m.Fehlend.Select(x => x.Kurz)); Assert.Equal((45m, 1), (m.Flaeche!.Value, m.OhneFlaeche));
        g.Raeume.Clear(); m = Raumeinheiten.Masse(p, e); Assert.Equal(("", (int?)null, (decimal?)null, 0), (m.VonBis, m.HoeheMm, m.Flaeche, m.Fehlend.Count));
    }

    [Fact]
    public void Soll_RangfolgeRaumVorEinheitVorBedarfVorRaumtyp()
    {
        var (p, g, e) = Haus(); var r = R(g, "EG");
        p.Raumtypen.Add(new() { Id = 3, Name = "Treppe", MinFlaeche = 10, MinHoeheMm = 2400, MinBeleuchtung = 50, SollBrandschutz = "F 30", MussBarrierefrei = true });
        p.Bedarfe.Add(new() { RaumtypId = 3, SollFlaeche = 14 }); r.RaumtypId = 3;
        (Sollherkunft, object)? S(string feld) => SollIst.Vergleichen(r, p).FirstOrDefault(z => z.Feld == feld) is { } z ? (z.Herkunft, z.Soll) : null;
        Assert.Equal((Sollherkunft.Raumtyp, "F 30"), S("SollBrandschutz"));
        (e.SollBrandschutz, e.MinBeleuchtung, e.MussBarrierefrei) = ("F 90", 100, false);
        Assert.Equal((Sollherkunft.Raumeinheit, "F 90"), S("SollBrandschutz")); Assert.Equal((Sollherkunft.Raumeinheit, 100), S("MinBeleuchtung")); Assert.Null(S("MussBarrierefrei")); // ausdrücklich nicht gefordert
        Assert.Equal((Sollherkunft.Bedarf, 14m), S("MinFlaeche")); Assert.Equal((Sollherkunft.Raumtyp, 2400), S("MinHoeheMm"));
        r.SollBrandschutz = "F 60"; Assert.Equal((Sollherkunft.Raum, "F 60"), S("SollBrandschutz"));
        r.SollBrandschutz = "keine"; Assert.Null(S("SollBrandschutz"));
        // Andere Räume derselben Einheit ohne Raumtyp erben ebenso
        Assert.Equal([Sollherkunft.Raumeinheit], SollIst.Vergleichen(R(g, "UG"), p).Select(z => z.Herkunft).Distinct());
    }

    [Fact]
    public void Brandschutz_WirdNurAufGleichheitVerglichen()
    {
        var (p, g, e) = Haus(); e.SollBrandschutz = "F 90"; var r = R(g, "EG"); Erfuellung Z() => Assert.Single(SollIst.Vergleichen(r, p)).Zustand;
        Assert.Equal(Erfuellung.Offen, Z()); r.Brandschutz = "F 90"; Assert.Equal(Erfuellung.Erfuellt, Z()); r.Brandschutz = "F 30"; Assert.Equal(Erfuellung.Abweichung, Z());
    }

    [Fact]
    public void Rauchableitung_GiltFuerDieGanzeEinheit()
    {
        var e = new Raumeinheit(); string Stand() => string.Join(" ", SollIst.Vergleichen(e).Select(z => z.Zustand)); Assert.Equal("", Stand());
        (e.SollRauchableitung, e.MinRauchquerschnitt) = ("Maschinell", 1m); Assert.Equal("Offen Offen", Stand());
        (e.Rauchableitung, e.Rauchquerschnitt) = ("Fenster", 1m); Assert.Equal("Abweichung Erfuellt", Stand());
        e.SollRauchableitung = "keine"; Assert.Equal("Erfuellt", Stand());
    }

    [Fact]
    public void EigenesMerkmal_SollDerEinheitGehtVor()
    {
        var (p, g, e) = Haus(); p.Merkmale.Add(new() { Name = "Last", Kennung = "Last", Art = Merkmalart.Zahl, Vergleich = Merkmalvergleich.Mindestens }); p.Raumtypen.Add(new() { Id = 3 }); var r = R(g, "EG"); r.RaumtypId = 3;
        Eigenmerkmale.Schreiben(p.Raumtypen[0], "Last", 3m); Eigenmerkmale.Schreiben(r, "Last", 4m); Assert.Equal(Erfuellung.Erfuellt, SollIst.Vergleichen(r, p).Single().Zustand);
        Eigenmerkmale.Schreiben(e, "Last", 5m); var z = SollIst.Vergleichen(r, p).Single(); Assert.Equal((Sollherkunft.Raumeinheit, Erfuellung.Abweichung, "Last mindestens"), (z.Herkunft, z.Zustand, z.Titel));
    }

    [Fact]
    public void GemeinsameAusstattung_ZaehltEinmalInKostenUndFristen()
    {
        var (p, g, e) = Haus(); var a = new Ausstattung { Id = 1, RaumeinheitId = 7, Raumeinheit = e, Bezeichnung = "Rauchabzug", Anzahl = 2, WartungsintervallTage = 365 }; e.Ausstattungen.Add(a);
        p.Preise.Add(new() { Bauteilart = Preisart.Ausstattung, Schluessel = "Rauchabzug", Bezeichnung = "RWA", Kostengruppe = "456", Einheitspreis = 1000, Einheit = Einheit.Stueck });
        var d = new Projektdaten(p, g.Raeume, [], new([]), true); var b = Kostenrechnung.Berechnen(d);
        Assert.Equal(2000, b.Summe.Einzelkosten);
        Assert.Equal("ohne Geschoss", Assert.Single(Kostenrechnung.Baum(b.Zeilen, Gliederung.Geschoss, d.Werte)[0].Kinder).Titel);
        Assert.Equal("TH-01 Treppenhaus", Assert.Single(Kostenrechnung.Baum(b.Zeilen, Gliederung.Raum, d.Werte)[0].Kinder).Titel);
        Assert.Empty(Kostenrechnung.Berechnen(d with { Einheiten = [] }).Zeilen); // Auswahl einzelner Räume

        var stand = Entwicklung.Erfassen(d, b); e.Name = "Treppenhaus Nord"; var neu = Entwicklung.Erfassen(d, Kostenrechnung.Berechnen(d));
        var u = Assert.Single(Entwicklung.Kosten(stand, Standdaten.Entpacken(neu.Packen()), Standsicht.Raum, d.Werte)); Assert.Equal(("TH-01 Treppenhaus Nord", 0m), (u.Titel, u.Differenz)); // umbenannt ist nicht neu
        Assert.Equal("A TH-01 Treppenhaus Nord", Entwicklung.Mengen(stand, neu, true, d.Werte).Single(x => x.Titel.Contains("Rauchabzug")).Ort);

        var f = Assert.Single(Fristen.Von([a], new(2026, 1, 1), d.Werte)); Assert.Equal(("A", "TH-01 Treppenhaus Nord", (int?)null), (f.Gebaeude!.Kurz, f.Ort, f.RaumId));
        Assert.Contains(a, Kennzeichnung.Alle(d)); Assert.Contains(e, Kennzeichnung.Alle(d));
    }

    [Theory, InlineData(null, null, false), InlineData(1, null, true), InlineData(null, 1, true), InlineData(1, 1, false), InlineData(0, 1, true)]
    public void Ausstattung_GehoertZuGenauEinem(int? raum, int? einheit, bool gueltig) => Assert.Equal(gueltig, Pruefung.Pruefen(new Ausstattung { Bezeichnung = "x", RaumId = raum, RaumeinheitId = einheit }).Count == 0);
}
