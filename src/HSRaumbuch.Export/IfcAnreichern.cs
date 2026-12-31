using System.Globalization;
using System.Text;
using HubeSoft.Raumbuch.Fachlogik;
using HubeSoft.Raumbuch.Modell;

namespace HubeSoft.Raumbuch.Ausgabe;

/// <summary>Welche Räume Modell und Raumbuch gemeinsam haben. Räume nur im Modell stehen mit Nummer und Name da.</summary>
public sealed record Modellabgleich(IReadOnlyList<Raum> Verknuepft, IReadOnlyList<string> NurImModell, IReadOnlyList<Raum> NurImRaumbuch);

/// <summary>
/// Schreibt die Raumdaten als Eigenschaftssätze „HSRaumbuch_…“, eigene Merkmale auch unter frei gewähltem Namen, an die Räume eines vorhandenen Gebäudemodells (IFC 2x3, 4 und 4x3), erkannt an der GlobalId.
/// Die Sätze werden in den Text der Datei eingefügt; alles andere bleibt Byte für Byte, wie es war. Ersetzt werden nur eigene Sätze aus einem früheren Durchgang.
/// </summary>
public static class IfcAnreichern
{
    private sealed record Modellraum(List<long> Nummern, string Besitzer, string Titel);
    private sealed class Bestand
    {
        public string Schema = ""; public long Hoechste; public bool Vollstaendig;
        public Dictionary<string, Modellraum> Raeume { get; } = new(StringComparer.Ordinal);
        /// <summary>Eigene Eigenschaftssätze mit GlobalId und ihren Merkmalen.</summary>
        public Dictionary<long, (string Kennung, List<long> Merkmale)> Eigene { get; } = [];
        /// <summary>Fremde Sätze, deren Name auch ein eigenes Merkmal verwendet.</summary>
        public Dictionary<long, string> Fremde { get; } = [];
    }

    /// <summary>Wirft <see cref="InvalidDataException"/> mit Textschlüssel, wenn das Modell nicht geeignet ist.</summary>
    public static Modellabgleich Abgleichen(Stream modell, IEnumerable<Raum> raeume) => Abgleichen(Lesen(modell), [.. raeume]);

    private static Modellabgleich Abgleichen(Bestand m, IReadOnlyList<Raum> raeume)
    {
        var k = Kennungen.Raeume(raeume); var da = k.Values.ToHashSet(StringComparer.Ordinal); var l = raeume.OrderBy(r => r.Gebaeude?.Kurz, Nummern.Natuerlich).ThenBy(r => r.Nummer, Nummern.Natuerlich).ToLookup(r => m.Raeume.ContainsKey(k[r.Id]));
        return new([.. l[true]], [.. m.Raeume.Where(x => !da.Contains(x.Key)).Select(x => x.Value.Titel).Order(Nummern.Natuerlich)], [.. l[false]]);
    }

    /// <summary>Prüft das Modell und liefert den Schreibvorgang. So steht ein Fehler fest, bevor die Ausgabe beginnt.</summary>
    /// <param name="oeffnen">Öffnet das unveränderte Modell; wird mehrmals gebraucht.</param>
    public static Func<Stream, CancellationToken, Task> Vorbereiten(Func<Stream> oeffnen, Projektdaten d)
    {
        var namen = Eigenmerkmale.Felder(d.Projekt, typeof(Raum)).Select(f => f.Merkmal!.IfcSatz).OfType<string>().ToHashSet(StringComparer.OrdinalIgnoreCase);
        Bestand m; using (var s = oeffnen()) m = Lesen(s, namen);
        var k = Kennungen.Raeume(d.Raeume); var raeume = d.Raeume.Where(r => m.Raeume.ContainsKey(k[r.Id])).Select(r => (Raum: r, Ziel: m.Raeume[k[r.Id]])).ToList();
        var (ersatz, belegt) = Aufraeumen(oeffnen, m, [.. raeume.SelectMany(r => r.Ziel.Nummern)]);
        var fremd = Fremde(oeffnen, m); var neu = Ifc.InAustauschsprache(d.Projekt, () => Zeilen(d, m, raeume, belegt, fremd));
        return async (ziel, ct) =>
        {
            var aus = new BufferedStream(ziel, 1 << 17); await using var s = oeffnen(); var daten = false;
            foreach (var a in StepText.Anweisungen(s))
            {
                var (nr, wort) = StepText.Kopf(a.Span, out _);
                if (nr == 0 && wort == "DATA") daten = true;
                if (nr == 0 && wort == "ENDSEC" && daten) { await aus.WriteAsync(neu, ct); daten = false; }
                if (nr > 0 && ersatz.TryGetValue(nr, out var e)) { if (e is not null) await aus.WriteAsync(e, ct); } else await aus.WriteAsync(a, ct);
            }
            await aus.FlushAsync(ct);
        };
    }

    /// <summary>Raum und Name der fremden Sätze, denen ein eigener nicht in die Quere kommen darf.</summary>
    private static HashSet<(long Raum, string Name)> Fremde(Func<Stream> oeffnen, Bestand m)
    {
        var l = new HashSet<(long, string)>(); if (m.Fremde.Count == 0) return l;
        using var s = oeffnen();
        foreach (var x in StepText.Anweisungen(s))
        {
            var a = x.Span; var (nr, wort) = StepText.Kopf(a, out var ab);
            if (nr == 0 || wort != "IFCRELDEFINESBYPROPERTIES" || StepText.Angaben(a, ab) is not { Count: 6 } r) continue;
            foreach (var satz in StepText.Verweise(r[5])) if (m.Fremde.TryGetValue(satz, out var name)) foreach (var o in StepText.Verweise(r[4])) l.Add((o, name.ToUpperInvariant()));
        }
        return l;
    }

    private static Bestand Lesen(Stream s, HashSet<string>? namen = null)
    {
        var m = new Bestand(); var daten = false;
        try
        {
            foreach (var x in StepText.Anweisungen(s))
            {
                var a = x.Span; var (nr, wort) = StepText.Kopf(a, out var ab);
                if (nr == 0)
                {
                    if (wort == "FILE_SCHEMA") m.Schema = Encoding.Latin1.GetString(a[ab..]).Trim(' ', '(', ')', '\'', ';', '\r', '\n', '\t').ToUpperInvariant();
                    if (wort == "DATA") daten = true;
                    if (wort == "ENDSEC" && daten) m.Vollstaendig = true;
                    continue;
                }
                m.Hoechste = Math.Max(m.Hoechste, nr);
                if (wort == "IFCSPACE" && StepText.Angaben(a, ab) is { Count: >= 8 } r && StepText.Lesen(r[0]) is { } kennung)
                {
                    if (m.Raeume.TryGetValue(kennung, out var schon)) schon.Nummern.Add(nr);
                    else m.Raeume[kennung] = new([nr], r[1], $"{StepText.Lesen(r[2])} {StepText.Lesen(r[7])}".Trim() is { Length: > 0 } t ? t : kennung);
                }
                else if (wort == "IFCPROPERTYSET" && StepText.Angaben(a, ab) is { Count: 5 } e && StepText.Lesen(e[2]) is { } name)
                {
                    if (name.StartsWith(IfcMerkmale.Vorsatz, StringComparison.Ordinal) || StepText.Lesen(e[3]) == IfcMerkmale.Herkunft) m.Eigene[nr] = (StepText.Lesen(e[0]) ?? "", StepText.Verweise(e[4]));
                    else if (namen?.Contains(name) == true) m.Fremde[nr] = name;
                }
            }
        }
        catch (Exception ex) when (ex is OverflowException or InvalidDataException) { throw new InvalidDataException("I_IfcUngueltig", ex); }
        if (!m.Vollstaendig) throw new InvalidDataException("I_IfcUngueltig");
        if (!m.Schema.StartsWith("IFC2X3", StringComparison.Ordinal) && !m.Schema.StartsWith("IFC4", StringComparison.Ordinal)) throw new InvalidDataException("I_IfcSchema");
        return m;
    }

    /// <summary>
    /// Löst eigene Sätze von den Räumen, die neue erhalten. Ersatz je Anweisung, null heißt entfällt.
    /// Was sonst noch jemand verwendet, bleibt stehen; dessen Kennungen sind dann belegt.
    /// </summary>
    private static (Dictionary<long, byte[]?> Ersatz, HashSet<string> Belegt) Aufraeumen(Func<Stream> oeffnen, Bestand m, HashSet<long> raeume)
    {
        var ersatz = new Dictionary<long, byte[]?>(); var belegt = new HashSet<string>(StringComparer.Ordinal);
        if (m.Eigene.Count == 0) return (ersatz, belegt);
        var nutzer = m.Eigene.Keys.Concat(m.Eigene.Values.SelectMany(e => e.Merkmale)).Distinct().ToDictionary(n => n, _ => new List<long>()); var geloest = new HashSet<long>(); var v = new List<long>();
        using (var s = oeffnen())
            foreach (var x in StepText.Anweisungen(s))
            {
                var a = x.Span; var (nr, wort) = StepText.Kopf(a, out var ab); if (nr == 0) continue;
                StepText.Verweise(a, ab, v); foreach (var n in v) if (nutzer.TryGetValue(n, out var l)) l.Add(nr);
                if (wort != "IFCRELDEFINESBYPROPERTIES" || StepText.Angaben(a, ab) is not { Count: 6 } r || StepText.Verweise(r[5]) is not [var satz] || !m.Eigene.ContainsKey(satz)) continue;
                var objekte = StepText.Verweise(r[4]); var rest = objekte.Where(o => !raeume.Contains(o)).ToList();
                if (rest.Count < objekte.Count) { geloest.Add(satz); r[4] = $"({string.Join(',', rest.Select(o => "#" + o))})"; ersatz[nr] = rest.Count == 0 ? null : Encoding.Latin1.GetBytes($"\n#{nr}={wort}({string.Join(',', r)});"); }
                if (rest.Count > 0 && StepText.Lesen(r[0]) is { } k) belegt.Add(k);
            }
        bool Entfaellt(long nr) => ersatz.TryGetValue(nr, out var e) && e is null;
        foreach (var (nr, e) in m.Eigene) if (geloest.Contains(nr) && nutzer[nr].All(Entfaellt)) ersatz[nr] = null; else belegt.Add(e.Kennung);
        foreach (var n in m.Eigene.Where(e => Entfaellt(e.Key)).SelectMany(e => e.Value.Merkmale).Distinct().ToList()) if (nutzer[n].All(Entfaellt)) ersatz[n] = null;
        return (ersatz, belegt);
    }

    private static byte[] Zeilen(Projektdaten d, Bestand m, List<(Raum Raum, Modellraum Ziel)> raeume, HashSet<string> belegt, HashSet<(long Raum, string Name)> fremd)
    {
        var b = new StringBuilder(); var nr = m.Hoechste; var alt = m.Schema.StartsWith("IFC2X3", StringComparison.Ordinal);
        long Neu(string inhalt) { b.Append(CultureInfo.InvariantCulture, $"\n#{++nr}={inhalt};"); return nr; }
        string Kennung(string art, int id) { var k = Kennungen.Von(art, id); for (var i = 2; !belegt.Add(k); i++) k = Kennungen.Von($"{art}|{i}", id); return StepText.Schreiben(k); }
        foreach (var (r, ziel) in raeume)
            foreach (var s in IfcMerkmale.Raum(d, r, name => ziel.Nummern.Any(n => fremd.Contains((n, name.ToUpperInvariant())))))
            {
                var merkmale = s.Merkmale.Select(e => "#" + Neu($"IFCPROPERTYSINGLEVALUE({StepText.Schreiben(e.Name)},{StepText.Schreiben(e.Beschreibung)},{Wert(e.Wert, alt)},$)")).ToList();
                var satz = Neu($"IFCPROPERTYSET({Kennung(s.Art, r.Id)},{ziel.Besitzer},{StepText.Schreiben(s.Name)},{(s.Beschreibung is { } hinweis ? StepText.Schreiben(hinweis) : "$")},({string.Join(',', merkmale)}))");
                Neu($"IFCRELDEFINESBYPROPERTIES({Kennung(s.Art + "Zu", r.Id)},{ziel.Besitzer},$,$,({string.Join(',', ziel.Nummern.Select(n => "#" + n))}),#{satz})");
            }
        return Encoding.ASCII.GetBytes(b.ToString());
    }

    /// <summary>IFC 2x3 kennt kein Datum als Wert, dort steht es als Text.</summary>
    private static string Wert(object w, bool alt) => w switch
    {
        bool j => j ? "IFCBOOLEAN(.T.)" : "IFCBOOLEAN(.F.)",
        int i => $"IFCINTEGER({i.ToString(CultureInfo.InvariantCulture)})",
        decimal z => $"IFCREAL({z.ToString("0.0###############", CultureInfo.InvariantCulture).TrimEnd('0')})",
        DateOnly t => $"{(alt ? "IFCLABEL" : "IFCDATE")}('{t.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}')",
        _ => w.ToString() is { Length: > 255 } lang ? $"IFCTEXT({StepText.Schreiben(lang)})" : $"IFCLABEL({StepText.Schreiben(w.ToString()!)})"
    };
}
