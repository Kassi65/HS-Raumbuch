using HubeSoft.Raumbuch.Fachlogik;
using HubeSoft.Raumbuch.Modell;

namespace HubeSoft.Raumbuch.Tests;

public class BaustelleTests
{
    private static readonly DateOnly Heute = new(2026, 3, 10);

    [Fact]
    public void Ueberfaellig_NurOffeneNachAblaufDerFrist()
    {
        Assert.True(Baustelle.Ueberfaellig(new() { Frist = Heute.AddDays(-1) }, Heute));
        Assert.False(Baustelle.Ueberfaellig(new() { Frist = Heute }, Heute));                 // am letzten Tag noch nicht
        Assert.False(Baustelle.Ueberfaellig(new(), Heute));
        Assert.False(Baustelle.Ueberfaellig(new() { Frist = Heute.AddDays(-1), Status = Mangelstatus.Behoben }, Heute));
    }

    [Fact]
    public void Verhindert_NurWesentlicheBisZurPruefung()
    {
        Assert.True(Baustelle.Verhindert(new() { Wesentlich = true, Status = Mangelstatus.Behoben })); // gemeldet ist noch nicht geprüft
        Assert.False(Baustelle.Verhindert(new() { Wesentlich = true, Status = Mangelstatus.Geprueft }));
        Assert.False(Baustelle.Verhindert(new()));
    }

    [Fact]
    public void Vorschlag_FolgtDenBauteilen()
    {
        Assert.Empty(Baustelle.Vorschlag(new()));
        var r = new Raum { Bodenaufbau = "BO", Waende = [new() { Aufbau = "WA T 12", Fenster = [new()] }], Leuchten = [new()] };
        Assert.Equal([Baustelle.Trockenbau, Baustelle.Estrich, Baustelle.Bodenbelag, Baustelle.Maler, Baustelle.Fensterbau, Baustelle.Elektro], Baustelle.Vorschlag(r));
    }

    [Fact]
    public void Mangelfilter_UnerledigtSchliesstGemeldeteEin()
    {
        var r = new Raum { Id = 7, Gebaeude = new() { Kurz = "A" } };
        var f = new Mangelfilter(Gebaeude: "A", Status: Mangelfilter.Unerledigt);
        Assert.True(f.Passt(new() { Status = Mangelstatus.Behoben }, r));
        Assert.False(f.Passt(new() { Status = Mangelstatus.Geprueft }, r));
        Assert.False(new Mangelfilter(Gebaeude: "B").Passt(new(), r));
        Assert.True(new Mangelfilter(Raum: "7").Passt(new(), r));
    }

    [Fact]
    public void Checkliste_NeuerVorlagenpunktGiltNichtRueckwirkend()
    {
        Katalogeintrag P(string s) => new() { Art = "Pruefpunkt", Schluessel = s, Gewerk = "Maler", TextDe = s };
        var werte = new Werte([P("p1"), P("p2")]);
        var r = new Raum { Pruefergebnisse = [new() { Gewerk = "Maler", Pruefpunkt = "p1" }], Staende = [new() { Gewerk = "Maler", Stand = Baustand.Ausgefuehrt }] };
        Assert.Equal(2, Baustelle.Checkliste(r, "Maler", werte).Count);
        r.Staende[0].Stand = Baustand.Abgenommen;
        Assert.Equal("p1", Assert.Single(Baustelle.Checkliste(r, "Maler", werte)).Schluessel);
    }
}
