using System.Text.RegularExpressions;
using HubeSoft.Raumbuch.Modell;

namespace HubeSoft.Raumbuch.Fachlogik;

/// <summary>Woher die Raumform stammt.</summary>
public enum Formquelle { Umriss, Waende, Schematisch }

public sealed record Formpunkt(double X, double Y);
/// <summary>Fenster, Tür oder Heizkörper in der Abwicklung der Wand: Links ab der linken Ecke (vom Raum aus), Unten ab Fußboden, alles in mm. Id ist der Datensatz (Fenster oder Tür); angenommen heißt, dass Abstand bzw. Brüstungshöhe nicht erfasst sind.</summary>
public sealed record Formteil(string Art, string Name, double Links, double Unten, double Breite, double Hoehe, double Tiefe, string? Farbe, int Id = 0, bool LageAngenommen = false, bool HoeheAngenommen = false);
/// <summary>Wand als Linienzug im Uhrzeigersinn; gebogene Wände haben Zwischenpunkte. Nummer ist leer, wenn zur Kante keine Wand erfasst ist.</summary>
public sealed record Formwand(string? Nummer, string Mass, IReadOnlyList<Formpunkt> Punkte, double Hoehe, string? Farbe, IReadOnlyList<Formteil> Teile);
/// <summary>Hinweis mit Textschlüssel, damit er in jeder Sprache angezeigt werden kann.</summary>
public sealed record Formhinweis(string Schluessel, params object?[] Werte);

/// <summary>
/// Räumliche Form eines Raums für die 3D-Ansicht. Sie wird immer aus den Raumdaten berechnet und nie gespeichert.
/// Maße in mm, x nach Osten, y nach Norden, Umlauf im Uhrzeigersinn.
/// </summary>
public sealed partial record Raumform(Formquelle Quelle, double Hoehe, string? Bodenfarbe, IReadOnlyList<Formwand> Waende, IReadOnlyList<Formhinweis> Hinweise)
{
    private const double Standardhoehe = 2500, Mindestkante = 100;
    private const int MaxWaende = 16, MaxSchritte = 200_000;

    /// <summary>Kante vor der Zuordnung der Bauteile.</summary>
    private sealed record Kante(Wand? Wand, List<Formpunkt> Punkte) { public double Laenge => Strecke(Punkte); }

    /// <summary>Die Form oder null, wenn weder Fläche noch genug Wandlängen bekannt sind.</summary>
    public static Raumform? Von(Raum r)
    {
        var hinweise = new List<Formhinweis>();
        var waende = r.Waende.OrderBy(w => w.Nummer, Nummern.Natuerlich).ToList();
        var quelle = Formquelle.Umriss;
        var kanten = AusUmriss(r, waende, hinweise);
        if (kanten is null) { quelle = Formquelle.Waende; kanten = AusWaenden(r, waende, hinweise); }
        if (kanten is null) { quelle = Formquelle.Schematisch; kanten = AusFlaeche(r, waende); if (kanten is null) return null; hinweise.Add(new("U_FormSchematisch")); }

        if (quelle != Formquelle.Schematisch && r.Flaeche is > 0 and { } soll && Flaeche(kanten) / 1e6 is var ist && Math.Abs(ist - (double)soll) > 0.05 * (double)soll)
            hinweise.Add(new("U_FormFlaeche", Math.Round((decimal)ist, 2), soll));

        var angenommen = new List<string>(); var frei = new List<string>(); var zuGross = new List<string>();
        double hoehe = r.HoeheMm is > 0 and { } h ? h : waende.Max(w => w.HoeheMm) is > 0 and { } wh ? wh : Standardhoehe;
        if (r.HoeheMm is not > 0) angenommen.Add(Texte.Feld(typeof(Raum), nameof(Raum.HoeheMm)));
        var fertig = kanten.Select(k => new Formwand(k.Wand?.Nummer, ((k.Wand?.LaengeMm ?? k.Laenge) / 1000).ToString("#,##0.00") + " m", k.Punkte, k.Wand?.HoeheMm is > 0 and { } x ? x : hoehe, Farbton.Von(k.Wand?.Farbe),
            k.Wand is null ? [] : Teile(k.Wand, k.Laenge, k.Wand.HoeheMm is > 0 and { } y ? y : hoehe, angenommen, frei, zuGross))).ToList();

        var ohnePlatz = waende.Where(w => kanten.All(k => k.Wand != w)).Select(w => w.Nummer).ToList();
        if (ohnePlatz.Count > 0) hinweise.Add(new("U_FormOhnePlatz", Aufzaehlung(ohnePlatz)));
        if (zuGross.Count > 0) hinweise.Add(new("U_FormPasstNicht", Aufzaehlung(zuGross)));
        if (angenommen.Count > 0) hinweise.Add(new("U_FormMasse", Aufzaehlung(angenommen)));
        if (frei.Count > 0) hinweise.Add(new("U_FormLage", Aufzaehlung(frei)));
        return new(quelle, hoehe, Farbton.Von(r.Bodenfarbe), fertig, hinweise);
    }

    private static string Aufzaehlung(List<string> l) => string.Join(", ", l.Distinct().Take(8)) + (l.Distinct().Count() > 8 ? " …" : "");

    // ---------- Importierter Umriss ----------

    private static List<Kante>? AusUmriss(Raum r, List<Wand> waende, List<Formhinweis> hinweise)
    {
        if (Grundriss.Lesen(r.Umriss) is not { } e) return null;
        var n = e.Count; var linien = Enumerable.Range(0, n).Select(i => Bogen(e[i], e[(i + 1) % n])).ToList();
        var flaeche = Umlauf([.. linien.SelectMany(l => l.Take(l.Count - 1))]);
        if (Math.Abs(flaeche) < 1e4) return null; // kleiner als 0,01 m²: kein Raum
        var zuordnung = Zuordnen(linien, flaeche > 0, waende);
        var kanten = linien.Select((l, i) => new Kante(zuordnung[i], l)).ToList();
        if (flaeche > 0) { kanten.Reverse(); foreach (var k in kanten) k.Punkte.Reverse(); } // gegen den Uhrzeigersinn gezeichnet
        if (kanten.Any(k => k.Wand?.LaengeMm is { } l && Math.Abs(l - k.Laenge) > Math.Max(50, 0.02 * k.Laenge)) || waende.Any(w => !zuordnung.Contains(w))) hinweise.Add(new("U_FormAbweichung"));
        return kanten;
    }

    /// <summary>Wände zu Kanten: nach Kantennummer, sonst nach Himmelsrichtung, nach Reihenfolge und Länge, zuletzt einzeln nach Länge.</summary>
    private static Wand?[] Zuordnen(List<List<Formpunkt>> linien, bool gegenUhr, List<Wand> waende)
    {
        var kanten = linien.Select(Strecke).ToList();
        var z = new Wand?[kanten.Count];
        foreach (var w in waende) if (w.KanteNr is { } k && k >= 1 && k <= z.Length && z[k - 1] is null) z[k - 1] = w;
        var offen = waende.Where(w => !z.Contains(w)).ToList(); if (offen.Count == 0) return z;
        bool Passt(Wand w, int i) => w.LaengeMm is { } l && Math.Abs(l - kanten[i]) <= Math.Max(20, 0.01 * kanten[i]);
        var stellen = Enumerable.Range(0, kanten.Count).Where(i => kanten[i] >= Mindestkante).ToList(); var n = stellen.Count;
        // Heißen die Wände nach Himmelsrichtungen, entscheidet die Seite des Raums: Der Länge nach wären Nord- und Südwand eines Rechtecks gleich
        var himmel = Richtungen(waende); var seite = linien.Select(l => Seite(l, gegenUhr)).ToList();
        if (himmel is not null && offen.Count == waende.Count)
        {
            var paare = new List<(Wand Wand, int Kante)>();
            foreach (var g in waende.Select((w, i) => (Wand: w, Richtung: himmel[i])).GroupBy(x => x.Richtung))
            {
                var (dx, dy) = Lauf((int)g.Key); // mehrere Wände einer Richtung stehen im Uhrzeigersinn
                var k = stellen.Where(i => seite[i] == g.Key).OrderBy(i => linien[i].Average(p => p.X * dx + p.Y * dy)).ToList();
                if (k.Count == g.Count()) paare.AddRange(g.Select((x, i) => (x.Wand, k[i])));
            }
            if (paare.Count == waende.Count && paare.All(p => p.Wand.LaengeMm is null || Passt(p.Wand, p.Kante))) { foreach (var (w, k) in paare) z[k] = w; return z; }
        }
        if (offen.Count == waende.Count && n == offen.Count)
            foreach (var richtung in new[] { 1, -1 })
                for (var start = 0; start < n; start++)
                {
                    int Stelle(int i) => stellen[(((start + richtung * i) % n) + n) % n];
                    if (!Enumerable.Range(0, n).All(i => Passt(offen[i], Stelle(i)))) continue;
                    for (var i = 0; i < n; i++) z[Stelle(i)] = offen[i];
                    return z;
                }
        foreach (var w in offen)
        {
            var frei = stellen.Where(s => z[s] is null && Passt(w, s)).ToList(); if (frei.Count == 0) continue;
            var passend = himmel is null ? -1 : frei.FindIndex(s => seite[s] == himmel[waende.IndexOf(w)]); z[frei[Math.Max(0, passend)]] = w;
        }
        return z;
    }

    /// <summary>Himmelsrichtung, in die eine Kante vom Raum aus nach außen zeigt.</summary>
    private static Richtung Seite(List<Formpunkt> l, bool gegenUhr)
    {
        var (dx, dy) = (l[^1].X - l[0].X, l[^1].Y - l[0].Y); if (gegenUhr) (dx, dy) = (-dx, -dy); // jetzt im Uhrzeigersinn: außen ist links
        return Math.Abs(dx) >= Math.Abs(dy) ? dx > 0 ? Richtung.N : Richtung.S : dy > 0 ? Richtung.W : Richtung.O;
    }

    /// <summary>Kante als Linienzug, Bögen in Schritten von höchstens 10°.</summary>
    private static List<Formpunkt> Bogen(Ecke p, Ecke q)
    {
        var (dx, dy) = (q.X - p.X, q.Y - p.Y); var b = p.Bogen;
        if (Math.Abs(b) < 1e-4) return [new(p.X, p.Y), new(q.X, q.Y)];
        var f = (1 - b * b) / (4 * b); var (mx, my) = ((p.X + q.X) / 2 - dy * f, (p.Y + q.Y) / 2 + dx * f);
        var (radius, start, winkel) = (Math.Sqrt((p.X - mx) * (p.X - mx) + (p.Y - my) * (p.Y - my)), Math.Atan2(p.Y - my, p.X - mx), 4 * Math.Atan(b));
        var n = Math.Max(2, (int)Math.Ceiling(Math.Abs(winkel) / (Math.PI / 18)));
        return [new(p.X, p.Y), .. Enumerable.Range(1, n - 1).Select(i => new Formpunkt(mx + radius * Math.Cos(start + winkel * i / n), my + radius * Math.Sin(start + winkel * i / n))), new(q.X, q.Y)];
    }

    // ---------- Form aus Wandlängen ----------

    private enum Richtung { N, O, S, W }
    /// <summary>Laufrichtung einer Wand beim Umlauf im Uhrzeigersinn: Die Nordwand läuft nach Osten.</summary>
    private static (int X, int Y) Lauf(int r) => r switch { 0 => (1, 0), 1 => (0, -1), 2 => (-1, 0), _ => (0, 1) };

    [GeneratedRegex(@"^\s*([NOESW])[\s._-]*\d*\s*$", RegexOptions.IgnoreCase)] private static partial Regex Himmelsrichtung();

    /// <summary>„O“ ist Osten, außer es gibt auch „E“: Dann ist die Bezeichnung spanisch oder französisch (Oeste, Ouest).</summary>
    private static List<Richtung>? Richtungen(List<Wand> waende)
    {
        var b = waende.Select(w => Himmelsrichtung().Match(w.Nummer) is { Success: true } m ? char.ToUpperInvariant(m.Groups[1].Value[0]) : '?').ToList();
        if (b.Count == 0 || b.Contains('?')) return null;
        var ost = b.Contains('E');
        return [.. b.Select(c => c switch { 'N' => Richtung.N, 'S' => Richtung.S, 'W' => Richtung.W, 'E' => Richtung.O, _ => ost ? Richtung.W : Richtung.O })];
    }

    private static List<Kante>? AusWaenden(Raum r, List<Wand> waende, List<Formhinweis> hinweise)
    {
        if (waende.Count is 0 or > MaxWaende) return null;
        var richtung = Richtungen(waende);
        if (richtung is not null && richtung.Distinct().Count() == waende.Count)
        {
            // Höchstens eine Wand je Richtung: Rechteck, die Gegenseite ergänzt fehlende Längen
            Wand? Wa(Richtung x) => richtung.IndexOf(x) is >= 0 and var i ? waende[i] : null;
            double? L(Richtung x) => Wa(x)?.LaengeMm is > 0 and { } l ? l : null;
            double? Seite(Richtung x, Richtung y) => (L(x), L(y)) switch { ({ } p, { } q) => Gleich(p, q) ? (p + q) / 2 : -1, var (p, q) => p ?? q };
            var (b, t) = (Seite(Richtung.N, Richtung.S), Seite(Richtung.O, Richtung.W)); if (b < 0 || t < 0) return null;
            if (r.Flaeche is > 0 and { } f) { b ??= (double)f * 1e6 / t; t ??= (double)f * 1e6 / b; }
            return b is { } breite && t is { } tiefe ? Rechteck(breite, tiefe, [Wa(Richtung.N), Wa(Richtung.O), Wa(Richtung.S), Wa(Richtung.W)]) : null;
        }
        if (waende.Count < 4 || waende.Any(w => w.LaengeMm is not > 0)) return null;
        var suche = new Suche([.. waende.Select(w => (double)w.LaengeMm!)], r.Flaeche is > 0 and { } fl ? (double)fl * 1e6 : null);
        if (richtung is not null) suche.NachHimmelsrichtung([.. richtung.Select(x => (int)x)]); else suche.NachReihenfolge();
        if (suche.Beste is not { } folge) return null;
        if (r.Flaeche is not > 0 && waende.Count > 4) hinweise.Add(new("U_FormUnsicher"));
        return Ablaufen(folge, i => waende[i].LaengeMm!.Value, i => waende[i]);
    }

    private static bool Gleich(double a, double b) => Math.Abs(a - b) <= Math.Max(50, 0.02 * Math.Max(a, b));

    /// <summary>Läuft die Wände ab. Kleine Maßabweichungen gegenüberliegender Seiten werden ausgeglichen, damit sich der Umriss schließt.</summary>
    private static List<Kante> Ablaufen(IReadOnlyList<(int Wand, int Richtung)> folge, Func<int, double> laenge, Func<int, Wand?> wand)
    {
        double S(int r) => folge.Where(f => f.Richtung == r).Sum(f => laenge(f.Wand));
        double[] faktor = [1, 1, S(0) / S(2), S(1) / S(3)];
        var l = new List<Kante>(); double x = 0, y = 0;
        foreach (var (w, r) in folge)
        {
            var (dx, dy) = Lauf(r); var s = laenge(w) * faktor[r]; var (nx, ny) = (x + dx * s, y + dy * s);
            l.Add(new(wand(w), [new(x, y), new(nx, ny)])); (x, y) = (nx, ny);
        }
        return l;
    }

    private static List<Kante> Rechteck(double b, double t, Wand?[] w) => Ablaufen([(0, 0), (1, 1), (2, 2), (3, 3)], i => i % 2 == 0 ? b : t, i => w[i]);

    /// <summary>Flächengleiches Rechteck, möglichst mit einer bekannten Wandlänge.</summary>
    private static List<Kante>? AusFlaeche(Raum r, List<Wand> waende)
    {
        var laengen = waende.Where(w => w.LaengeMm is > 0).Select(w => (double)w.LaengeMm!).ToList(); double b, t;
        if (r.Flaeche is > 0 and { } f)
        {
            var mm2 = (double)f * 1e6; b = laengen.Count > 0 ? laengen.Max() : Math.Sqrt(mm2); t = mm2 / b;
            if (b / t is > 8 or < 0.125) b = t = Math.Sqrt(mm2);
        }
        else if (laengen.Count >= 2) (b, t) = (laengen[0], laengen[1]);
        else return null;
        var w = new Wand?[4]; var offen = new List<Wand>(); var richtung = Richtungen(waende);
        for (var i = 0; i < waende.Count; i++) { if (richtung is not null && w[(int)richtung[i]] is null) w[(int)richtung[i]] = waende[i]; else offen.Add(waende[i]); }
        foreach (var x in offen) { var i = Array.IndexOf(w, null); if (i >= 0) w[i] = x; }
        return Rechteck(b, t, w);
    }

    /// <summary>
    /// Sucht einen geschlossenen, rechtwinkligen Umriss ohne Überschneidung, dessen Fläche am besten passt.
    /// Die Zahl der Schritte ist begrenzt, damit ungewöhnliche Räume den Dienst nicht aufhalten.
    /// </summary>
    private sealed class Suche(double[] laengen, double? flaeche)
    {
        private readonly List<(int Wand, int Richtung)> _folge = []; private readonly List<Formpunkt> _punkte = [new(0, 0)];
        private readonly bool[] _benutzt = new bool[laengen.Length]; private int _schritte; private double _guete = double.MaxValue;
        private readonly double _toleranz = Math.Max(50, 0.005 * laengen.Sum());
        public List<(int Wand, int Richtung)>? Beste { get; private set; }

        /// <summary>Je Himmelsrichtung liegt die Reihenfolge fest, aber nicht, mit welcher Wand der Umlauf beginnt.</summary>
        public void NachHimmelsrichtung(int[] richtung)
        {
            var je = Enumerable.Range(0, 4).Select(r => Enumerable.Range(0, laengen.Length).Where(i => richtung[i] == r).ToList()).ToArray();
            if (je.Any(l => l.Count == 0) || !Schliesst(je.Select(l => l.Sum(i => laengen[i])).ToArray())) return;
            for (var o = 0; o < je[1].Count; o++) for (var s = 0; s < je[2].Count; s++) for (var w = 0; w < je[3].Count; w++)
            {
                int[] start = [0, o, s, w]; var zahl = new int[4];
                void Weiter(int letzte, int gerade)
                {
                    if (_folge.Count == laengen.Length) { Bewerten(gerade, (o > 0 ? 1 : 0) + (s > 0 ? 1 : 0) + (w > 0 ? 1 : 0)); return; }
                    for (var r = 0; r < 4; r++)
                    {
                        if (zahl[r] == je[r].Count || letzte >= 0 && r == (letzte + 2) % 4 || letzte < 0 && r != 0) continue;
                        var i = je[r][(start[r] + zahl[r]) % je[r].Count];
                        if (!Vor(i, r)) continue;
                        zahl[r]++; Weiter(r, gerade + (r == letzte ? 1 : 0)); zahl[r]--; Zurueck();
                    }
                }
                Weiter(-1, 0);
            }
        }

        /// <summary>Reihenfolge der Wände im Uhrzeigersinn; gesucht sind die Ecken.</summary>
        public void NachReihenfolge()
        {
            void Weiter(int letzte, int gerade)
            {
                var i = _folge.Count;
                if (i == laengen.Length) { Bewerten(gerade, 0); return; }
                foreach (var drehung in i == 0 ? [0] : new[] { 1, 3, 0 }) { var r = (letzte + drehung) % 4; if (!Vor(i, r)) continue; Weiter(r, gerade + (i > 0 && drehung == 0 ? 1 : 0)); Zurueck(); }
            }
            Weiter(0, 0);
        }

        private static bool Schliesst(double[] summe) => Gleich(summe[0], summe[2]) && Gleich(summe[1], summe[3]);

        private bool Vor(int wand, int richtung)
        {
            if (++_schritte > MaxSchritte) return false;
            var p = _punkte[^1]; var (dx, dy) = Lauf(richtung); var q = new Formpunkt(p.X + dx * laengen[wand], p.Y + dy * laengen[wand]);
            // Der Rest muss noch zum Anfang zurückreichen
            _benutzt[wand] = true; double rest = 0; for (var i = 0; i < laengen.Length; i++) if (!_benutzt[i]) rest += laengen[i];
            var letzte = _folge.Count == laengen.Length - 1;
            var ok = Math.Abs(q.X) + Math.Abs(q.Y) <= rest + 2 * _toleranz;
            for (var i = letzte ? 1 : 0; ok && i < _punkte.Count - 2; i++) ok = !Beruehrt(p, q, _punkte[i], _punkte[i + 1]);
            if (!ok) { _benutzt[wand] = false; return false; }
            _folge.Add((wand, richtung)); _punkte.Add(q); return true;
        }
        private void Zurueck() { _benutzt[_folge[^1].Wand] = false; _folge.RemoveAt(_folge.Count - 1); _punkte.RemoveAt(_punkte.Count - 1); }

        /// <summary>Achsparallele Strecken: Sie berühren sich genau dann, wenn sich ihre Rechtecke berühren.</summary>
        private static bool Beruehrt(Formpunkt a, Formpunkt b, Formpunkt c, Formpunkt d) =>
            Math.Min(a.X, b.X) <= Math.Max(c.X, d.X) + 1 && Math.Min(c.X, d.X) <= Math.Max(a.X, b.X) + 1 && Math.Min(a.Y, b.Y) <= Math.Max(c.Y, d.Y) + 1 && Math.Min(c.Y, d.Y) <= Math.Max(a.Y, b.Y) + 1;

        private void Bewerten(int gerade, int gedreht)
        {
            var summe = new double[4]; foreach (var (w, r) in _folge) summe[r] += laengen[w];
            if (summe.Any(s => s == 0) || !Schliesst(summe)) return;
            var inhalt = -Umlauf([.. _punkte.Take(_punkte.Count - 1)]); if (inhalt <= 0) return; // falscher Umlaufsinn
            // Zuerst zählt die Fläche, bei gleicher Fläche die einfachere Form
            var guete = (flaeche is { } f ? Math.Round(Math.Abs(inhalt - f) / f, 3) * 1000 : 0) + gerade * 0.1 + gedreht * 0.01;
            if (guete < _guete) (_guete, Beste) = (guete, [.. _folge]);
        }
    }

    // ---------- Bauteile in der Wand ----------

    private static List<Formteil> Teile(Wand w, double laenge, double hoehe, List<string> angenommen, List<string> frei, List<string> zuGross)
    {
        double Mass(int? wert, double ersatz, string name) { if (wert is > 0) return wert.Value; angenommen.Add(name); return ersatz; }
        var l = new List<Formteil>(); var fest = new List<int?>();
        foreach (var f in w.Fenster)
        {
            var (b, h) = (Mass(f.BreiteMm, 1000, f.Nummer), Mass(f.HoeheMm, 1200, f.Nummer)); double unten;
            if (f.BruestungMm is { } br) unten = br; else { unten = Math.Clamp(hoehe - h, 0, 900); angenommen.Add(f.Nummer); }
            l.Add(new("fenster", f.Nummer, 0, unten, b, h, 0, null, f.Id, f.AbstandMm is null, f.BruestungMm is null)); fest.Add(f.AbstandMm);
        }
        foreach (var s in w.Tuerseiten)
        {
            var name = s.Tuer?.Nummer ?? Texte.Art(typeof(Tuer));
            l.Add(new("tuer", name, 0, 0, Mass(s.Tuer?.BreiteMm, 1000, name), Mass(s.Tuer?.HoeheMm, 2000, name), 0, Farbton.Von(s.Tuer?.Farbe), s.TuerId, s.AbstandMm is null)); fest.Add(s.AbstandMm);
        }
        frei.AddRange(l.Where((_, i) => fest[i] is null).Select(t => t.Name));
        var oeffnungen = Verteilen(l, fest, laenge);

        // Heizkörper stehen ohne Angabe unter einem Fenster, sonst in der größten Lücke zwischen den Türen
        var belegt = oeffnungen.Where(t => t.Art == "tuer").Select(t => (t.Links, t.Links + t.Breite)).ToList(); var heiz = new List<Formteil>();
        foreach (var h in w.Heizkoerper.OrderBy(h => h.AbstandMm is null))
        {
            var name = $"{Texte.Art(typeof(Heizkoerper))} {h.Modell}".Trim(); var b = Mass(h.LaengeMm, 1000, name); double links;
            if (h.AbstandMm is { } a) links = a;
            else
            {
                bool Frei(double x) => belegt.All(z => x + b <= z.Item1 || x >= z.Item2);
                frei.Add(name);
                links = oeffnungen.Where(t => t.Art == "fenster").OrderByDescending(t => t.Breite).Select(t => Math.Clamp(t.Links + (t.Breite - b) / 2, 0, Math.Max(0, laenge - b))).Where(Frei).Cast<double?>().FirstOrDefault()
                    ?? Mitte(Luecke(belegt, laenge), b);
            }
            belegt.Add((links, links + b));
            heiz.Add(new("heizkoerper", name, links, 100, b, Mass(h.HoeheMm, 600, name), Mass(h.TiefeMm, 100, name), Farbton.Von(h.Farbe)));
        }

        // Was über die Wand hinausragt, wird beschnitten und gemeldet
        var alle = new List<Formteil>();
        foreach (var t in oeffnungen.Concat(heiz))
        {
            var (links, unten) = (Math.Clamp(t.Links, 0, laenge), Math.Clamp(t.Unten, 0, hoehe)); var (b, h) = (Math.Min(t.Links + t.Breite, laenge) - links, Math.Min(t.Unten + t.Hoehe, hoehe) - unten);
            if (t.Links < -1 || t.Links + t.Breite > laenge + 1 || t.Unten + t.Hoehe > hoehe + 1) zuGross.Add(t.Name);
            if (b > 1 && h > 1) alle.Add(t with { Links = links, Unten = unten, Breite = b, Hoehe = h });
        }
        for (var i = 0; i < alle.Count; i++) for (var j = i + 1; j < alle.Count; j++)
            if (alle[i] is { Art: not "heizkoerper" } p && alle[j] is { Art: not "heizkoerper" } q && p.Links + p.Breite > q.Links + 1 && q.Links + q.Breite > p.Links + 1 && p.Unten + p.Hoehe > q.Unten + 1 && q.Unten + q.Hoehe > p.Unten + 1) zuGross.Add(q.Name);
        return alle;
    }

    /// <summary>Öffnungen mit Abstand bleiben, wo sie sind; die übrigen kommen gleichmäßig in die freien Stücke.</summary>
    private static List<Formteil> Verteilen(List<Formteil> l, List<int?> fest, double laenge)
    {
        var erg = l.ToArray(); var belegt = new List<(double, double)>();
        for (var i = 0; i < l.Count; i++) if (fest[i] is { } a) { erg[i] = l[i] with { Links = a }; belegt.Add((a, a + l[i].Breite)); }
        if (belegt.Count == 0)
        {
            var luecke = (laenge - l.Sum(t => t.Breite)) / (l.Count + 1); double x = Math.Max(0, luecke);
            for (var i = 0; i < l.Count; i++) { erg[i] = l[i] with { Links = x }; x += l[i].Breite + Math.Max(0, luecke); }
            return [.. erg];
        }
        for (var i = 0; i < l.Count; i++) if (fest[i] is null) { var x = Mitte(Luecke(belegt, laenge), l[i].Breite); erg[i] = l[i] with { Links = x }; belegt.Add((x, x + l[i].Breite)); }
        return [.. erg];
    }
    private static double Mitte((double Von, double Bis) l, double breite) => Math.Max(0, (l.Von + l.Bis - breite) / 2);
    private static (double Von, double Bis) Luecke(List<(double Von, double Bis)> belegt, double laenge)
    {
        var beste = (Von: 0d, Bis: 0d); double x = 0;
        foreach (var (von, bis) in belegt.Order().Append((laenge, laenge))) { if (von - x > beste.Bis - beste.Von) beste = (x, von); x = Math.Max(x, bis); }
        return beste.Bis > 0 ? beste : (0, laenge);
    }

    // ---------- Geometrie ----------

    private static double Strecke(IReadOnlyList<Formpunkt> p) { double s = 0; for (var i = 1; i < p.Count; i++) s += Math.Sqrt((p[i].X - p[i - 1].X) * (p[i].X - p[i - 1].X) + (p[i].Y - p[i - 1].Y) * (p[i].Y - p[i - 1].Y)); return s; }
    private static double Flaeche(List<Kante> k) => Math.Abs(Umlauf([.. k.SelectMany(x => x.Punkte.Take(x.Punkte.Count - 1))]));
    /// <summary>Fläche mit Vorzeichen, positiv gegen den Uhrzeigersinn.</summary>
    private static double Umlauf(IReadOnlyList<Formpunkt> p) { double a = 0; for (var i = 0; i < p.Count; i++) { var q = p[(i + 1) % p.Count]; a += (p[i].X * q.Y - q.X * p[i].Y) / 2; } return a; }
}
