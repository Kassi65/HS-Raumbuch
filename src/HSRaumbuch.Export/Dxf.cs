using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace HubeSoft.Raumbuch.Ausgabe;

public readonly record struct Punkt(double X, double Y);
/// <summary>Geschlossene Linie. Bogen gehört zur Kante nach dem Punkt gleicher Stelle (DXF-„bulge“, 0 = gerade).</summary>
public sealed record Umriss(string Layer, IReadOnlyList<Punkt> Punkte, IReadOnlyList<double> Bogen)
{
    /// <summary>Fläche in Zeichnungseinheiten², Kreisbögen eingerechnet.</summary>
    public double Flaeche
    {
        get
        {
            double a = 0; var n = Punkte.Count;
            for (var i = 0; i < n; i++)
            {
                var (p, q, b) = (Punkte[i], Punkte[(i + 1) % n], Bogen[i]);
                a += (p.X * q.Y - q.X * p.Y) / 2;
                if (b == 0) continue;
                var w = 4 * Math.Atan(b); var s = Laenge(p, q); var r = s / (2 * Math.Sin(w / 2));
                a += r * r * (w - Math.Sin(w)) / 2; // Kreisabschnitt, Vorzeichen folgt dem Umlaufsinn
            }
            return Math.Abs(a);
        }
    }
    public bool Enthaelt(Punkt p)
    {
        var innen = false;
        for (int i = 0, j = Punkte.Count - 1; i < Punkte.Count; j = i++)
            if (Punkte[i].Y > p.Y != Punkte[j].Y > p.Y && p.X < (Punkte[j].X - Punkte[i].X) * (p.Y - Punkte[i].Y) / (Punkte[j].Y - Punkte[i].Y) + Punkte[i].X) innen = !innen;
        return innen;
    }
    /// <summary>Kantenlängen; Punkte auf einer durchlaufenden Geraden teilen eine Wand nicht.</summary>
    public List<double> Kanten() => [.. Seiten().Select(x => x.Laenge)];
    /// <summary>Ecken in mm für <see cref="Fachlogik.Grundriss"/>, je Eintrag in <see cref="Kanten"/> eine.</summary>
    public List<Fachlogik.Ecke> Ecken(double faktor) => [.. Seiten().Select(x => new Fachlogik.Ecke(x.Start.X * faktor, x.Start.Y * faktor, x.Bogen))];

    private List<(Punkt Start, double Laenge, double Winkel, double Bogen)> Seiten()
    {
        var n = Punkte.Count; var l = new List<(Punkt Start, double Laenge, double Winkel, double Bogen)>();
        for (var i = 0; i < n; i++)
        {
            var (p, q, b) = (Punkte[i], Punkte[(i + 1) % n], Bogen[i]); var s = Laenge(p, q); if (s < 1e-9) continue;
            if (b != 0) { var w = 4 * Math.Atan(Math.Abs(b)); l.Add((p, s / (2 * Math.Sin(w / 2)) * w, 0, b)); continue; }
            var r = Math.Atan2(q.Y - p.Y, q.X - p.X);
            if (l.Count > 0 && l[^1] is { Bogen: 0 } v && Gleich(v.Winkel, r)) l[^1] = (v.Start, v.Laenge + s, r, 0); else l.Add((p, s, r, 0));
        }
        if (l.Count > 1 && l[0].Bogen == 0 && l[^1].Bogen == 0 && Gleich(l[0].Winkel, l[^1].Winkel)) { l[0] = (l[^1].Start, l[0].Laenge + l[^1].Laenge, l[0].Winkel, 0); l.RemoveAt(l.Count - 1); }
        return l;
        static bool Gleich(double a, double b) => Math.Abs(Math.Sin(a - b)) < 0.002 && Math.Cos(a - b) > 0;
    }
    private static double Laenge(Punkt p, Punkt q) => Math.Sqrt((p.X - q.X) * (p.X - q.X) + (p.Y - q.Y) * (p.Y - q.Y));
}
/// <summary>Text im Plan; Merkmal ist der Name eines Blockattributs (Raumstempel).</summary>
public sealed record Beschriftung(string Layer, Punkt Ort, string Text, string? Merkmal);
public sealed record Dxfplan(IReadOnlyList<Umriss> Umrisse, IReadOnlyList<Beschriftung> Texte, double? EinheitMm);

/// <summary>Liest aus einer DXF-Datei (Textformat) geschlossene Polylinien und Texte des Modellbereichs. Mehr braucht die Raumübernahme nicht.</summary>
public static partial class Dxf
{
    public static Dxfplan Lesen(byte[] datei)
    {
        var anfang = Encoding.ASCII.GetString(datei, 0, Math.Min(22, datei.Length));
        if (anfang.StartsWith("AC10", StringComparison.Ordinal)) throw new InvalidDataException("I_Dwg");
        if (anfang.StartsWith("AutoCAD Binary DXF", StringComparison.Ordinal)) throw new InvalidDataException("I_DxfBinaer");
        var paare = Paare(datei); if (paare.Count == 0 || paare.All(p => p.Code != 0 || p.Wert != "SECTION")) throw new InvalidDataException("I_DxfUngueltig");

        double? einheit = null; var abschnitt = ""; var umrisse = new List<Umriss>(); var texte = new List<Beschriftung>();
        for (var i = 0; i < paare.Count;)
        {
            var (code, wert) = paare[i];
            if (code == 0 && wert == "SECTION") { abschnitt = i + 1 < paare.Count ? paare[i + 1].Wert : ""; i += 2; continue; }
            if (abschnitt == "HEADER" && code == 9 && wert == "$INSUNITS" && i + 1 < paare.Count) einheit = paare[i + 1].Wert switch { "1" => 25.4, "2" => 304.8, "4" => 1, "5" => 10, "6" => 1000, "14" => 100, _ => null };
            if (abschnitt != "ENTITIES" || code != 0) { i++; continue; }
            var ende = Naechstes(i + 1); var e = paare.GetRange(i + 1, ende - i - 1); i = ende;
            string? S(int c) => e.FirstOrDefault(p => p.Code == c).Wert; double Z(int c) => Zahl(S(c)); var layer = S(8) ?? "0"; var papier = S(67) == "1"; var spiegel = Zahl(S(230)) < 0 ? -1 : 1;
            switch (wert)
            {
                case "LWPOLYLINE":
                {
                    var (pkt, bogen) = (new List<Punkt>(), new List<double>()); double x = 0;
                    foreach (var (c, w) in e) { if (c == 10) x = Zahl(w); else if (c == 20) { pkt.Add(new(x * spiegel, Zahl(w))); bogen.Add(0); } else if (c == 42 && bogen.Count > 0) bogen[^1] = Zahl(w) * spiegel; }
                    if (!papier) Dazu(layer, pkt, bogen, ((int)Z(70) & 1) == 1);
                    break;
                }
                case "POLYLINE":
                {
                    var geschlossen = ((int)Z(70) & 1) == 1; var (pkt, bogen) = (new List<Punkt>(), new List<double>());
                    while (i < paare.Count && paare[i] is (0, "VERTEX"))
                    {
                        ende = Naechstes(i + 1); var v = paare.GetRange(i + 1, ende - i - 1); i = ende; double W(int c) => Zahl(v.FirstOrDefault(p => p.Code == c).Wert);
                        if (((int)W(70) & 16) != 0) continue; // Stützpunkte einer Kurve liegen nicht auf der Linie
                        pkt.Add(new(W(10) * spiegel, W(20))); bogen.Add(W(42) * spiegel);
                    }
                    if (!papier) Dazu(layer, pkt, bogen, geschlossen);
                    break;
                }
                case "TEXT" or "ATTRIB" or "MTEXT" when !papier:
                {
                    var t = wert == "MTEXT" ? string.Concat(e.Where(p => p.Code is 3 or 1).Select(p => p.Wert)) : S(1) ?? "";
                    // Ausgerichtete Texte tragen ihren Bezugspunkt in 11/21
                    var aus = wert != "MTEXT" && (Z(72) != 0 || Z(73) != 0 || wert == "ATTRIB" && Z(74) != 0) && S(11) is not null;
                    foreach (var teil in Klartext(t).Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)) texte.Add(new(layer, new(Z(aus ? 11 : 10) * spiegel, Z(aus ? 21 : 20)), teil, wert == "ATTRIB" ? S(2) : null));
                    break;
                }
            }
        }
        return new(umrisse, texte, einheit);

        int Naechstes(int ab) { while (ab < paare.Count && paare[ab].Code != 0) ab++; return ab; }
        void Dazu(string layer, List<Punkt> p, List<double> b, bool geschlossen)
        {
            if (p.Count > 2 && Math.Abs(p[0].X - p[^1].X) + Math.Abs(p[0].Y - p[^1].Y) < 1e-6) { p.RemoveAt(p.Count - 1); b.RemoveAt(b.Count - 1); geschlossen = true; }
            if (geschlossen && (p.Count > 2 || p.Count == 2 && b.Any(x => x != 0))) umrisse.Add(new(layer, p, b));
        }
    }

    private static double Zahl(string? t) => double.TryParse(t, NumberStyles.Float, CultureInfo.InvariantCulture, out var d) ? d : 0;

    private static List<(int Code, string Wert)> Paare(byte[] datei)
    {
        // Seit AutoCAD 2007 (AC1021) ist die Datei UTF-8, davor steht sie meist in Windows-1252
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        var kopf = Encoding.Latin1.GetString(datei, 0, Math.Min(datei.Length, 4000)); var stand = Regex.Match(kopf, @"\$ACADVER\s+1\s+AC(\d{4})");
        var alt = stand.Success ? int.Parse(stand.Groups[1].Value, CultureInfo.InvariantCulture) < 1021 : !IstUtf8(datei);
        using var r = new StreamReader(new MemoryStream(datei), alt ? Encoding.GetEncoding(1252) : Encoding.UTF8);
        var l = new List<(int, string)>();
        while (r.ReadLine() is { } c && r.ReadLine() is { } w) { if (!int.TryParse(c.Trim(), out var code)) throw new InvalidDataException("I_DxfUngueltig"); l.Add((code, code is 1 or 3 ? w : w.Trim())); }
        return l;
    }
    private static bool IstUtf8(byte[] b) { try { new UTF8Encoding(false, true).GetCharCount(b); return true; } catch (DecoderFallbackException) { return false; } }

    /// <summary>Entfernt Formatangaben aus DXF-Texten: \P = neue Zeile, %%c = Durchmesser, \U+00E4 = Zeichen.</summary>
    internal static string Klartext(string t)
    {
        t = Regex.Replace(t, @"\\U\+([0-9A-Fa-f]{4})", m => ((char)Convert.ToInt32(m.Groups[1].Value, 16)).ToString());
        t = t.Replace(@"\P", "\n").Replace(@"\~", " ").Replace("%%c", "Ø", StringComparison.OrdinalIgnoreCase).Replace("%%d", "°", StringComparison.OrdinalIgnoreCase).Replace("%%p", "±", StringComparison.OrdinalIgnoreCase);
        t = Regex.Replace(t, @"%%[uoUO]", ""); t = Regex.Replace(t, @"\\S([^;^/#]*)[\^/#]([^;]*);", "$1$2"); t = Regex.Replace(t, @"\\[ACcfFHhQTWp][^;\\]*;", ""); t = Regex.Replace(t, @"\\[LlOoKk]", "");
        return t.Replace(@"\{", "\u0001").Replace(@"\}", "\u0002").Replace("{", "").Replace("}", "").Replace("\u0001", "{").Replace("\u0002", "}").Replace(@"\\", @"\");
    }
}
