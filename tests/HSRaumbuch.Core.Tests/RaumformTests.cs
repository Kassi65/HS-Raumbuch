using System.Globalization;
using HubeSoft.Raumbuch.Fachlogik;
using HubeSoft.Raumbuch.Modell;

namespace HubeSoft.Raumbuch.Tests;

public class RaumformTests
{
    public RaumformTests() { CultureInfo.CurrentUICulture = new("de"); CultureInfo.CurrentCulture = new("de-DE"); }

    private static Raum R(decimal? flaeche, params (string Nr, int? Laenge)[] waende) => new() { Flaeche = flaeche, HoeheMm = 2800, Waende = [.. waende.Select(w => new Wand { Nummer = w.Nr, LaengeMm = w.Laenge, HoeheMm = 2800 })] };
    private static double Flaeche(Raumform f)
    {
        var p = f.Waende.SelectMany(w => w.Punkte.Take(w.Punkte.Count - 1)).ToList(); double a = 0;
        for (var i = 0; i < p.Count; i++) { var q = p[(i + 1) % p.Count]; a += p[i].X * q.Y - q.X * p[i].Y; }
        return Math.Round(-a / 2e6, 2); // positiv = Uhrzeigersinn
    }
    private static void Geschlossen(Raumform f)
    {
        for (var i = 0; i < f.Waende.Count; i++) { var (a, b) = (f.Waende[i].Punkte[^1], f.Waende[(i + 1) % f.Waende.Count].Punkte[0]); Assert.Equal(a.X, b.X, 0.5); Assert.Equal(a.Y, b.Y, 0.5); }
    }
    private static string[] Hinweise(Raumform f) => [.. f.Hinweise.Select(h => h.Schluessel)];
    private static Formteil Teil(Raumform f, string name) => f.Waende.SelectMany(w => w.Teile).Single(t => t.Name == name);

    [Fact]
    public void Rechteck_NordwandOben()
    {
        var f = Raumform.Von(R(20, ("N", 5000), ("O", 4000), ("S", 5000), ("W", 4000)))!;
        Assert.Equal((Formquelle.Waende, 20d), (f.Quelle, Flaeche(f))); Geschlossen(f); Assert.Empty(f.Hinweise);
        Assert.Equal(["N", "O", "S", "W"], f.Waende.Select(w => w.Nummer));
        var n = f.Waende[0].Punkte; Assert.True(n[0].X < n[^1].X && n[0].Y > f.Waende[2].Punkte[0].Y); // läuft nach Osten und liegt im Norden
        Assert.Equal("5,00 m", f.Waende[0].Mass);
    }

    [Theory, InlineData("E", "O"), InlineData("O", "W"), InlineData("E", "W")]
    public void Ost_InAllenSprachen(string ost, string west)
    {
        var f = Raumform.Von(R(20, ("N", 5000), (ost, 4000), ("S", 5000), (west, 4000)))!;
        var x = f.Waende.SelectMany(w => w.Punkte).Average(p => p.X);
        Assert.All(f.Waende.Single(w => w.Nummer == ost).Punkte, p => Assert.True(p.X > x)); Assert.All(f.Waende.Single(w => w.Nummer == west).Punkte, p => Assert.True(p.X < x));
    }

    [Theory, InlineData(20, 5000, 4000), InlineData(null, 5000, 4000)]
    public void Rechteck_FehlendeLaengeAusGegenseiteOderFlaeche(int? flaeche, int n, int o) =>
        Assert.Equal(20, Flaeche(Raumform.Von(R(flaeche, ("N", n), ("O", flaeche is null ? o : null), ("S", null), ("W", null)))!));

    [Theory, InlineData(26), InlineData(28)] // zwei verschiedene Ecken ausgespart: 6×5 minus 2×2 bzw. minus 2×1
    public void LForm_FlaecheEntscheidet(int flaeche)
    {
        var t = 30 - flaeche; // Aussparung 2 m breit
        var f = Raumform.Von(R(flaeche, ("N1", 4000), ("N2", 2000), ("O1", t * 500), ("O2", 5000 - t * 500), ("S", 6000), ("W", 5000)))!;
        Assert.Equal((Formquelle.Waende, (double)flaeche), (f.Quelle, Flaeche(f))); Geschlossen(f); Assert.Empty(f.Hinweise); Assert.Equal(6, f.Waende.Count);
    }

    [Fact]
    public void Modelloeffnungen_InModellkoordinatenUndTuerNurEinmal()
    {
        // Zwei Räume nebeneinander, dazwischen 200 mm Wand mit einer Tür; der dritte Raum hat keine Lage im Modell
        Raum Mit(int id, double x, string? lage = "") { var r = R(20, ("N", 5000), ("O", 4000), ("S", 5000), ("W", 4000)); r.Id = id; r.Umriss = Grundriss.Schreiben([new(0, 0), new(5000, 0), new(5000, 4000), new(0, 4000)]); r.Lage = lage is null ? null : Grundriss.LageSchreiben(x, 2000, -3000); foreach (var (w, i) in r.Waende.Zip([3, 2, 1, 4])) w.KanteNr = i; return r; }
        var (a, b, c) = (Mit(1, 1000), Mit(2, 6200), Mit(3, 0, null)); var tuer = new Tuer { Id = 7, Nummer = "T 1", BreiteMm = 1000, HoeheMm = 2100 };
        a.Waende[1].DickeMm = 200; a.Waende[1].Tuerseiten = [new() { Tuer = tuer, TuerId = 7, AbstandMm = 500 }]; b.Waende[3].Tuerseiten = [new() { Tuer = tuer, TuerId = 7 }];
        a.Waende[0].Fenster = [new() { Id = 7, Nummer = "F 1", BreiteMm = 1200, HoeheMm = 1300, BruestungMm = 900, AbstandMm = 1000 }]; c.Waende[0].Fenster = [new() { Id = 8, Nummer = "F 2" }];
        var l = Modelloeffnungen.Von([a, b, c], new Dictionary<int, string> { [1] = "a", [2] = "b", [3] = "c" });
        Assert.Equal(["F7", "T7"], l.Select(o => o.Kennung).Order()); Assert.Equal(3, Modelloeffnungen.Anzahl([a, b, c]));
        var t = l.Single(o => o.Art == "tuer"); Assert.Equal([("a", false), ("b", true)], t.Lagen.Select(x => (x.Raum, x.LageAngenommen)));
        // Die Ostwand läuft nach Süden: 500 mm ab der Nordostecke
        Assert.Equal((new Formpunkt(6000, 5500), new Formpunkt(6000, 4500), -3000d, 2100d, (double?)200), (t.Lagen[0].Von, t.Lagen[0].Bis, t.Lagen[0].Unten, t.Lagen[0].Hoehe, t.Lagen[0].Dicke));
        var f = l.Single(o => o.Art == "fenster").Lagen.Single(); Assert.Equal((new Formpunkt(2000, 6000), new Formpunkt(3200, 6000), -2100d, false), (f.Von, f.Bis, f.Unten, f.HoeheAngenommen));
    }

    [Fact]
    public void LForm_UmlaufBeginntMitDerWestwand()
    {
        // Aussparung im Nordwesten: im Uhrzeigersinn W1 (3 m), N1 (2 m), W2 (2 m), N2 (4 m), O, S
        var f = Raumform.Von(R(26, ("N1", 2000), ("N2", 4000), ("O", 5000), ("S", 6000), ("W1", 3000), ("W2", 2000)))!;
        Assert.Equal(26, Flaeche(f)); Geschlossen(f);
    }

    [Fact]
    public void Nummerierte_WaendeInReihenfolge()
    {
        var f = Raumform.Von(R(26, ("1", 4000), ("2", 2000), ("3", 2000), ("4", 3000), ("5", 6000), ("6", 5000)))!;
        Assert.Equal((Formquelle.Waende, 26d), (f.Quelle, Flaeche(f))); Geschlossen(f); Assert.Equal(["1", "2", "3", "4", "5", "6"], f.Waende.Select(w => w.Nummer));
        Assert.Equal(["U_FormUnsicher"], Hinweise(Raumform.Von(R(null, ("1", 4000), ("2", 2000), ("3", 2000), ("4", 3000), ("5", 6000), ("6", 5000)))!));
    }

    [Fact]
    public void NichtSchliessend_WirdFlaechengleichesRechteckMitHinweis()
    {
        var f = Raumform.Von(R(20, ("N", 5000), ("O", 4000), ("S", 3000), ("W", 4000)))!;
        Assert.Equal((Formquelle.Schematisch, 20d), (f.Quelle, Flaeche(f))); Assert.Contains("U_FormSchematisch", Hinweise(f)); Assert.Equal(4, f.Waende.Count(w => w.Nummer is not null));
        var viele = Raumform.Von(R(20, ("1", 5000), ("2", 4000), ("3", 3100), ("4", 900), ("5", 777)))!; Assert.Contains("U_FormOhnePlatz", Hinweise(viele));
    }

    [Fact]
    public void OhneWaende_NurFlaecheOderGarNichts()
    {
        var f = Raumform.Von(new() { Flaeche = 16 })!; Assert.Equal(16, Flaeche(f)); Assert.Equal(["U_FormSchematisch", "U_FormMasse"], Hinweise(f)); Assert.Equal(2500, f.Hoehe);
        Assert.Null(Raumform.Von(new())); Assert.Null(Raumform.Von(R(null, ("N", 5000)))); Assert.Null(Raumform.Von(R(0, ("N", null), ("O", null))));
    }

    [Fact]
    public void AbweichendeFlaeche_WirdGemeldet() => Assert.Equal(["U_FormFlaeche"], Hinweise(Raumform.Von(R(30, ("N", 5000), ("O", 4000), ("S", 5000), ("W", 4000)))!));

    [Fact]
    public void VieleWaende_BleibenSchnell()
    {
        var uhr = System.Diagnostics.Stopwatch.StartNew();
        Raumform.Von(R(77, [.. Enumerable.Range(1, 16).Select(i => ($"{i}", (int?)(1000 + i * 137 % 700)))]));
        Raumform.Von(R(77, [.. "NOSW".SelectMany(c => Enumerable.Range(1, 4).Select(i => ($"{c}{i}", (int?)(1000 + i * 100))))]));
        Assert.True(uhr.ElapsedMilliseconds < 5000, $"{uhr.ElapsedMilliseconds} ms");
    }

    // ---- importierter Umriss ----
    [Theory, InlineData(false), InlineData(true)]
    public void Umriss_HatVorrangUndBehaeltWaendeAnIhrenKanten(bool gegenUhr)
    {
        Ecke[] e = [new(0, 0), new(0, 5000), new(4000, 5000), new(4000, 3000), new(6000, 3000), new(6000, 0)]; if (gegenUhr) Array.Reverse(e);
        var r = R(26); r.Umriss = Grundriss.Schreiben(e);
        for (var i = 0; i < e.Length; i++) { var (p, q) = (e[i], e[(i + 1) % e.Length]); r.Waende.Add(new() { Nummer = $"{i + 1}", KanteNr = i + 1, HoeheMm = 2800, LaengeMm = (int)(Math.Abs(p.X - q.X) + Math.Abs(p.Y - q.Y)) }); }
        var f = Raumform.Von(r)!; Assert.Equal((Formquelle.Umriss, 26d), (f.Quelle, Flaeche(f))); Geschlossen(f); Assert.Empty(f.Hinweise);
        Assert.All(f.Waende, w => { var (p, q) = (w.Punkte[0], w.Punkte[^1]); Assert.Equal(r.Waende.Single(x => x.Nummer == w.Nummer).LaengeMm!.Value, Math.Abs(p.X - q.X) + Math.Abs(p.Y - q.Y), 1.0); });
        // Ohne Kantennummern (Import vor Version 1.2) findet die Reihenfolge der Längen dieselbe Zuordnung
        foreach (var w in r.Waende) w.KanteNr = null;
        Assert.Equal(f.Waende.Select(w => w.Nummer), Raumform.Von(r)!.Waende.Select(w => w.Nummer));
        r.Waende[0].LaengeMm = 9000; Assert.Contains("U_FormAbweichung", Hinweise(Raumform.Von(r)!));
    }

    [Theory, InlineData("N", "O", "S", "W"), InlineData("N", "E", "S", "W"), InlineData("N", "E", "S", "O")]
    public void Umriss_WaendeLiegenInIhrerHimmelsrichtung(string nord, string ost, string sued, string west)
    {
        // Der Länge nach ließen sich gegenüberliegende Wände verwechseln, im Quadrat sogar alle
        foreach (var (b, t) in new[] { (5000, 3600), (4000, 4000) }) foreach (var gegenUhr in new[] { true, false }) foreach (var mitLaenge in new[] { true, false })
        {
            Ecke[] e = [new(0, 0), new(b, 0), new(b, t), new(0, t)]; if (!gegenUhr) Array.Reverse(e);
            var r = R(null, (nord, mitLaenge ? b : null), (ost, mitLaenge ? t : null), (sued, mitLaenge ? b : null), (west, mitLaenge ? t : null)); r.Umriss = Grundriss.Schreiben(e);
            var f = Raumform.Von(r)!; Formwand W(string n) => f.Waende.Single(w => w.Nummer == n);
            Assert.All(W(nord).Punkte, p => Assert.Equal(t, p.Y)); Assert.All(W(sued).Punkte, p => Assert.Equal(0, p.Y)); Assert.All(W(ost).Punkte, p => Assert.Equal(b, p.X)); Assert.All(W(west).Punkte, p => Assert.Equal(0, p.X));
        }
        // Nur eine Wand erfasst
        var s = R(null, (sued, 5000)); s.Umriss = Grundriss.Schreiben([new(0, 3600), new(0, 0), new(5000, 0), new(5000, 3600)]); Assert.Equal(sued, Raumform.Von(s)!.Waende.Single(w => w.Punkte.All(p => p.Y == 0)).Nummer);
        s = R(null, (nord, 5000)); s.Umriss = Grundriss.Schreiben([new(0, 0), new(5000, 0), new(5000, 3600), new(0, 3600)]); Assert.Equal(nord, Raumform.Von(s)!.Waende.Single(w => w.Punkte.All(p => p.Y == 3600)).Nummer);
    }

    [Fact]
    public void Umriss_BogenNachAussen()
    {
        var r = R(null); r.Umriss = Grundriss.Schreiben([new(0, 0), new(4000, 0, 1), new(4000, 3000), new(0, 3000)]); // Halbkreis im Osten
        var f = Raumform.Von(r)!; Assert.Equal(12 + Math.PI * 1.5 * 1.5 / 2, Flaeche(f), 0.05); Geschlossen(f);
        Assert.Equal(5500, f.Waende.SelectMany(w => w.Punkte).Max(p => p.X), 1.0);
        Assert.Equal((double)20, Flaeche(Raumform.Von(new Raum { Flaeche = 20, Umriss = "kaputt" })!)); // unlesbar = nicht vorhanden
    }

    // ---- Bauteile ----
    private static Raum MitNord(Action<Wand> tun) { var r = R(20, ("N", 5000), ("O", 4000), ("S", 5000), ("W", 4000)); tun(r.Waende[0]); return r; }

    [Fact]
    public void Bauteile_VerteiltOderMitAbstand()
    {
        var r = MitNord(w => { w.Fenster = [new() { Nummer = "F1", BreiteMm = 1000, HoeheMm = 1500, BruestungMm = 900 }, new() { Nummer = "F2", BreiteMm = 1000, HoeheMm = 1500, BruestungMm = 900 }]; w.Heizkoerper = [new() { Modell = "H", LaengeMm = 800, HoeheMm = 600, TiefeMm = 100 }]; });
        var f = Raumform.Von(r)!; Assert.Equal((1000d, 3000d, 900d), (Teil(f, "F1").Links, Teil(f, "F2").Links, Teil(f, "F1").Unten)); Assert.Equal(["U_FormLage"], Hinweise(f));
        Assert.Equal(1100, Teil(f, "Heizkörper H").Links); // mittig unter dem Fenster
        r.Waende[0].Fenster[0].AbstandMm = 200; f = Raumform.Von(r)!; Assert.Equal((200d, 2600d), (Teil(f, "F1").Links, Teil(f, "F2").Links));
        r.Waende[0].Fenster[1].AbstandMm = 3900; r.Waende[0].Heizkoerper[0].AbstandMm = 0; Assert.Empty(Raumform.Von(r)!.Hinweise);
    }

    [Fact]
    public void Bauteile_ZuBreitUeberschneidendOderOhneMasse()
    {
        var f = Raumform.Von(MitNord(w => w.Fenster = [new() { Nummer = "F1", BreiteMm = 6000, HoeheMm = 3000, BruestungMm = 0, AbstandMm = 100 }]))!;
        Assert.Equal((100d, 4900d, 2800d), (Teil(f, "F1").Links, Teil(f, "F1").Breite, Teil(f, "F1").Hoehe)); Assert.Equal(["U_FormPasstNicht"], Hinweise(f));
        f = Raumform.Von(MitNord(w => { w.Fenster = [new() { Nummer = "F1", BreiteMm = 1000, HoeheMm = 1000, BruestungMm = 900, AbstandMm = 0 }]; w.Tuerseiten = [new() { Tuer = new() { Nummer = "T1", BreiteMm = 1000, HoeheMm = 2000 }, AbstandMm = 500 }]; }))!;
        Assert.Equal(["U_FormPasstNicht"], Hinweise(f));
        f = Raumform.Von(MitNord(w => w.Tuerseiten = [new() { Tuer = new() { Nummer = "T1" } }]))!; Assert.Equal(["U_FormMasse", "U_FormLage"], Hinweise(f)); Assert.Equal((1000d, 2000d, 2000d), (Teil(f, "T1").Breite, Teil(f, "T1").Hoehe, Teil(f, "T1").Links));
    }

    [Theory, InlineData("RAL 9010", "#f1ede1"), InlineData("ral7016 matt", "#383e42"), InlineData("#A0B1C2", "#a0b1c2"), InlineData("weiß", null), InlineData("RAL 1234", null), InlineData(null, null)]
    public void Farben(string? text, string? soll) => Assert.Equal(soll, Farbton.Von(text));
}
