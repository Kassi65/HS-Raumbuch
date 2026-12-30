using HubeSoft.Raumbuch.Fachlogik;
using HubeSoft.Raumbuch.Modell;

namespace HubeSoft.Raumbuch.Tests;

public class BerechnungTests
{
    private static readonly Abzugsregel Regel = new(2.5m, 1m);
    private static Tuerseite Tuer(int b, int h = 2000) => new() { Tuer = new() { BreiteMm = b, HoeheMm = h } };

    [Fact]
    public void Umfang_ZweiGleichBreiteTueren_WerdenBeideAbgezogen()
    {
        var r = new Raum { Waende = [new() { LaengeMm = 5000, Tuerseiten = [Tuer(1200), Tuer(1200)] }, new() { LaengeMm = 4000 }] };
        Assert.Equal(9m, Berechnung.UmfangBrutto(r));
        Assert.Equal(6.6m, Berechnung.UmfangNetto(r, Regel));
    }

    [Theory]
    [InlineData(1000, 9)]      // genau an der Grenze: kein Abzug
    [InlineData(1001, 7.999)]
    public void Umfang_GrenzeEinMeter(int breite, double soll) =>
        Assert.Equal((decimal)soll, Berechnung.UmfangNetto(new Raum { Waende = [new() { LaengeMm = 9000, Tuerseiten = [Tuer(breite)] }] }, Regel));

    [Theory]
    [InlineData(1250, 0)]          // genau 2,5 m²
    [InlineData(1251, 2.502)]
    [InlineData(900, 0)]           // 1,8 m²: das Altprogramm hatte hier zwei widersprüchliche Grenzen
    public void Wandflaeche_GrenzeJeOeffnung(int breite, double abzug)
    {
        var w = new Wand { LaengeMm = 5000, HoeheMm = 3000, Tuerseiten = [Tuer(breite)] };
        Assert.Equal((decimal)abzug, Berechnung.WandflaecheAbzug(w, Regel));
        Assert.Equal(15m - (decimal)abzug, Berechnung.WandflaecheNetto(w, Regel));
    }

    [Fact]
    public void Wandflaeche_MehrereKleineOeffnungen_WerdenNichtAddiert()
    {
        var w = new Wand { LaengeMm = 5000, HoeheMm = 3000, Fenster = [new() { BreiteMm = 1000, HoeheMm = 2000 }, new() { BreiteMm = 1000, HoeheMm = 2000 }] };
        Assert.Equal(15m, Berechnung.WandflaecheNetto(w, Regel));
    }

    [Fact]
    public void Wandflaeche_OhneMasse_IstUnbekanntUndNieNegativ()
    {
        Assert.Null(Berechnung.WandflaecheNetto(new Wand { LaengeMm = 5000 }, Regel));
        Assert.Equal(0m, Berechnung.WandflaecheNetto(new Wand { LaengeMm = 1000, HoeheMm = 1000, Tuerseiten = [Tuer(3000)] }, Regel));
    }

    [Fact]
    public void Luftwechsel_ZuluftFolgtDerRaumhoehe()
    {
        var r = new Raum { Flaeche = 20, HoeheMm = 2500, Luftwechsel = 3, Abluft = 100 };
        Assert.Equal(150m, Berechnung.Zuluft(r));
        r.HoeheMm = 3000;
        Assert.Equal(180m, Berechnung.Zuluft(r));
        Assert.Equal(100m, r.Abluft);
        Assert.Equal(80m, Berechnung.Luftbilanz(r));
    }

    [Fact]
    public void Volumenstrom_LuftwechselWirdBerechnet()
    {
        var r = new Raum { Flaeche = 20, HoeheMm = 2500, Luftvorgabe = Luftvorgabe.Volumenstrom, Zuluft = 125, Luftwechsel = 99 };
        Assert.Equal(2.5m, Berechnung.Luftwechsel(r));
        r.Flaeche = 0;
        Assert.Null(Berechnung.Luftwechsel(r));
    }

    [Theory]
    [InlineData("0.51.10", "0.51.9")]
    [InlineData("0.51.11", "0.51.9", "0.51.10")]
    [InlineData("0.51.11", "0.51.9", "0.51.10", "0.51.2", "0.52.40", "0.51.x")]
    [InlineData("0.51.1")]
    public void NummernvorschlagZaehltNumerisch(string soll, params string[] da) => Assert.Equal(soll, Nummern.Naechste("0.51", da));

    [Fact]
    public void NatuerlicheSortierung() =>
        Assert.Equal(["0.51.2", "0.51.9", "0.51.10", "N", "O1", "O2", "O10"], new[] { "O10", "0.51.10", "O2", "N", "0.51.9", "O1", "0.51.2" }.Order(Nummern.Natuerlich));

    [Fact]
    public void Spuelung_OhneNachweisIstFaellig()
    {
        var heute = new DateOnly(2026, 6, 10);
        Assert.True(Berechnung.SpuelungFaellig(new() { SpuelintervallTage = 3 }, heute));
        Assert.True(Berechnung.SpuelungFaellig(new() { SpuelintervallTage = 3, LetzteSpuelung = new(2026, 6, 7) }, heute));
        Assert.False(Berechnung.SpuelungFaellig(new() { SpuelintervallTage = 3, LetzteSpuelung = new(2026, 6, 8) }, heute));
        Assert.False(Berechnung.SpuelungFaellig(new(), heute));
    }

    [Fact]
    public void SollIst_TrenntErfuelltAbweichungUndOffen()
    {
        var t = new Raumtyp { Id = 1, MinFlaeche = 12, MinSteckdosen = 6, MaxTempSommer = 26, MinDatenanschluesse = 2, MussBarrierefrei = true, MussKuehlung = true, MinFeuchte = 30, MaxFeuchte = 60 };
        var p = new Projekt { Raumtypen = [t] };
        var r = new Raum { RaumtypId = 1, Flaeche = 12, Feuchte = 65, Barrierefrei = false, Elektroanschluesse = [new() { Art = "Doppel-Steckdose", Anzahl = 2 }, new() { Art = "Einfach-Steckdose", Anzahl = 1 }, new() { Art = "Taster", Anzahl = 9 }] };
        IEnumerable<string> In(Erfuellung e) => SollIst.Vergleichen(r, p).Where(z => z.Zustand == e).Select(z => z.Feld).Order();
        Assert.Equal(["MinFeuchte", "MinFlaeche"], In(Erfuellung.Erfuellt));
        Assert.Equal(["MaxFeuchte", "MinSteckdosen", "MussBarrierefrei"], In(Erfuellung.Abweichung));
        Assert.Equal(["MaxTempSommer", "MinDatenanschluesse", "MussKuehlung"], In(Erfuellung.Offen));
        Assert.Empty(SollIst.Vergleichen(new Raum { Flaeche = 1 }, p));
    }

    [Fact]
    public void SollIst_RaumGehtVorBedarfUndRaumtyp()
    {
        var p = new Projekt { Raumtypen = [new() { Id = 1, MinFlaeche = 12, MussBarrierefrei = true }], Bedarfe = [new() { RaumtypId = 1, SollFlaeche = 15 }, new() { RaumtypId = 1, GebaeudeId = 2, SollFlaeche = 18 }, new() { RaumtypId = 1, GebaeudeId = 3 }] };
        (decimal, Sollherkunft, Erfuellung) Flaeche(Raum r) => SollIst.Vergleichen(r, p).Where(z => z.Feld == "MinFlaeche").Select(z => ((decimal)z.Soll, z.Herkunft, z.Zustand)).Single();
        Raum R(int geb) => new() { RaumtypId = 1, GebaeudeId = geb, Flaeche = 13 };
        Assert.Equal((15m, Sollherkunft.Bedarf, Erfuellung.Abweichung), Flaeche(R(1)));  // über der Mindestfläche, unter dem Bedarf
        Assert.Equal((18m, Sollherkunft.Bedarf, Erfuellung.Abweichung), Flaeche(R(2)));  // eigener Bedarf des Gebäudes
        Assert.Equal((12m, Sollherkunft.Raumtyp, Erfuellung.Erfuellt), Flaeche(R(3)));
        var eigen = R(1); eigen.MinFlaeche = 10; eigen.MussBarrierefrei = false;
        Assert.Equal((10m, Sollherkunft.Raum, Erfuellung.Erfuellt), Flaeche(eigen));
        Assert.DoesNotContain(SollIst.Vergleichen(eigen, p), z => z.Feld == "MussBarrierefrei"); // am Raum ausdrücklich nicht gefordert
        Assert.Single(SollIst.Vergleichen(new Raum { MinHoeheMm = 2500 }, p)); // auch ohne Raumtyp
    }

    [Fact]
    public void Sollfelder_SindAnRaumUndRaumtypGleich()
    {
        IEnumerable<string> Soll(Type t) => Feld.Von(t).Where(f => f.Gruppe == "Soll").Select(f => $"{f.Name} {f.Typ} {f.Angaben.Einheit} {f.Angaben.Nachkomma}").Order();
        Assert.Equal(Soll(typeof(Raumtyp)), Soll(typeof(Raum)));
        Assert.Equal(Feld.Von<Raum>().Where(f => f.Gruppe == "Soll").Select(f => f.Name).Order(), SollIst.Anforderungen.Select(a => a.Feld).Order());
    }

    [Fact]
    public void Kopieren_NurGewaehlteGruppenUndNieNummern()
    {
        var q = new Raum { Nummer = "1", Bezeichnung = "Q", Bodenaufbau = "BA B 001", TempWinter = 21, Zuluft = 99, Luftwechsel = 4 };
        var z = new Raum { Nummer = "2", Bezeichnung = "Z", TempWinter = 18, Zuluft = 5 };
        Assert.Equal(["Bodenaufbau"], Kopieren.Vorschau(q, z, ["Stamm", "Ausbau"]).Select(x => x.Feld.Name));
        Kopieren.Uebernehmen(q, z, ["Stamm", "Ausbau", "Lueftung"]);
        Assert.Equal(("2", "Z", "BA B 001", 18m, 5m, 4m), (z.Nummer, z.Bezeichnung, z.Bodenaufbau, z.TempWinter!.Value, z.Zuluft!.Value, z.Luftwechsel!.Value));
    }

    [Fact]
    public void Pruefung_PflichtBereichLaenge()
    {
        var f = Pruefung.Pruefen(new Fenster { Nummer = " ", GWert = 1.5m, Fensterart = new string('x', 101) }).Select(m => (m.Feld, m.Schluessel));
        Assert.Equal([("Nummer", "Pruef_Pflicht"), ("Fensterart", "Pruef_Laenge"), ("GWert", "Pruef_Max")], f);
    }
}
