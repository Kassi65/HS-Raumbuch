using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using HubeSoft.Raumbuch.Fachlogik;
using HubeSoft.Raumbuch.Modell;

namespace HubeSoft.Raumbuch.Ausgabe;

public static class Textausgabe
{
    /// <summary>
    /// CSV in Landesschreibweise mit dem Listentrenner der Sprache, UTF-8 mit BOM (so öffnet Excel die Datei direkt).
    /// Texte, die eine Tabellenkalkulation als Formel deuten könnte, erhalten ein vorangestelltes Hochkomma.
    /// </summary>
    public static byte[] Csv(Projektdaten d, Liste liste, Listenauswahl auswahl)
    {
        var spalten = liste.GewaehlteSpalten(auswahl, d);
        var k = CultureInfo.CurrentCulture;
        var trenner = k.NumberFormat.NumberDecimalSeparator == "," ? ";" : ",";
        var b = new StringBuilder();
        string Feld(string t, bool istText)
        {
            if (istText && t.Length > 0 && "=+-@\t\r".Contains(t[0])) t = "'" + t;
            return t.IndexOfAny([.. trenner, '"', '\n', '\r']) >= 0 ? $"\"{t.Replace("\"", "\"\"")}\"" : t;
        }
        b.AppendJoin(trenner, spalten.Select(s => Feld(s.TitelMitEinheit, true))).Append("\r\n");
        foreach (var z in liste.Zeilen(d, auswahl))
            b.AppendJoin(trenner, spalten.Select(s => s.Lesen(z, d) switch
            {
                int i => i.ToString(k),
                decimal m => m.ToString("0.###", k),
                var w => Feld(d.Werte.Text(w, s.Feld?.Angaben.Katalog), w is not DateOnly)
            })).Append("\r\n");
        return [.. Encoding.UTF8.Preamble, .. Encoding.UTF8.GetBytes(b.ToString())];
    }

    /// <summary>Vollständige Projektdaten mit sprachunabhängigen Feldnamen und Schlüsseln, für die Weiterverarbeitung.</summary>
    public static byte[] Json(Projektdaten d)
    {
        using var s = new MemoryStream();
        using (var w = new Utf8JsonWriter(s, new() { Indented = true, Encoder = JavaScriptEncoder.Create(UnicodeRanges.All) }))
        {
            void Satz(object satz)
            {
                if (satz is Datensatz x) w.WriteNumber("Id", x.Id);
                foreach (var f in Feld.Von(satz.GetType()).Where(f => d.Kosten || !f.Angaben.Kosten))
                    switch (f.Lesen(satz))
                    {
                        case null: w.WriteNull(f.Name); break;
                        case string t: w.WriteString(f.Name, t); break;
                        case int i: w.WriteNumber(f.Name, i); break;
                        case decimal m: w.WriteNumber(f.Name, m); break;
                        case bool b: w.WriteBoolean(f.Name, b); break;
                        case DateOnly t: w.WriteString(f.Name, t.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)); break;
                        case var e: w.WriteString(f.Name, e!.ToString()); break;
                    }
            }
            // Auch Werte stillgelegter Merkmale: Die Datei soll alles enthalten, was gespeichert ist
            void Werte(IMerkmaltraeger t)
            {
                w.WriteStartObject("Merkmale");
                foreach (var (k, x) in Eigenmerkmale.Werte(t.Zusatzwerte)) if (x is bool b) w.WriteBoolean(k, b); else if (x is decimal m) w.WriteNumber(k, m); else w.WriteString(k, (string)x);
                w.WriteEndObject();
            }
            void Liste<T>(string name, IEnumerable<T> saetze, Action<T>? mehr = null) where T : class
            {
                w.WriteStartArray(name);
                foreach (var x in saetze) { w.WriteStartObject(); Satz(x); mehr?.Invoke(x); w.WriteEndObject(); }
                w.WriteEndArray();
            }
            w.WriteStartObject();
            w.WriteString("Format", "HS-Raumbuch"); w.WriteNumber("Formatversion", 1);
            w.WriteStartObject("Projekt"); Satz(d.Projekt); w.WriteEndObject();
            Liste("Merkmaldefinitionen", d.Projekt.Merkmale);
            Liste("Raumtypen", d.Projekt.Raumtypen, Werte);
            if (d.Kosten) Liste("Preise", d.Projekt.Preise);
            Liste("Bedarfe", d.Projekt.Bedarfe, b => { w.WriteNumber("RaumtypId", b.RaumtypId); if (b.GebaeudeId is { } g) w.WriteNumber("GebaeudeId", g); });
            Liste("Gebaeude", d.Projekt.Gebaeude, g =>
            {
                Liste("Geschosse", g.Geschosse); Liste("Bereiche", g.Bereiche);
                Liste("Raumeinheiten", g.Raumeinheiten, e =>
                {
                    Werte(e);
                    if (d.Einheiten.Any(x => x.Id == e.Id)) Liste("Ausstattungen", e.Ausstattungen, a => Liste("Wartungen", a.Wartungen));
                });
                Liste("Tueren", d.Tueren.Where(t => t.GebaeudeId == g.Id), t => Liste("Wartungen", t.Wartungen));
                Liste("Raeume", d.Raeume.Where(r => r.GebaeudeId == g.Id), r =>
                {
                    w.WriteString("GlobalId", d.Raumkennungen[r.Id]); w.WriteNumber("GeschossId", r.GeschossId);
                    if (r.BereichId is { } b) w.WriteNumber("BereichId", b);
                    if (r.RaumeinheitId is { } e) w.WriteNumber("RaumeinheitId", e);
                    if (r.RaumtypId is { } t) w.WriteNumber("RaumtypId", t);
                    Werte(r);
                    // Berechnet: das geltende Soll, gleich ob es am Raum, an der Raumeinheit, im Bedarf oder am Raumtyp steht
                    w.WriteStartArray("GeltendesSoll");
                    foreach (var z in SollIst.Vergleichen(r, d.Projekt))
                    {
                        w.WriteStartObject(); w.WriteString("Feld", z.Feld);
                        if (z.Soll is bool j) w.WriteBoolean("Soll", j); else if (z.Soll is string t0) w.WriteString("Soll", t0); else w.WriteNumber("Soll", Convert.ToDecimal(z.Soll));
                        w.WriteString("Herkunft", z.Herkunft.ToString()); w.WriteString("Zustand", z.Zustand.ToString()); w.WriteEndObject();
                    }
                    w.WriteEndArray();
                    Liste("Waende", r.Waende, x =>
                    {
                        Liste("Fenster", x.Fenster); Liste("Tuerseiten", x.Tuerseiten, y => w.WriteNumber("TuerId", y.TuerId));
                        Liste("Heizkoerper", x.Heizkoerper, h => Liste("Wartungen", h.Wartungen)); Liste("Sanitaerobjekte", x.Sanitaerobjekte); Liste("Medienanschluesse", x.Medienanschluesse);
                    });
                    Liste("Leuchten", r.Leuchten); Liste("Elektroanschluesse", r.Elektroanschluesse); Liste("Datenanschluesse", r.Datenanschluesse); Liste("Brandmelder", r.Brandmelder, b => Liste("Wartungen", b.Wartungen));
                    Liste("Entwaesserungen", r.Entwaesserungen); Liste("Entnahmestellen", r.Entnahmestellen);
                    Liste("Ausstattungen", r.Ausstattungen, a => Liste("Wartungen", a.Wartungen));
                    Liste("Staende", r.Staende); Liste("Maengel", r.Maengel); Liste("Pruefergebnisse", r.Pruefergebnisse);
                });
            });
            w.WriteEndObject();
        }
        return s.ToArray();
    }
}
