using System.Globalization;
using HubeSoft.Raumbuch.Fachlogik;
using HubeSoft.Raumbuch.Modell;

namespace HubeSoft.Raumbuch.Tests;

public class EigenmerkmaleTests
{
    private static Merkmaldefinition M(string k, Merkmalart a, Merkmalvergleich v = Merkmalvergleich.Keiner, string? auswahl = null) => new() { Name = k, Kennung = k, Art = a, Vergleich = v, Auswahlwerte = auswahl };

    [Fact]
    public void Werte_StehenSortiertUndEindeutigImText()
    {
        var (a, b) = (new Raum(), new Raum());
        Eigenmerkmale.Schreiben(a, "B", 1.50m); Eigenmerkmale.Schreiben(a, "A", " Grün \"x\" "); Eigenmerkmale.Schreiben(a, "C", false);
        Eigenmerkmale.Schreiben(b, "C", false); Eigenmerkmale.Schreiben(b, "A", "Grün \"x\""); Eigenmerkmale.Schreiben(b, "B", 1.5m);
        Assert.Equal(a.Zusatzwerte, b.Zusatzwerte);
        Assert.Equal(("Grün \"x\"", 1.5m, false), ((string)Eigenmerkmale.Lesen(a, "A")!, (decimal)Eigenmerkmale.Lesen(a, "B")!, (bool)Eigenmerkmale.Lesen(a, "C")!));
        foreach (var k in "ABC") Eigenmerkmale.Schreiben(a, k.ToString(), k == 'A' ? "  " : null);
        Assert.Null(a.Zusatzwerte); // „nicht angegeben“ hinterlässt nichts
    }

    [Theory, InlineData("Fläche je Platz", "FlaecheJePlatz"), InlineData("2. Rettungsweg", "M2Rettungsweg"), InlineData("Équipement spécial", "EquipementSpecial"), InlineData("–", "")]
    public void Kennung_FolgtAusDemNamen(string name, string soll) => Assert.Equal(soll, Eigenmerkmale.Kennung(name));

    [Fact]
    public void SollIst_VergleichtNachDerFestlegung()
    {
        CultureInfo.CurrentUICulture = new("de");
        var p = new Projekt { Merkmale = [M("Last", Merkmalart.Zahl, Merkmalvergleich.Mindestens), M("Laerm", Merkmalart.Zahl, Merkmalvergleich.Hoechstens), M("Alarm", Merkmalart.JaNein, Merkmalvergleich.Gleich), M("Zone", Merkmalart.Auswahl, Merkmalvergleich.Gleich, "Rot\nBlau"), M("Notiz", Merkmalart.Text), M("Alt", Merkmalart.Zahl, Merkmalvergleich.Mindestens)] };
        p.Merkmale[^1].Aktiv = false;
        var t = new Raumtyp { Id = 1 }; p.Raumtypen.Add(t); var r = new Raum { RaumtypId = 1 };
        foreach (var (k, w) in new (string, object)[] { ("Last", 5m), ("Laerm", 40m), ("Alarm", false), ("Zone", "Rot"), ("Notiz", "x"), ("Alt", 1m) }) Eigenmerkmale.Schreiben(t, k, w);
        string Stand() => string.Join(" ", SollIst.Vergleichen(r, p).Select(z => $"{z.Feld}:{z.Zustand}"));
        Assert.Equal("M_Alarm:Offen M_Laerm:Offen M_Last:Offen M_Zone:Offen", Stand()); // „Nein“ ist hier eine Vorgabe; ohne Vergleich oder stillgelegt gibt es keine
        Assert.Equal(["Alarm", "Laerm höchstens", "Last mindestens", "Zone"], SollIst.Vergleichen(r, p).Select(z => z.Titel));
        foreach (var (k, w) in new (string, object)[] { ("Last", 5m), ("Laerm", 41m), ("Alarm", true), ("Zone", "Rot") }) Eigenmerkmale.Schreiben(r, k, w);
        Assert.Equal("M_Alarm:Abweichung M_Laerm:Abweichung M_Last:Erfuellt M_Zone:Erfuellt", Stand());
    }

    [Fact]
    public void Festlegung_WirdGeprueft()
    {
        string Fehler(Merkmaldefinition m) => string.Join(" ", Pruefung.Pruefen(m).Select(x => $"{x.Feld}:{x.Schluessel}"));
        Assert.Equal("", Fehler(M("Last_1", Merkmalart.Zahl, Merkmalvergleich.Mindestens)));
        Assert.Equal("Kennung:Pruef_Kennung", Fehler(M("Last,1", Merkmalart.Zahl))); // Kommas trennen gespeicherte Spalten
        Assert.Equal("Vergleich:Pruef_NurZahl", Fehler(M("A", Merkmalart.Text, Merkmalvergleich.Hoechstens)));
        Assert.Equal("Auswahlwerte:Pruef_Pflicht", Fehler(M("A", Merkmalart.Auswahl, auswahl: " \n ")));
        foreach (var s in new[] { "Pset_SpaceCommon", "qto_x", "HSRaumbuch_Stamm" }) { var m = M("A", Merkmalart.Text); m.IfcSatz = s; Assert.Equal("IfcSatz:Pruef_IfcSatz", Fehler(m)); }
        Assert.NotNull(Eigenmerkmale.Pruefen(M("A", Merkmalart.Zahl), "5")); Assert.NotNull(Eigenmerkmale.Pruefen(M("A", Merkmalart.Auswahl, auswahl: "x"), "y")); Assert.NotNull(Eigenmerkmale.Pruefen(M("A", Merkmalart.Text), new string('x', 256)));
    }
}
