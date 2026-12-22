using HubeSoft.Raumbuch.Fachlogik;
using HubeSoft.Raumbuch.Modell;

namespace HubeSoft.Raumbuch.Tests;

public class BedarfTests
{
    [Fact]
    public void JederRaumZaehltGenauEinmal()
    {
        var t = new Raumtyp { Id = 1, Name = "Büro", MinFlaeche = 12, Flaechenart = Flaechenart.NUF2 }; var u = new Raumtyp { Id = 2, Name = "Lager" };
        Raum R(int geb, int? typ, decimal m2) => new() { GebaeudeId = geb, RaumtypId = typ, Flaeche = m2, Flaechenart = Flaechenart.NUF2 };
        var p = new Projekt
        {
            Raumtypen = [t, u],
            Gebaeude = [new() { Id = 1, Kurz = "A", Raeume = [R(1, 1, 10), R(1, 1, 14), R(1, null, 5)] }, new() { Id = 2, Kurz = "B", Raeume = [R(2, 1, 12)] }, new() { Id = 3, Kurz = "C", Raeume = [R(3, 1, 13), R(3, 2, 30)] }],
            Bedarfe = [new() { RaumtypId = 1, Anzahl = 5 }, new() { RaumtypId = 1, GebaeudeId = 1, Anzahl = 1, SollFlaeche = 20 }]
        };
        var z = Bedarfsrechnung.Von(p);
        Assert.Equal(4, z.Count);
        Assert.Equal((1, 2, 0, 20m, 24m), (z[0].SollAnzahl, z[0].IstAnzahl, z[0].Fehlend, z[0].SollFlaeche, z[0].IstFlaeche));  // eigener Bedarf Gebäude A
        Assert.Equal((5, 2, 3, 60m, 25m), (z[1].SollAnzahl, z[1].IstAnzahl, z[1].Fehlend, z[1].SollFlaeche, z[1].IstFlaeche));  // übrige Gebäude, Mindestfläche
        Assert.Equal((0, 1), (z[2].SollAnzahl, z[2].IstAnzahl)); Assert.Null(z[3].Typ);
        Assert.Equal(6, z.Sum(x => x.IstAnzahl));
        Assert.Equal(84m, Bedarfsrechnung.JeFlaechenart(z).Sum(x => x.IstFlaeche));
    }

    [Fact]
    public void ErzeugteNummern_ZaehlenUeberNeunHinaus()
    {
        var neu = Bedarfsrechnung.Erzeugen(new() { Id = 1, Name = "Büro" }, null, 1, 1, null, "1.2", 3, ["1.2.8", "1.2.10.1", "1.20.5"]);
        Assert.Equal(["1.2.9", "1.2.10", "1.2.11"], neu.Select(r => r.Nummer));
    }
}
