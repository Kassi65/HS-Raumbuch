using System.Globalization;
using ClosedXML.Excel;
using HubeSoft.Raumbuch.Fachlogik;
using HubeSoft.Raumbuch.Modell;

namespace HubeSoft.Raumbuch.Ausgabe;

public enum Importart { Neu, Geaendert, Unveraendert, Fehler }

public sealed record Importzeile(string Blatt, int Zeile, Importart Art, string Titel, IReadOnlyList<string> Einzelheiten, Datensatz? Satz)
{
    /// <summary>Zu speichernder Satz. Fehlerhafte und unveränderte Zeilen haben nie einen, die Übernahme speichert alles, was hier steht.</summary>
    public Datensatz? Satz { get; } = Art is Importart.Neu or Importart.Geaendert ? Satz : null;
}

/// <summary>
/// Liest eine ausgefüllte Vorlage und vergleicht sie mit dem aktuellen Stand. Gespeichert wird hier nichts:
/// Das Ergebnis ist die Vorschau, gespeichert werden danach alle Sätze gemeinsam oder keiner.
/// Fehlende Spalten bleiben unberührt, eine geleerte Zelle leert das Feld.
/// </summary>
public static class Import
{
    public static List<Importzeile> Lesen(Stream datei, Projektdaten d, Func<Datensatz, Datensatz> klon)
    {
        XLWorkbook wb;
        try { wb = new XLWorkbook(datei); } catch (Exception) { throw new InvalidDataException("I_DateiUngueltig"); }
        using (wb)
        {
            var ergebnis = new List<Importzeile>();
            var gefunden = false;
            var raeume = d.Raeume.ToDictionary(r => (Gebaeude: r.GebaeudeId, r.Nummer.ToUpperInvariant()));
            var waende = d.Raeume.SelectMany(r => r.Waende.Select(w => (r, w))).ToDictionary(x => (x.r, x.w.Nummer.ToUpperInvariant()), x => x.w);
            var tueren = d.Tueren.ToDictionary(t => (Gebaeude: t.GebaeudeId, t.Nummer.ToUpperInvariant()));
            // Wartungen finden ihr Bauteil über Art und Namen im Raum, Türen über ihre Nummer im Gebäude
            var geraete = d.Raeume.SelectMany(r => r.Ausstattungen.Concat<Datensatz>(r.Brandmelder).Concat(r.Waende.SelectMany(w => w.Heizkoerper)).Select(a => (Ort: (Datensatz)r, a)))
                .Concat(d.Einheiten.SelectMany(e => e.Ausstattungen.Select(a => (Ort: (Datensatz)e, a: (Datensatz)a))))
                .ToLookup(x => (x.Ort, x.a.GetType(), Fristen.Name(x.a, d.Werte).ToUpperInvariant()), x => x.a).ToDictionary(g => g.Key, g => g.First());

            var einheiten = d.Projekt.Gebaeude.SelectMany(g => g.Raumeinheiten).ToDictionary(e => (Gebaeude: e.GebaeudeId, e.Kurz.ToUpperInvariant()));
            var kennzeichen = Kennzeichnung.Alle(d).Select(k => k.Kennzeichen).OfType<string>().ToHashSet(StringComparer.Ordinal);

            foreach (var liste in Liste.Fuer(d.Kosten).Where(l => l.Importierbar))
            {
                var ws = wb.Worksheets.FirstOrDefault(w => w.Cell(1, 1).GetString() == "#" + liste.Name);
                if (ws is null) continue;
                gefunden = true;
                var felder = Eigenmerkmale.Alle(d.Projekt, liste.Typ).Where(f => d.Kosten || !f.Angaben.Kosten).ToList();
                var spalten = new Dictionary<string, int>();
                for (var c = 3; c <= (ws.LastColumnUsed()?.ColumnNumber() ?? 2); c++) if (ws.Cell(1, c).GetString() is { Length: > 0 } s) spalten.TryAdd(s, c);
                var vorhanden = liste.Zeilen(d).DistinctBy(z => z.Satz.Id).ToDictionary(z => z.Satz.Id);
                var gesehen = new HashSet<int>();
                for (var zeile = Excel.Kopfzeile + 1; zeile <= (ws.LastRowUsed()?.RowNumber() ?? 0); zeile++)
                {
                    if (spalten.Values.All(c => ws.Cell(zeile, c).IsEmpty())) continue;
                    var fehler = new List<string>();
                    string? Text(string sp) => spalten.TryGetValue(sp, out var c) && ws.Cell(zeile, c).GetFormattedString(CultureInfo.CurrentCulture).Trim() is { Length: > 0 } t ? t : null;

                    Datensatz? alt = null; Datensatz satz;
                    if (ws.Cell(zeile, 1).GetString() is { Length: > 0 } idText)
                    {
                        if (!int.TryParse(idText, out var id) || !vorhanden.TryGetValue(id, out var v) || !gesehen.Add(id)) { ergebnis.Add(new(liste.Titel, zeile, Importart.Fehler, Text("Nummer") ?? "", [Texte.F("I_IdFehlt", idText)], null)); continue; }
                        alt = v.Satz;
                        if (ws.Cell(zeile, 2).GetString() != alt.Version.ToString(CultureInfo.InvariantCulture)) fehler.Add(Texte.T("I_Geaendert"));
                        satz = klon(alt);
                    }
                    else satz = (Datensatz)Activator.CreateInstance(liste.Typ)!;

                    Zuordnen(satz, alt is null, Text, spalten.ContainsKey, fehler);
                    foreach (var f in felder)
                    {
                        if (!spalten.TryGetValue(f.Name, out var c)) continue;
                        var zelle = ws.Cell(zeile, c);
                        if (Wert(f, zelle, d.Werte, out var w))
                        {
                            // Geleerte Zellen: Felder ohne „leer“ behalten beim Anlegen ihre Vorgabe
                            if (w is null && !f.Leerbar) { if (f.Typ == typeof(bool)) f.Schreiben(satz, false); }
                            else f.Schreiben(satz, w);
                        }
                        else fehler.Add($"{f.Titel(liste.Typ)}: „{zelle.GetString()}“ – {Texte.T(f.IstZahl ? "Pruef_Zahl" : f.Typ == typeof(DateOnly) ? "Pruef_Datum" : "Pruef_Ungueltig")}");
                    }
                    fehler.AddRange(felder.Where(f => f.Merkmal is not null).Select(f => (f, m: Eigenmerkmale.Pruefen(f.Merkmal!, f.Lesen(satz)))).Where(x => x.m is not null).Select(x => $"{x.f.Titel(liste.Typ)}: {Texte.F(x.m!.Schluessel, x.m.Werte)}"));
                    fehler.AddRange(Pruefung.Pruefen(satz).Select(p => $"{Texte.Feld(liste.Typ, p.Feld)}: {Texte.F(p.Schluessel, p.Werte)}"));

                    var titel = Titel(satz) is { Length: > 0 } tt ? tt : Text("Raumtyp") ?? "";
                    if (satz is Raumeinheit e0 && fehler.Count == 0)
                    {
                        if (alt is Raumeinheit a) einheiten.Remove((a.GebaeudeId, a.Kurz.ToUpperInvariant()));
                        if (!einheiten.TryAdd((e0.GebaeudeId, e0.Kurz.ToUpperInvariant()), alt as Raumeinheit ?? e0)) fehler.Add($"{Texte.T("F_Kurz")}: {Texte.T("Pruef_Doppelt")}");
                    }
                    if (satz is Raum r && fehler.Count == 0)
                    {
                        if (alt is Raum a) raeume.Remove((a.GebaeudeId, a.Nummer.ToUpperInvariant()));
                        if (!raeume.TryAdd((r.GebaeudeId, r.Nummer.ToUpperInvariant()), alt as Raum ?? r)) fehler.Add($"{Texte.T("F_Raum_Nummer")}: {Texte.T("Pruef_Doppelt")}");
                    }
                    if (satz is Tuer t0 && fehler.Count == 0)
                    {
                        if (alt is Tuer a) tueren.Remove((a.GebaeudeId, a.Nummer.ToUpperInvariant()));
                        if (!tueren.TryAdd((t0.GebaeudeId, t0.Nummer.ToUpperInvariant()), alt as Tuer ?? t0)) fehler.Add($"{Texte.T("F_Nummer")}: {Texte.T("Pruef_Doppelt")}");
                    }
                    if (satz is Wand w0 && alt is null && fehler.Count == 0 && !waende.TryAdd((w0.Raum!, w0.Nummer.ToUpperInvariant()), w0)) fehler.Add($"{Texte.T("F_Nummer")}: {Texte.T("Pruef_Doppelt")}");
                    if (satz is Ausstattung g0 && alt is null && fehler.Count == 0) geraete.TryAdd((g0.Raum ?? (Datensatz)g0.Raumeinheit!, typeof(Ausstattung), g0.Bezeichnung.ToUpperInvariant()), g0);

                    if (satz is IGekennzeichnet neu && fehler.Count == 0)
                    {
                        if (alt is IGekennzeichnet { Kennzeichen: { } bisher }) kennzeichen.Remove(bisher);
                        if (neu.Kennzeichen?.Trim() is { Length: > 0 } kz && !kennzeichen.Add(kz)) fehler.Add($"{Texte.T("F_Kennzeichen")}: {Texte.T("Pruef_Doppelt")}");
                    }

                    if (fehler.Count > 0) { ergebnis.Add(new(liste.Titel, zeile, Importart.Fehler, titel, fehler, null)); continue; }
                    if (alt is null) { ergebnis.Add(new(liste.Titel, zeile, Importart.Neu, titel, [], satz)); continue; }
                    var unterschiede = felder.Where(f => !Equals(f.Lesen(alt), f.Lesen(satz))).Select(f => $"{f.Titel(liste.Typ)}: {Anzeige(d.Werte.Text(f, f.Lesen(alt)))} → {Anzeige(d.Werte.Text(f, f.Lesen(satz)))}").ToList();
                    if (alt is Raum ra && satz is Raum rn)
                    {
                        if (ra.GeschossId != rn.GeschossId) unterschiede.Add($"{Texte.T("Typ_Geschoss")}: → {Text("Geschoss")}");
                        if (ra.BereichId != rn.BereichId) unterschiede.Add($"{Texte.T("Typ_Bereich")}: → {Anzeige(Text("Bereich"))}");
                        if (ra.RaumeinheitId != rn.RaumeinheitId || rn.Raumeinheit is not null) unterschiede.Add($"{Texte.T("Typ_Raumeinheit")}: → {Anzeige(Text("Raumeinheit"))}");
                        if (ra.RaumtypId != rn.RaumtypId) unterschiede.Add($"{Texte.T("Typ_Raumtyp")}: → {Anzeige(Text("Raumtyp"))}");
                    }
                    ergebnis.Add(new(liste.Titel, zeile, unterschiede.Count > 0 ? Importart.Geaendert : Importart.Unveraendert, titel, unterschiede, unterschiede.Count > 0 ? satz : null));
                }
            }
            return gefunden ? ergebnis : throw new InvalidDataException("I_BlattFehlt");

            Raumeinheit? Einheit(Gebaeude g, string t) => einheiten.GetValueOrDefault((g.Id, t.ToUpperInvariant())) ?? einheiten.Where(x => x.Key.Gebaeude == g.Id).Select(x => x.Value).FirstOrDefault(x => Gleich(x.Name, t));

            void Zuordnen(Datensatz satz, bool neu, Func<string, string?> text, Func<string, bool> hat, List<string> fehler)
            {
                if (!neu && satz is not Raum) return; // Bestehende Bauteile bleiben an ihrem Ort
                Gebaeude? g;
                if (satz is Preisposition pp) { pp.ProjektId = d.Projekt.Id; return; }
                if (satz is Bedarf be)
                {
                    be.ProjektId = d.Projekt.Id;
                    if (d.Projekt.Raumtypen.FirstOrDefault(x => Gleich(x.Name, text("Raumtyp"))) is { } typ) be.RaumtypId = typ.Id; else fehler.Add(Texte.F("I_VerweisFehlt", text("Raumtyp")));
                    if (text("Gebaeude") is { } gt) { if (d.Projekt.Gebaeude.FirstOrDefault(x => Gleich(x.Kurz, gt) || Gleich(x.Name, gt)) is { } gb) be.GebaeudeId = gb.Id; else fehler.Add(Texte.F("I_GebaeudeFehlt", gt)); }
                    return;
                }
                if (satz is Raum { Id: > 0 } da) g = d.Projekt.Gebaeude.First(x => x.Id == da.GebaeudeId);
                else
                {
                    var kurz = text("Gebaeude");
                    g = kurz is null && d.Projekt.Gebaeude.Count == 1 ? d.Projekt.Gebaeude[0] : d.Projekt.Gebaeude.FirstOrDefault(x => Gleich(x.Kurz, kurz) || Gleich(x.Name, kurz));
                    if (g is null) { fehler.Add(Texte.F("I_GebaeudeFehlt", kurz)); return; }
                }
                if (satz is Raum r)
                {
                    r.GebaeudeId = g.Id;
                    int? Verweis<T>(string spalte, IEnumerable<T> alle, Func<T, string> a, Func<T, string> b, int? bisher) where T : Datensatz
                    {
                        if (!hat(spalte)) return bisher;
                        if (text(spalte) is not { } t) return null;
                        if (alle.FirstOrDefault(x => Gleich(a(x), t) || Gleich(b(x), t)) is { } x) return x.Id;
                        fehler.Add(Texte.F("I_VerweisFehlt", t)); return bisher;
                    }
                    r.GeschossId = Verweis("Geschoss", g.Geschosse, x => x.Kurz, x => x.Name, r.GeschossId == 0 ? null : r.GeschossId) ?? 0;
                    if (r.GeschossId == 0 && fehler.Count == 0) fehler.Add($"{Texte.T("Typ_Geschoss")}: {Texte.T("Pruef_Pflicht")}");
                    r.BereichId = Verweis("Bereich", g.Bereiche, x => x.Kurz, x => x.Name, r.BereichId);
                    // Die Einheit kann auch weiter oben in derselben Datei neu angelegt sein; dann gibt es noch keine Id
                    if (hat("Raumeinheit"))
                    {
                        if (text("Raumeinheit") is not { } et) r.RaumeinheitId = null;
                        else if (Einheit(g, et) is not { } ez) fehler.Add(Texte.F("I_VerweisFehlt", et));
                        else if (ez.Id > 0) r.RaumeinheitId = ez.Id;
                        else r.Raumeinheit = ez;
                    }
                    r.RaumtypId = Verweis("Raumtyp", d.Projekt.Raumtypen, x => x.Name, x => x.Name, r.RaumtypId);
                    return;
                }
                if (satz is Raumeinheit einheit) { einheit.GebaeudeId = g.Id; return; }
                if (satz is Tuer tuer) { tuer.GebaeudeId = g.Id; return; }
                var bauteilart = text("Bauteilart") is { } ba ? new[] { typeof(Ausstattung), typeof(Heizkoerper), typeof(Tuer), typeof(Brandmelder) }.FirstOrDefault(x => Texte.Sprachen.Any(s => Gleich(Texte.In("Typ_" + x.Name, s), ba))) : typeof(Ausstattung);
                if (satz is Wartung && bauteilart is null) { fehler.Add(Texte.F("I_VerweisFehlt", text("Bauteilart"))); return; }
                if (satz is Wartung wt && bauteilart == typeof(Tuer))
                {
                    if (tueren.TryGetValue((g.Id, (text("Bauteil") ?? "").ToUpperInvariant()), out var t)) wt.Tuer = t; else fehler.Add(Texte.F("I_VerweisFehlt", text("Bauteil")));
                    return;
                }
                // Gemeinsame Ausstattung einer Raumeinheit steht in keinem Raum
                if ((satz is Ausstattung || satz is Wartung && bauteilart == typeof(Ausstattung)) && text("Raumeinheit") is { } gemeinsam)
                {
                    if (text("RaumNummer") is not null) { fehler.Add(Texte.T("Pruef_RaumOderEinheit")); return; }
                    if (Einheit(g, gemeinsam) is not { } ge) { fehler.Add(Texte.F("I_VerweisFehlt", gemeinsam)); return; }
                    if (satz is Ausstattung ga) ga.Raumeinheit = ge;
                    else if (geraete.TryGetValue((ge, typeof(Ausstattung), (text("Bauteil") ?? "").ToUpperInvariant()), out var a)) ((Wartung)satz).Ausstattung = (Ausstattung)a;
                    else fehler.Add(Texte.F("I_VerweisFehlt", text("Bauteil")));
                    return;
                }
                if (!raeume.TryGetValue((g.Id, (text("RaumNummer") ?? "").ToUpperInvariant()), out var raum)) { fehler.Add(Texte.F("I_RaumFehlt", text("RaumNummer"))); return; }
                if (satz is Ausstattung au) { au.Raum = raum; return; }
                if (satz is IRaumteil) { satz.GetType().GetProperty("Raum")!.SetValue(satz, raum); return; }
                if (satz is Wartung wa)
                {
                    if (!geraete.TryGetValue((raum, bauteilart!, (text("Bauteil") ?? "").ToUpperInvariant()), out var a)) { fehler.Add(Texte.F("I_VerweisFehlt", text("Bauteil"))); return; }
                    if (a is Ausstattung x1) wa.Ausstattung = x1; else if (a is Heizkoerper x2) wa.Heizkoerper = x2; else wa.Brandmelder = (Brandmelder)a;
                    return;
                }
                if (!waende.TryGetValue((raum, (text("Wand") ?? "").ToUpperInvariant()), out var wand)) { fehler.Add(Texte.F("I_WandFehlt", text("Wand"))); return; }
                satz.GetType().GetProperty("Wand")!.SetValue(satz, wand);
                if (satz is Tuerseite ts) { if (tueren.TryGetValue((g.Id, (text("Tuer") ?? "").ToUpperInvariant()), out var t)) ts.Tuer = t; else fehler.Add(Texte.F("I_VerweisFehlt", text("Tuer"))); }
            }
        }
    }

    private static bool Gleich(string a, string? b) => string.Equals(a, b, StringComparison.CurrentCultureIgnoreCase);
    private static string Anzeige(string? t) => string.IsNullOrEmpty(t) ? "–" : t;
    private static string Titel(Datensatz s) => string.Join(" ", new[] { "Nummer", "Kurz", "Art", "Bezeichnung", "Modell", "Beschreibung" }.Select(n => s.GetType().GetProperty(n)?.GetValue(s) as string).Where(x => !string.IsNullOrEmpty(x)).Take(2));

    /// <summary>Auswahlwerte gelten als Schlüssel oder als Text in jeder der vier Sprachen.</summary>
    private static bool Wert(Feld f, IXLCell z, Werte werte, out object? wert) { wert = null; return !z.Value.IsError && Wert(f, Inhalt(z), werte, out wert); }

    /// <summary>Zellinhalt als string, double, DateTime oder bool; leere und fehlerhafte Zellen sind null.</summary>
    internal static object? Inhalt(IXLCell z) => z.IsEmpty() || z.Value.IsBlank || z.Value.IsError ? null : z.Value.IsNumber ? z.GetDouble() : z.Value.IsDateTime ? z.GetDateTime() : z.Value.IsBoolean ? z.GetBoolean() : z.GetString();

    internal static bool Wert(Feld f, object? zelle, Werte werte, out object? wert)
    {
        wert = null;
        if (zelle is null) return true;
        if (f.IstZahl && zelle is double n)
        {
            if (double.IsNaN(n) || Math.Abs(n) > 1e12) return false;
            var m = Math.Round((decimal)n, 3, MidpointRounding.AwayFromZero);
            if (f.Typ == typeof(decimal)) { wert = m; return true; }
            if (m != Math.Truncate(m) || Math.Abs(m) > int.MaxValue) return false;
            wert = (int)m; return true;
        }
        if (f.Typ == typeof(DateOnly) && zelle is DateTime dt) { wert = DateOnly.FromDateTime(dt); return true; }
        if (f.Typ == typeof(bool) && zelle is bool bw) { wert = bw; return true; }
        var text = Convert.ToString(zelle, CultureInfo.CurrentCulture)!.Trim();
        if (text.Length == 0) return true;
        bool EinText(string schluessel) => Texte.Sprachen.Any(s => Gleich(Texte.In(schluessel, s), text));
        if (f.Typ == typeof(bool))
        {
            if (EinText("A_Ja") || text is "x" or "X" or "1") { wert = true; return true; }
            if (EinText("A_Nein") || text is "0" or "-") { wert = false; return true; }
            return false;
        }
        if (f.Typ.IsEnum)
        {
            wert = Enum.GetValues(f.Typ).Cast<Enum>().FirstOrDefault(e => Gleich(e.ToString(), text) || EinText($"E_{f.Typ.Name}_{e}"));
            return wert is not null;
        }
        if (f.Auswahl is { } eigene) { wert = eigene.FirstOrDefault(e => e == text) ?? eigene.FirstOrDefault(e => Gleich(e, text)); return wert is not null; }
        if (f.Angaben.Katalog is { } k)
        {
            var alle = werte.Auswahl(k, null).ToList();
            wert = (alle.FirstOrDefault(e => Gleich(e.Schluessel, text)) ?? alle.FirstOrDefault(e => Texte.Sprachen.Any(s => Gleich(e.Text(s), text))))?.Schluessel;
            return wert is not null;
        }
        return Werte.Lesen(f.Typ, text, out wert);
    }
}
