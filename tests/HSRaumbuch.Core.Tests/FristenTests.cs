using HubeSoft.Raumbuch.Fachlogik;
using HubeSoft.Raumbuch.Modell;

namespace HubeSoft.Raumbuch.Tests;

public class FristenTests
{
    private static readonly DateOnly Heute = new(2026, 6, 1);
    private static Friststufe? Stufe(Datensatz s) => Fristen.Von([s], Heute, new([])).SingleOrDefault()?.Stufe;
    private static Ausstattung Geraet(DateOnly? ab, int? intervall = 100, DateOnly? still = null, params DateOnly[] gewartet) =>
        new() { Bezeichnung = "G", InBetriebAb = ab, WartungsintervallTage = intervall, Stilllegung = still, Wartungen = [.. gewartet.Select(d => new Wartung { Datum = d })] };

    [Fact]
    public void Faelligkeit_AbLetzterWartungSonstInbetriebnahme()
    {
        Assert.Equal(Friststufe.Ueberfaellig, Stufe(Geraet(Heute.AddDays(-100))));          // heute fällig
        Assert.Equal(Friststufe.Tage30, Stufe(Geraet(Heute.AddDays(-99))));
        Assert.Equal(Friststufe.Tage30, Stufe(Geraet(Heute.AddDays(-70))));
        Assert.Equal(Friststufe.Tage90, Stufe(Geraet(Heute.AddDays(-69))));
        Assert.Equal(Friststufe.Spaeter, Stufe(Geraet(Heute.AddDays(-9))));
        Assert.Equal(Friststufe.Tage90, Stufe(Geraet(Heute.AddDays(-900), 100, null, Heute.AddDays(-400), Heute.AddDays(-30)))); // neueste Wartung zählt
        Assert.Equal(Friststufe.Unbekannt, Stufe(Geraet(null)));
        Assert.Null(Stufe(Geraet(Heute, null)));
    }

    [Fact]
    public void Stillgelegtes_WirdNichtMehrGewartet()
    {
        Assert.Null(Stufe(Geraet(Heute.AddDays(-500), 100, Heute)));
        Assert.Null(Stufe(Geraet(null, 100, Heute.AddDays(-1))));
        Assert.Null(Stufe(Geraet(Heute.AddDays(-50), 100, Heute.AddDays(20))));             // vor der nächsten Wartung außer Betrieb
        Assert.Equal(Friststufe.Tage90, Stufe(Geraet(Heute.AddDays(-50), 100, Heute.AddDays(200))));
    }

    [Fact]
    public void TuerErscheintEinmal_UndNieGespueltIstFaellig()
    {
        var (a, b) = (new Raum { Nummer = "1" }, new Raum { Nummer = "2" });
        var t = new Tuer { Nummer = "T1", InBetriebAb = Heute, WartungsintervallTage = 10, Seiten = [new() { Wand = new() { Raum = a } }, new() { Wand = new() { Raum = b } }] };
        var f = Assert.Single(Fristen.Von([t], Heute, new([]))); Assert.Equal(("1 ↔ 2", "T1", (int?)null), (f.Ort, f.Bauteil, f.RaumId));
        Assert.Equal(Friststufe.Ueberfaellig, Stufe(new Entnahmestelle { Art = "x", SpuelintervallTage = 3 }));
        Assert.Equal(Friststufe.Tage30, Stufe(new Entnahmestelle { Art = "x", SpuelintervallTage = 3, LetzteSpuelung = Heute }));
    }

    [Fact]
    public void Wartung_GehoertZuGenauEinemBauteil()
    {
        Assert.NotEmpty(Pruefung.Pruefen(new Wartung { Beschreibung = "x" }));
        Assert.NotEmpty(Pruefung.Pruefen(new Wartung { Beschreibung = "x", TuerId = 1, AusstattungId = 2 }));
        Assert.Empty(Pruefung.Pruefen(new Wartung { Beschreibung = "x", TuerId = 1 }));
        Assert.Empty(Pruefung.Pruefen(new Wartung { Beschreibung = "x", Ausstattung = new() }));
    }
}
