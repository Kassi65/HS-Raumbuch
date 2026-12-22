using System.Globalization;
using System.Reflection;
using HubeSoft.Raumbuch.Modell;

namespace HubeSoft.Raumbuch.Tests;

public class TexteTests
{
    public static TheoryData<string> Sprachen => new(Texte.Sprachen);

    [Theory, MemberData(nameof(Sprachen))]
    public void JedesFeldJedeGruppeUndJedeAuswahlHatEinenText(string sprache)
    {
        CultureInfo.CurrentUICulture = new(sprache);
        foreach (var t in typeof(Raum).Assembly.GetTypes().Where(t => t.IsSubclassOf(typeof(Datensatz))))
        {
            Assert.DoesNotContain("Typ_", Texte.Art(t));
            foreach (var f in Feld.Von(t))
            {
                Assert.DoesNotContain("F_", Texte.Feld(t, f.Name)); Assert.DoesNotContain("G_", Texte.Gruppe(f.Gruppe));
                if (f.Angaben.Katalog is { } k) Assert.DoesNotContain("K_", Texte.T("K_" + k));
            }
        }
        foreach (var e in new[] { typeof(Flaechenart), typeof(Luftvorgabe), typeof(Rolle), typeof(Aktion) })
            foreach (Enum w in Enum.GetValues(e)) Assert.DoesNotContain("E_", Texte.Wert(w));
    }

    [Theory]
    [InlineData("de", "2,5", 2.5)] [InlineData("de", "2.5", 2.5)] [InlineData("de", "1.250", 1250)] [InlineData("de", "1.250,5", 1250.5)] [InlineData("de", "0.51", 0.51)]
    [InlineData("en", "2.5", 2.5)] [InlineData("en", "1,250.5", 1250.5)] [InlineData("fr", "1 250,5", 1250.5)] [InlineData("es", "-3,2", -3.2)]
    public void Zahlen_InLandesschreibweise(string sprache, string text, double soll)
    {
        CultureInfo.CurrentCulture = CultureInfo.CreateSpecificCulture(sprache);
        Assert.True(Werte.Lesen(typeof(decimal), text, out var w)); Assert.Equal((decimal)soll, w);
    }

    [Theory]
    [InlineData("abc")] [InlineData("1.2.3")] [InlineData("1,2,3")] [InlineData("2,5")]
    public void GanzzahlLehntUngueltigesAb(string text)
    {
        CultureInfo.CurrentCulture = new("de-DE");
        Assert.False(Werte.Lesen(typeof(int), text, out _));
    }
}
