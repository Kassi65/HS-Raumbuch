using HubeSoft.Raumbuch.Daten;
using HubeSoft.Raumbuch.Fachlogik;
using HubeSoft.Raumbuch.Modell;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace HubeSoft.Raumbuch.Tests;

/// <summary>Eigene Merkmale im Dienst: Rechte, Prüfung und Verlauf gelten je Merkmal.</summary>
public sealed class EigenmerkmaleTests : IAsyncLifetime
{
    private readonly string _ordner = Directory.CreateTempSubdirectory("hsrb-em-").FullName;
    private sealed class Fabrik(string datei) : IDbContextFactory<RaumbuchKontext> { public RaumbuchKontext CreateDbContext() => new(new DbContextOptionsBuilder<RaumbuchKontext>().UseSqlite(RaumbuchKontext.Verbindung(datei)).Options); }
    private Raumbuchdienst _dienst = null!; private int _projekt; private Raumtyp _typ = null!; private Raum _raum = null!;
    private readonly Nutzer _admin = new("a", "Admin"), _elt = new("e", "Planer ELT"), _arch = new("r", "Architekt");

    public async Task InitializeAsync()
    {
        var datei = Path.Combine(_ordner, "t.db"); var f = new Fabrik(datei); _dienst = new(f, new());
        await using (var db = f.CreateDbContext())
        {
            await Datenbankpflege.VorbereitenAsync(db, datei, _ordner);
            foreach (var n in new[] { _admin, _elt, _arch }) db.Users.Add(new() { Id = n.Id, UserName = n.Id, Anzeigename = n.Name, IstAdmin = n == _admin });
            await db.SaveChangesAsync();
        }
        var p = new Projekt { Name = "P" }; await _dienst.SpeichernAsync(_admin, p); _projekt = p.Id;
        await _dienst.RolleSetzenAsync(_admin, "e", p.Id, Rolle.Planung, Fachbereich.ELT); await _dienst.RolleSetzenAsync(_admin, "r", p.Id, Rolle.Planung, Fachbereich.Architektur);
        var g = new Gebaeude { ProjektId = p.Id, Kurz = "A", Name = "A" }; await _dienst.SpeichernAsync(_admin, g);
        var e = new Geschoss { GebaeudeId = g.Id, Kurz = "EG", Name = "EG" }; _typ = new() { ProjektId = p.Id, Name = "Büro" }; await _dienst.AlleSpeichernAsync(_admin, [e, _typ]);
        _raum = new() { GebaeudeId = g.Id, GeschossId = e.Id, Nummer = "1", Bezeichnung = "R", RaumtypId = _typ.Id }; await _dienst.SpeichernAsync(_admin, _raum);
    }
    public Task DisposeAsync() { SqliteConnection.ClearAllPools(); Directory.Delete(_ordner, true); return Task.CompletedTask; }

    private async Task<Merkmaldefinition> M(string name, Merkmalart art, Fachbereich fach = Fachbereich.Architektur, string? auswahl = null) { var m = new Merkmaldefinition { ProjektId = _projekt, Name = name, Art = art, Fach = fach, Auswahlwerte = auswahl }; await _dienst.SpeichernAsync(_admin, m); return m; }
    private async Task Setzen(Nutzer n, string kennung, object? wert) { var r = (Raum)Raumbuchdienst.Klon(await _dienst.RaumAsync(n, _raum.Id)); Eigenmerkmale.Schreiben(r, kennung, wert); await _dienst.SpeichernAsync(n, r); }
    private static async Task<string> Fehler(Func<Task> tun) => string.Join(" ", (await Assert.ThrowsAsync<PruefException>(tun)).Meldungen.Select(m => $"{m.Feld}:{m.Schluessel}"));

    [Fact]
    public async Task Rechte_GeltenJeMerkmal()
    {
        await M("Last", Merkmalart.Zahl); await M("Alarm", Merkmalart.JaNein, Fachbereich.ELT);
        await Setzen(_elt, "Alarm", true); await Setzen(_arch, "Last", 2.5m);
        await Assert.ThrowsAsync<KeinZugriffException>(() => Setzen(_elt, "Last", 3m)); await Assert.ThrowsAsync<KeinZugriffException>(() => Setzen(_arch, "Alarm", null));
        Assert.Equal("""{"Alarm":true,"Last":2.5}""", (await _dienst.RaumAsync(_admin, _raum.Id)).Zusatzwerte);
        // Festlegungen ändert nur die Projektverwaltung
        await Assert.ThrowsAsync<KeinZugriffException>(() => _dienst.SpeichernAsync(_arch, new Merkmaldefinition { ProjektId = _projekt, Name = "Neu" }));
        // Verlauf: eine Zeile je Merkmal, nie der ganze Text
        var l = (await _dienst.ProtokollAsync(_admin, _projekt, _raum.Id)).Where(x => x.Aktion == Aktion.Geaendert).Select(x => (x.Benutzer, x.Feld, x.Alt, x.Neu)).Reverse();
        Assert.Equal([("Planer ELT", "M_Alarm", null, "True"), ("Architekt", "M_Last", null, "2.5")], l);
    }

    [Fact]
    public async Task GleichzeitigeAenderungZweierMerkmale_NenntNurDasJeweilsGeaenderte()
    {
        await M("Last", Merkmalart.Zahl); await M("Alarm", Merkmalart.JaNein, Fachbereich.ELT); await Setzen(_admin, "Last", 1m);
        var basis = await _dienst.RaumAsync(_admin, _raum.Id); var (a, b) = ((Raum)Raumbuchdienst.Klon(basis), (Raum)Raumbuchdienst.Klon(basis));
        Eigenmerkmale.Schreiben(a, "Last", 2m); Eigenmerkmale.Schreiben(b, "Alarm", true); await _dienst.SpeichernAsync(_arch, a);
        var k = (await Assert.ThrowsAsync<KonfliktException>(() => _dienst.SpeichernAsync(_elt, b))).Aktuell;
        Assert.Equal(["M_Last"], Raumbuchdienst.Unterschiede(basis, k)); Assert.Equal(["M_Alarm"], Raumbuchdienst.Unterschiede(basis, b));
    }

    [Fact]
    public async Task Werte_MuessenZurFestlegungPassen()
    {
        await M("Zone", Merkmalart.Auswahl, auswahl: "Rot\nBlau");
        Assert.Equal("M_Zone:Pruef_Ungueltig", await Fehler(() => Setzen(_admin, "Zone", "Grün"))); Assert.Equal("M_Fremd:Pruef_Ungueltig", await Fehler(() => Setzen(_admin, "Fremd", 1m)));
        await Setzen(_admin, "Zone", "Rot"); Assert.Equal(1, await _dienst.SammelaendernAsync(_admin, typeof(Raum), [_raum.Id], "M_Zone", "Blau"));
        var kopie = await _dienst.RaumAsync(_admin, await _dienst.RaumDuplizierenAsync(_admin, _raum.Id, "2", "Kopie")); Assert.Equal("Blau", Eigenmerkmale.Lesen(kopie, "Zone"));
    }

    [Fact]
    public async Task Festlegung_BleibtZuGespeichertenWertenPassend()
    {
        var m = await M("Zone je Raum", Merkmalart.Auswahl, auswahl: "Rot\nBlau"); Assert.Equal("ZoneJeRaum", m.Kennung);
        Merkmaldefinition K(Action<Merkmaldefinition> tun) { var k = (Merkmaldefinition)Raumbuchdienst.Klon(m); tun(k); return k; }
        Assert.Equal("Kennung:Pruef_Doppelt Name:Pruef_Doppelt IfcName:Pruef_Doppelt", await Fehler(() => M("zone je raum", Merkmalart.Text)));
        await Setzen(_admin, "ZoneJeRaum", "Rot");
        Assert.Equal("Kennung:Pruef_Ungueltig", await Fehler(() => _dienst.SpeichernAsync(_admin, K(x => x.Kennung = "Neu"))));
        Assert.Equal("Art:Pruef_MerkmalBelegt", await Fehler(() => _dienst.SpeichernAsync(_admin, K(x => x.Art = Merkmalart.Text))));
        Assert.Equal("Auswahlwerte:Pruef_AuswahlBelegt", await Fehler(() => _dienst.SpeichernAsync(_admin, K(x => x.Auswahlwerte = "Blau"))));
        Assert.Equal(":Pruef_MerkmalBelegt", await Fehler(() => _dienst.LoeschenAsync(_admin, typeof(Merkmaldefinition), m.Id, m.Version)));
        m = K(x => { x.Auswahlwerte = "Rot"; x.Aktiv = false; }); await _dienst.SpeichernAsync(_admin, m); // Unbenutztes darf weg, Stilllegen geht immer
        Assert.Empty(Eigenmerkmale.Felder(await _dienst.ProjektAsync(_admin, _projekt), typeof(Raum))); Assert.Equal("Rot", Eigenmerkmale.Lesen(await _dienst.RaumAsync(_admin, _raum.Id), "ZoneJeRaum"));
        await Setzen(_admin, "ZoneJeRaum", null); await _dienst.LoeschenAsync(_admin, typeof(Merkmaldefinition), m.Id, m.Version);
        Assert.Empty((await _dienst.ProjektAsync(_admin, _projekt)).Merkmale);
    }

    [Fact]
    public async Task ProjektMitMerkmalen_LaesstSichLoeschen()
    {
        await M("Last", Merkmalart.Zahl); await Setzen(_admin, "Last", 1m); var p = await _dienst.ProjektAsync(_admin, _projekt);
        Assert.Equal(1, (await _dienst.LoeschvorschauAsync(_admin, typeof(Projekt), _projekt))[nameof(Merkmaldefinition)]);
        await _dienst.LoeschenAsync(_admin, typeof(Projekt), _projekt, p.Version); Assert.Empty(await _dienst.ProjekteAsync(_admin));
    }
}
