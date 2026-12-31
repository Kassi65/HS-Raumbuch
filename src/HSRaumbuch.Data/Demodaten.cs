using HubeSoft.Raumbuch.Fachlogik;
using HubeSoft.Raumbuch.Modell;

namespace HubeSoft.Raumbuch.Daten;

/// <summary>Frei erfundenes Beispielprojekt „Musterhaus“. Enthält keine Daten realer Projekte oder Personen.</summary>
public static class Demodaten
{
    public static async Task<int> AnlegenAsync(Raumbuchdienst dienst, Nutzer admin)
    {
        var projekt = new Projekt { Nummer = "P-0001", Name = "Musterhaus Beispielstadt", Bauherr = "Beispiel GmbH", Unvorhergesehenes = 5, Strasse = "Musterstraße 1", Plz = "12345", Ort = "Beispielstadt" };
        await dienst.SpeichernAsync(admin, projekt);
        var geb = new Gebaeude { ProjektId = projekt.Id, Kurz = "A", Name = "Hauptgebäude", Strasse = "Musterstraße 1", Plz = "12345", Ort = "Beispielstadt" };
        await dienst.SpeichernAsync(admin, geb);
        Geschoss G(string k, string n, int h) => new() { GebaeudeId = geb.Id, Kurz = k, Name = n, HoehenlageMm = h };
        var (ug, eg, og) = (G("UG", "Untergeschoss", -3200), G("EG", "Erdgeschoss", 0), G("OG1", "1. Obergeschoss", 3500));
        var (nord, sued) = (new Bereich { GebaeudeId = geb.Id, Kurz = "1", Name = "Nordflügel" }, new Bereich { GebaeudeId = geb.Id, Kurz = "2", Name = "Südflügel" });
        var buero = new Raumtyp { ProjektId = projekt.Id, Name = "Büro Standard", Nutzungsart = "Büro", Flaechenart = Flaechenart.NUF2, MinFlaeche = 12, MinHoeheMm = 2500, MinTempWinter = 20, MaxTempSommer = 26,
            MinLuftwechsel = 2, MinSchalldaemmung = 42, MinBeleuchtung = 500, MinSteckdosen = 6, MinDatenanschluesse = 2, MaxNachhallzeit = 0.8m, MaxSchallpegel = 40, MussBarrierefrei = true, Kostenkennwert = 3200 };
        var labor = new Raumtyp { ProjektId = projekt.Id, Name = "Labor", Nutzungsart = "Labor", Flaechenart = Flaechenart.NUF3, MinFlaeche = 25, MinHoeheMm = 3000, MinTempWinter = 21, MaxTempSommer = 25, MussKuehlung = true, MinLuftwechsel = 8, MinBeleuchtung = 500, MinSteckdosen = 16, MinDatenanschluesse = 4, Kostenkennwert = 5400 };
        // Eigene Merkmale, wie sie ein Auftraggeber über die festen Felder hinaus verlangen könnte
        await dienst.AlleSpeichernAsync(admin, [
            new Merkmaldefinition { ProjektId = projekt.Id, Name = "Nutzlast", Kennung = "Nutzlast", Art = Merkmalart.Zahl, Einheit = "kN/m²", Vergleich = Merkmalvergleich.Mindestens, Reihenfolge = 1, IfcSatz = "AIA_Raum", IfcName = "Nutzlast" },
            new Merkmaldefinition { ProjektId = projekt.Id, Name = "Sprachalarmierung", Kennung = "Sprachalarmierung", Art = Merkmalart.JaNein, Fach = Fachbereich.ELT, Vergleich = Merkmalvergleich.Gleich, Reihenfolge = 2 },
            new Merkmaldefinition { ProjektId = projekt.Id, Name = "Reinigungsrevier", Kennung = "Reinigungsrevier", Art = Merkmalart.Auswahl, Auswahlwerte = "Nord\nSüd\nTechnik", Reihenfolge = 3 }]);
        Eigenmerkmale.Schreiben(buero, "Nutzlast", 2m); Eigenmerkmale.Schreiben(labor, "Nutzlast", 5m); Eigenmerkmale.Schreiben(labor, "Sprachalarmierung", true);
        await dienst.AlleSpeichernAsync(admin, [ug, eg, og, nord, sued, buero, labor]);
        // Treppenhaus über alle Geschosse: Vorgaben und Rauchabzug stehen einmal an der Einheit, Flächen und Istwerte an den Räumen
        var treppe = new Raumeinheit { GebaeudeId = geb.Id, Kurz = "TH-01", Name = "Treppenhaus Nord", Art = Raumeinheitsart.Treppenhaus, SollBrandschutz = "F 90", MinBeleuchtung = 100, MinTempWinter = 12, SollRauchableitung = "Oberste Stelle", Rauchableitung = "Oberste Stelle", MinRauchquerschnitt = 1, Rauchquerschnitt = 1.2m };
        await dienst.SpeichernAsync(admin, treppe);
        await PreiseAsync(dienst, admin, projekt.Id);
        await dienst.AlleSpeichernAsync(admin, [new Bedarf { ProjektId = projekt.Id, RaumtypId = buero.Id, Anzahl = 12, SollFlaeche = 15 }, new Bedarf { ProjektId = projekt.Id, RaumtypId = labor.Id, GebaeudeId = geb.Id, Anzahl = 1, SollFlaeche = 40 }]);

        var alle = new List<Datensatz>();
        var tueren = new List<(string Nr, Wand A, Wand? B, int Breite, string? Schutz)>();

        (Raum Raum, Wand N, Wand O, Wand S, Wand W) R(string nr, string name, string nutzung, Flaechenart art, Geschoss ge, Bereich be, int l, int b, int h, string boden, Action<Raum>? mehr = null)
        {
            var r = new Raum { GebaeudeId = geb.Id, GeschossId = ge.Id, BereichId = be.Id, Nummer = nr, Bezeichnung = name, Nutzungsart = nutzung, Flaechenart = art, HoeheMm = h,
                Flaeche = Math.Round(l / 1000m * b / 1000m, 2), Bodenaufbau = boden, Deckenaufbau = "DA B 51", Bodenfarbe = "RAL 7035", Deckenfarbe = "RAL 9010", Brandschutz = "F 30", Mindestschutzart = "IP20",
                TempWinter = 20, TempSommer = 26, Luftwechsel = 2, Barrierefrei = true, Rollstuhlgerecht = true, BewegungsflaecheMm = 1500, Reinigungsart = "Konventionell" };
            Eigenmerkmale.Schreiben(r, "Reinigungsrevier", art == Flaechenart.TF ? "Technik" : be == nord ? "Nord" : "Süd");
            mehr?.Invoke(r); alle.Add(r);
            Wand Wa(string n, int laenge, string aufbau) { var w = new Wand { Raum = r, Nummer = n, LaengeMm = laenge, HoeheMm = h, DickeMm = aufbau.Contains('T') ? 125 : 240, Aufbau = aufbau, Farbe = "RAL 9010", Aussenwand = n == "S" && nutzung == "Labor" }; alle.Add(w); return w; }
            return (r, Wa("N", l, "WA M 53"), Wa("O", b, "WA T 33"), Wa("S", l, "WA M 53"), Wa("W", b, "WA T 33"));
        }
        void Fen(Raum r, Wand w, int nr, int b, int h) => alle.Add(new Fenster { Wand = w, Nummer = $"{r.Nummer}.{nr}", BreiteMm = b, HoeheMm = h, BruestungMm = 900, Fensterart = "Dreh-Kipp", Glastyp = "3-fach", GlasdickeMm = 44, UWert = 0.9m, GWert = 0.5m,
            Rahmenmaterial = "Holz-Aluminium", Waermegedaemmt = true, BankInnenMaterial = "Naturstein", BankInnenLaengeMm = b + 100, BankInnenTiefeMm = 250, BankInnenDickeMm = 30, Einbruchschutz = "RC 2", Magnetkontakte = 1 });
        void Leu(Raum r, string art, int n, int lx, string montage = "Decken-Anbauleuchte") => alle.Add(new Leuchte { Raum = r, Art = art, Anzahl = n, Beleuchtungsstaerke = lx, Montage = montage, Leuchtmittel = "LED", LeuchtmittelAnzahl = 1, LeistungJeLeuchtmittel = 36, Schutzart = "IP20" });
        void Elt(Raum r, string art, int n) => alle.Add(new Elektroanschluss { Raum = r, Art = art, Anzahl = n, Montage = "Unterputz Trockenbauwand", Schutzart = "IP20", Spannung = 230, Stromversorgung = "Normalnetz (NN)" });
        void Dat(Raum r, string art, int n) => alle.Add(new Datenanschluss { Raum = r, Art = art, Anzahl = n, Montage = "Unterputz Trockenbauwand", Netz = "LAN" });
        void Mel(Raum r) => alle.Add(new Brandmelder { Raum = r, Art = "optischer Melder", Anzahl = 1, InBetriebAb = r.Nummer == "U.1.1" ? null : new DateOnly(2026, 3, 1), WartungsintervallTage = 365 });

        var flurEg = R("0.1.1", "Flur", "Flur", Flaechenart.VF, eg, nord, 18000, 2200, 2800, "BA B 021", r => { r.Rutschfestigkeit = "R 9"; r.Brandschutz = "F 90"; });
        Leu(flurEg.Raum, "LED-Panel", 6, 150); Elt(flurEg.Raum, "Einfach-Steckdose", 4); Mel(flurEg.Raum);
        alle.Add(new Brandmelder { Raum = flurEg.Raum, Art = "Handmelder", Anzahl = 2 });
        for (var i = 0; i < 10; i++)
        {
            var b = R($"0.1.{i + 2}", i == 9 ? "Besprechung" : $"Büro {i + 1}", i == 9 ? "Besprechung" : "Büro", i == 9 ? Flaechenart.NUF2 : Flaechenart.NUF2, eg, nord, i == 9 ? 6000 : 3600, 5000, 2800, "BA B 024",
                r => { r.Raumtyp = null; r.RaumtypId = i == 9 ? null : buero.Id; r.Arbeitsplaetze = i == 9 ? 0 : 2; r.Schalldaemmung = i == 4 ? 37 : 42; r.Waermebedarf = 900; r.Kuehllast = 700; r.Abluft = 100;
                    // Büro 1 erfüllt alles, bei den übrigen ist der Schallschutz noch offen; der Besprechungsraum hat ein eigenes Soll statt eines Raumtyps
                    if (i == 0) { r.Nachhallzeit = 0.7m; r.Schallpegel = 35; Eigenmerkmale.Schreiben(r, "Nutzlast", 2.5m); }
                    if (i == 9) { r.MinFlaeche = 35; r.MinSteckdosen = 8; } });
            // Wie im Modell Musterhaus.ifc: Büros 1 bis 5 südlich des Flurs, 6 bis 9 nördlich, die Besprechung an seinem Ostende
            var (aussen, tuer, flur) = i switch { < 5 => (b.S, b.N, flurEg.S), < 9 => (b.N, b.S, flurEg.N), _ => (b.S, b.W, flurEg.O) };
            aussen.Aussenwand = true; if (i == 9) b.N.Aussenwand = b.O.Aussenwand = true;
            Fen(b.Raum, aussen, 1, 1400, 1500); if (i % 3 == 0) Fen(b.Raum, i == 9 ? b.O : aussen, 2, 1800, 1500);
            Leu(b.Raum, "LED-Panel", 4, 500); Elt(b.Raum, "Doppel-Steckdose", i == 6 ? 2 : 4); Elt(b.Raum, "Taster", 1); Dat(b.Raum, "1 Anschlussdose mit 2 x RJ 45", 2); Mel(b.Raum);
            alle.Add(new Heizkoerper { Wand = aussen, Hersteller = "Muster-Heiztechnik", Modell = "Typ 22", LaengeMm = 1200, HoeheMm = 600, TiefeMm = 102, Leistung = 1150, Farbe = "RAL 9016", VoreinstellungThermostat = 4 });
            tueren.Add(($"T 0.{i + 1}", flur, tuer, 1010, i == 9 ? "T 30" : null));
        }
        var wc = R("0.2.1", "WC barrierefrei", "Sanitär", Flaechenart.NUF7, eg, sued, 2400, 2200, 2600, "BA B 022", r => { r.Rutschfestigkeit = "R 10"; r.Mindestschutzart = "IP44"; r.Luftwechsel = 6; r.Abluft = 90; r.Reinigungsart = "Desinfektion"; });
        Leu(wc.Raum, "Downlight", 3, 200, "Einbauleuchte");
        alle.Add(new Sanitaerobjekt { Wand = wc.N, Art = "WC barrierefrei", Hersteller = "Muster-Sanitär", Material = "Keramik", Farbe = "weiß" });
        alle.Add(new Sanitaerobjekt { Wand = wc.O, Art = "Waschtisch", Hersteller = "Muster-Sanitär", Material = "Keramik", Farbe = "weiß" });
        alle.Add(new Entnahmestelle { Raum = wc.Raum, Art = "Waschtischarmatur", Warmwasser = true, SpuelintervallTage = 3, LetzteSpuelung = new DateOnly(2026, 1, 5) });
        tueren.Add(("T 0.20", flurEg.N, wc.S, 1010, null));

        var flurOg = R("1.1.1", "Flur", "Flur", Flaechenart.VF, og, nord, 12000, 2200, 3000, "BA B 021", r => r.Brandschutz = "F 90");
        Leu(flurOg.Raum, "LED-Panel", 4, 150); Mel(flurOg.Raum);
        var lab = R("1.1.2", "Labor", "Labor", Flaechenart.NUF3, og, nord, 7200, 6000, 3200, "BA B 021", r =>
        {
            r.RaumtypId = labor.Id; r.Luftwechsel = 8; r.Abluft = 1150; r.Raumdruck = -15; r.Mindestschutzart = "IP44"; r.Laborsicherheitsstufe = "S 1"; r.TempWinter = 21; r.TempSommer = 24; r.Kuehlung = true;
            Eigenmerkmale.Schreiben(r, "Nutzlast", 3.5m); Eigenmerkmale.Schreiben(r, "Sprachalarmierung", true);
            r.Zulufttemperatur = 18; r.ZuluftAuslass = "Drallauslass"; r.ZuluftAuslassAnzahl = 4; r.ZuluftAuslassDurchmesserMm = 400; r.Absaugung = "Laborabzug"; r.AbsaugungVolumen = 600;
        });
        Fen(lab.Raum, lab.S, 1, 2400, 1800); Leu(lab.Raum, "Reinraum-Leuchte", 8, 750, "Einbauleuchte"); Elt(lab.Raum, "Doppel-Steckdose", 10); Elt(lab.Raum, "CEE-Kraftsteckdose 16A", 2); Elt(lab.Raum, "Not-Aus-Taster", 1);
        Dat(lab.Raum, "2 x RJ 45", 4); Mel(lab.Raum);
        foreach (var m in new[] { "Druckluft", "VE-Wasser", "Kaltwasser", "Warmwasser", "Notdusche" }) alle.Add(new Medienanschluss { Wand = lab.O, Art = m, Nennweite = "DN 15" });
        alle.Add(new Entwaesserung { Raum = lab.Raum, Art = "Bodeneinlauf", Nennweite = "DN 70", DurchmesserMm = 150, Material = "Edelstahl" });
        alle.Add(new Entnahmestelle { Raum = lab.Raum, Art = "Notdusche", SpuelintervallTage = 30 });
        var abzug = new Ausstattung { Raum = lab.Raum, Bezeichnung = "Laborabzug", Hersteller = "Muster-Labortechnik", Typ = "LA 1500", Inventarnummer = "INV-1001", InBetriebAb = new DateOnly(2025, 3, 1), WartungsintervallTage = 365 };
        alle.Add(abzug); alle.Add(new Wartung { Ausstattung = abzug, Datum = new DateOnly(2026, 2, 20), Beschreibung = "Funktionsprüfung", Firma = "Muster-Service", Kosten = 180 });
        tueren.Add(("T 1.1", flurOg.S, lab.N, 1010, "T 30 RS"));
        var technik = R("U.1.1", "Technikraum", "Technik", Flaechenart.TF, ug, nord, 8000, 6000, 2900, "BA B 011", r => { r.Barrierefrei = r.Rollstuhlgerecht = false; r.Brandschutz = "F 90 A"; r.Mindestschutzart = "IP44"; r.Luftvorgabe = Luftvorgabe.Volumenstrom; r.Luftwechsel = null; r.Zuluft = 420; r.Abluft = 420; r.TempWinter = 10; r.TempSommer = 35; });
        Leu(technik.Raum, "LED-Lichtband", 4, 300); Elt(technik.Raum, "NSHV", 1); Mel(technik.Raum);
        tueren.Add(("T U.1", technik.N, null, 1010, "T 30")); // fehlt absichtlich im Modell Musterhaus.ifc, damit die Modellansicht einen Unterschied zeigt

        // Im Erdgeschoss ist alles erfüllt, im Obergeschoss weicht der Brandschutz ab, im Untergeschoss ist er noch offen
        foreach (var (ge, hoehe, schutz) in new[] { (ug, 2900, null), (eg, 2800, "F 90"), (og, 3000, "F 30") })
        {
            var r = Raumeinheiten.Erzeugen(treppe, [(ge, Raumeinheiten.Nummer(treppe, ge))])[0];
            (r.BereichId, r.Flaeche, r.HoeheMm, r.Bodenaufbau, r.TempWinter, r.Brandschutz) = (nord.Id, 12.5m, hoehe, "BA B 021", 15, schutz);
            alle.Add(r); Leu(r, "LED-Panel", 1, 150, "Wand-Anbauleuchte");
        }
        var rauch = new Ausstattung { RaumeinheitId = treppe.Id, Bezeichnung = "Rauchabzugsanlage", Hersteller = "Muster-Rauchabzug", Typ = "RA 120", Inventarnummer = "INV-2001", InBetriebAb = new DateOnly(2025, 11, 3), WartungsintervallTage = 365 };
        alle.Add(rauch); alle.Add(new Wartung { Ausstattung = rauch, Datum = new DateOnly(2026, 10, 12), Beschreibung = "Funktionsprüfung mit Auslösung in allen Geschossen", Firma = "Muster-Service", Kosten = 240 });

        foreach (var (nr, a, b, breite, schutz) in tueren)
        {
            var t = new Tuer { GebaeudeId = geb.Id, Nummer = nr, BreiteMm = breite, HoeheMm = 2135, Oeffnungsart = "1-flg.", Schlagrichtung = "DIN-rechts", Tuertyp = schutz is null ? "Normal" : "Brandschutz", Material = "Holz", DickeMm = 40, Farbe = "RAL 9010",
                Zargentyp = "Umfassungszarge", Zargenmaterial = "Stahl", Bandqualitaet = "Objekt", Bandanzahl = 2, Beschlagsart = "Drückergarnitur", Beschlagsmaterial = "Edelstahl", Brandschutz = schutz, Einbruchschutz = "keiner",
                InBetriebAb = schutz is null ? null : new DateOnly(2025, 11, 3), WartungsintervallTage = schutz is null ? null : 365 };
            alle.Add(t);
            alle.Add(new Tuerseite { Tuer = t, Wand = a, Nutzungsrelevant = true, AbstandMm = b is null ? 3500 : null });
            if (b is not null) alle.Add(new Tuerseite { Tuer = t, Wand = b, Bandseite = true, Zugangskontrolle = nr == "T 1.1" ? "Kartenleser" : "keine" });
        }
        // Drei Planungsstände, damit der Vergleich etwas zeigt: erst schmale Fenster, dann breitere, zuletzt mit Sonnenschutz
        var breit = alle.OfType<Fenster>().Where(f => f.BreiteMm == 1800).ToList(); foreach (var f in breit) f.BreiteMm = 1200;
        await dienst.AlleSpeichernAsync(admin, alle);
        await dienst.StandSpeichernAsync(admin, projekt.Id, "Vorentwurf", DateTime.UtcNow.AddDays(-160));
        foreach (var f in breit) f.BreiteMm = 1800;
        await dienst.AlleSpeichernAsync(admin, breit);
        await dienst.StandSpeichernAsync(admin, projekt.Id, "Entwurf", DateTime.UtcNow.AddDays(-90));
        var sonne = alle.OfType<Fenster>().Where(f => f.Wand!.Raum!.Nummer.StartsWith("0.", StringComparison.Ordinal)).ToList(); foreach (var f in sonne) f.Sonnenschutz = "Raffstore elektrisch";
        await dienst.AlleSpeichernAsync(admin, sonne);
        await BaustelleAsync(dienst, admin, projekt.Id);
        return projekt.Id;
    }

    /// <summary>Bauablauf im Erdgeschoss: ein Raum fertig abgenommen, mehrere ausgeführt, dazu erfundene Mängel.</summary>
    private static async Task BaustelleAsync(Raumbuchdienst dienst, Nutzer admin, int projekt)
    {
        var raeume = (await dienst.RaeumeAsync(admin, projekt)).Where(r => r.Nummer.StartsWith("0.", StringComparison.Ordinal)).ToList();
        var punkte = (await dienst.KatalogAsync()).Where(k => k.Art == "Pruefpunkt").ToLookup(k => k.Gewerk);
        // Termine laufen relativ zu heute; „Heizung“ liegt absichtlich im Verzug
        var heute = DateOnly.FromDateTime(DateTime.Today); var plan = new Dictionary<string, (int Ab, int Tage)>
        {
            [Baustelle.Mauerwerk] = (-84, 18), [Baustelle.Fensterbau] = (-10, 16), [Baustelle.Trockenbau] = (-62, 20), [Baustelle.Heizung] = (-40, 34), [Baustelle.Lueftung] = (-14, 21), [Baustelle.Sanitaer] = (-7, 21), [Baustelle.Estrich] = (-30, 10),
            [Baustelle.Elektro] = (-12, 28), [Baustelle.It] = (14, 14), [Baustelle.Decken] = (10, 14), [Baustelle.Maler] = (21, 14), [Baustelle.Bodenbelag] = (32, 12), [Baustelle.Tueren] = (40, 8), [Baustelle.Brandmeldetechnik] = (24, 10)
        };
        var staende = raeume.SelectMany(r => Baustelle.Vorschlag(r).Select(g => plan.TryGetValue(g, out var t) ? new Raumstand { RaumId = r.Id, Gewerk = g, SollBeginn = heute.AddDays(t.Ab), SollEnde = heute.AddDays(t.Ab + t.Tage) } : new() { RaumId = r.Id, Gewerk = g })).ToList();
        await dienst.AlleSpeichernAsync(admin, [.. staende]);
        var tag = new DateOnly(2026, 2, 2); var l = new List<Datensatz>();
        foreach (var s in staende)
        {
            var nummer = raeume.First(r => r.Id == s.RaumId).Nummer; var fertig = nummer == "0.1.2";
            if (!fertig && s.Gewerk is not (Baustelle.Mauerwerk or Baustelle.Trockenbau or Baustelle.Estrich)) continue;
            foreach (var p in fertig || s.Gewerk == Baustelle.Mauerwerk ? punkte[s.Gewerk] : []) l.Add(new Pruefergebnis { RaumId = s.RaumId, Gewerk = s.Gewerk, Pruefpunkt = p.Schluessel });
            s.Stand = Baustand.Ausgefuehrt; s.AusgefuehrtAm = tag; l.Add(s);
        }
        await dienst.AlleSpeichernAsync(admin, l);
        foreach (var s in staende.Where(s => raeume.First(r => r.Id == s.RaumId).Nummer == "0.1.2" || s.Gewerk == Baustelle.Mauerwerk)) { s.Stand = Baustand.Abgenommen; s.AbgenommenAm = tag.AddDays(14); }
        await dienst.AlleSpeichernAsync(admin, [.. staende.Where(s => s.Stand == Baustand.Abgenommen)]);
        int R(string nr) => raeume.First(r => r.Nummer == nr).Id;
        await dienst.AlleSpeichernAsync(admin, [
            new Mangel { RaumId = R("0.1.3"), Gewerk = Baustelle.Trockenbau, Beschreibung = "Durchführung über der Tür nicht geschlossen", Wesentlich = true, Firma = "Muster-Ausbau", Frist = new DateOnly(2026, 3, 1) },
            new Mangel { RaumId = R("0.1.3"), Gewerk = Baustelle.Trockenbau, Beschreibung = "Fuge an der Ostwand nachspachteln", Firma = "Muster-Ausbau", Status = Mangelstatus.Behoben },
            new Mangel { RaumId = R("0.1.5"), Gewerk = Baustelle.Estrich, Beschreibung = "Randstreifen fehlt an der Westwand", Firma = "Muster-Estrich", Status = Mangelstatus.Geprueft }]);
    }

    /// <summary>Frei erfundene Preise, damit die Kostenseite etwas zeigt. Einige Bauteile bleiben absichtlich ohne Preis.
    /// Eine vorhandene zentrale Preisliste bleibt unberührt; sie überdauert auch das Löschen des Beispielprojekts.</summary>
    private static async Task PreiseAsync(Raumbuchdienst dienst, Nutzer admin, int projekt)
    {
        const string hinweis = "Beispielpreis, frei erfunden";
        var l = new List<Datensatz>(); int?[] ziele = (await dienst.ZentralpreiseAsync(admin)).Count == 0 ? [null, projekt] : [projekt];
        void P(Preisart art, string? schluessel, string bezeichnung, string kg, decimal preis, Einheit einheit = Einheit.Stueck, Zaehlweise zaehl = Zaehlweise.JeRaumseite, string? gewerk = null, string? lang = null)
        {
            foreach (var p in ziele) l.Add(new Preisposition { ProjektId = p, Bauteilart = art, Schluessel = schluessel, Bezeichnung = bezeichnung, Kostengruppe = kg, Einheitspreis = preis, Einheit = einheit, Zaehlweise = zaehl, Preisstand = new DateOnly(2026, 1, 1), Bemerkung = hinweis, Gewerk = gewerk, Langtext = lang });
        }
        P(Preisart.Wand, "WA M 53", "Mauerwerk 24 cm", "341", 96, Einheit.M2, Zaehlweise.GeteiltesBauteil);
        P(Preisart.Wand, "WA M 53", "Putz und Anstrich", "345", 31.5m, Einheit.M2, gewerk: Baustelle.Maler, lang: "Innenputz einlagig, Oberfläche geglättet, einschließlich Eckschutz.\nZweimaliger Anstrich mit Dispersionsfarbe, Farbton nach Raumbuch.");
        P(Preisart.Wand, "WA T 33", "Ständerwand beplankt", "342", 74, Einheit.M2, Zaehlweise.GeteiltesBauteil);
        P(Preisart.Wand, "WA T 33", "Spachteln und Anstrich", "345", 14.8m, Einheit.M2, gewerk: Baustelle.Maler);
        P(Preisart.Boden, "BA B 024", "Estrich und Teppich", "353", 78, Einheit.M2);
        P(Preisart.Boden, "BA B 021", "Estrich und Belag", "353", 92, Einheit.M2);
        P(Preisart.Boden, null, "Bodenaufbau allgemein", "353", 65, Einheit.M2);
        P(Preisart.Decke, null, "Deckenbekleidung", "354", 48, Einheit.M2);
        P(Preisart.Sockel, null, "Sockelleiste", "353", 11.2m, Einheit.M);
        P(Preisart.Fenster, null, "Fenster Holz-Aluminium", "334", 780, Einheit.M2);
        P(Preisart.Sonnenschutz, "Raffstore elektrisch", "Raffstore mit Motor", "338", 640);
        P(Preisart.Tuer, "Normal", "Türblatt mit Beschlag", "344", 420); P(Preisart.Tuer, "Normal", "Stahlzarge", "344", 260);
        P(Preisart.Tuer, "Brandschutz", "Brandschutztür T 30 komplett", "344", 1450);
        P(Preisart.Heizkoerper, null, "Heizkörper mit Ventil", "423", 520);
        P(Preisart.Leuchte, "LED-Panel", "LED-Panel", "445", 185); P(Preisart.Leuchte, "Downlight", "Downlight", "445", 95);
        P(Preisart.Elektroanschluss, null, "Anschlussdose mit Leitung", "444", 68); P(Preisart.Datenanschluss, null, "Datenanschluss", "457", 145); P(Preisart.Brandmelder, null, "Brandmelder", "456", 210);
        P(Preisart.Sanitaerobjekt, null, "Sanitärobjekt mit Armatur", "412", 890); P(Preisart.Ausstattung, "Laborabzug", "Laborabzug", "474", 12500);
        P(Preisart.Ausstattung, "Rauchabzugsanlage", "Rauchabzugsanlage mit Auslösetastern", "456", 6800);
        await dienst.AlleSpeichernAsync(admin, l);
    }
}
