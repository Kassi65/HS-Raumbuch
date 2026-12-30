using System.Collections;
using System.Globalization;
using HubeSoft.Raumbuch.Fachlogik;
using Xbim.Ifc4.Interfaces;

namespace HubeSoft.Raumbuch.Ausgabe;

/// <summary>Grundriss eines Raums in Modelleinheiten und Modellachsen. Loecher ist die Fläche der Aussparungen, Unten die Höhe des Fußbodens.</summary>
internal sealed record Raumkoerper(Umriss Umriss, double Unten, double Hoehe, double Loecher)
{
    public double Flaeche => Umriss.Flaeche - Loecher;
}

/// <summary>
/// Ermittelt den Grundriss von Räumen aus der IFC-Geometrie: senkrecht hochgezogene Körper und Körper aus ebenen Flächen.
/// Es geht nur um Umriss, Lage und Höhe; was sich so nicht beschreiben lässt, wird gemeldet und nicht angenähert.
/// </summary>
internal sealed class IfcGeometrie(double laenge, double winkel)
{
    private readonly record struct Vektor(double X, double Y, double Z)
    {
        public static Vektor operator +(Vektor a, Vektor b) => new(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
        public static Vektor operator -(Vektor a, Vektor b) => new(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
        public static Vektor operator *(Vektor a, double f) => new(a.X * f, a.Y * f, a.Z * f);
        public double Mal(Vektor b) => X * b.X + Y * b.Y + Z * b.Z;
        public Vektor Kreuz(Vektor b) => new(Y * b.Z - Z * b.Y, Z * b.X - X * b.Z, X * b.Y - Y * b.X);
        public double Betrag => Math.Sqrt(Mal(this));
        public Vektor? Einheit => Betrag is > 1e-12 and var l ? this * (1 / l) : null;
    }

    /// <summary>Achsensystem: Ursprung und die Bilder der drei Achsen.</summary>
    private readonly record struct Achsen(Vektor O, Vektor X, Vektor Y, Vektor Z)
    {
        public static readonly Achsen Gleich = new(default, new(1, 0, 0), new(0, 1, 0), new(0, 0, 1));
        public Vektor Richtung(Vektor v) => X * v.X + Y * v.Y + Z * v.Z;
        public Vektor Punkt(Vektor v) => O + Richtung(v);
        public Achsen Mal(Achsen innen) => new(Punkt(innen.O), Richtung(innen.X), Richtung(innen.Y), Richtung(innen.Z));
        /// <summary>Umkehrung, nur für rechtwinklige Achsen der Länge 1.</summary>
        public Achsen Zurueck => new(new(-O.Mal(X), -O.Mal(Y), -O.Mal(Z)), new(X.X, Y.X, Z.X), new(X.Y, Y.Y, Z.Y), new(X.Z, Y.Z, Z.Z));
    }

    private const int MaxTiefe = 50;
    private const double Senkrecht = 0.9999;
    /// <summary>1 mm in Modelleinheiten; so genau müssen Ecken von Flächenkörpern zusammenpassen.</summary>
    private readonly double _mm = 0.001 / laenge;

    /// <summary>Größter Körper des Raums. Die Hinweise nennen, was nicht übernommen wurde.</summary>
    public Raumkoerper? Raum(IIfcSpace s, List<string> hinweise)
    {
        List<IIfcRepresentationItem> Teile(params string?[] art) => s.Representation?.Representations.Where(r => art.Contains(Kennung(r))).SelectMany(r => r.Items).ToList() ?? [];
        if (s.Representation is null) return null;
        var teile = Teile("Body", "Facetation", null);
        var fremd = new List<string>(); var l = new List<Raumkoerper>();
        if (Lage(s.ObjectPlacement, 0) is { } lage) foreach (var t in teile) Koerper(t, lage, l, fremd, 0); else fremd.Add(s.ObjectPlacement.GetType().Name);
        // Manche Programme geben für Räume nur die Grundrisslinie und einen Hüllquader aus
        if (l.Count == 0 && Lage(s.ObjectPlacement, 0) is { } ort && Grundrisslinie(Teile("FootPrint"), Teile("Box").OfType<IIfcBoundingBox>().FirstOrDefault(), ort) is { } linie) { l.Add(linie); fremd.Clear(); }
        if (l.Count == 0 && fremd.Count == 0) fremd.AddRange(s.Representation.Representations.SelectMany(r => r.Items).Select(i => i.GetType().Name));
        var groesster = l.MaxBy(k => k.Flaeche);
        if (groesster is null) hinweise.Add(Texte.F("I_IfcForm", string.Join(", ", fremd.Distinct())));
        else if (l.Count + fremd.Count > 1) hinweise.Add(Texte.F("I_IfcKoerper", l.Count + fremd.Count));
        if (groesster?.Loecher > 0) hinweise.Add(Texte.T("I_IfcLoecher"));
        return groesster;
    }
    private static string? Kennung(IIfcRepresentation r) => r.RepresentationIdentifier?.ToString() is { Length: > 0 } t ? t : null;

    // ---------- Lage ----------

    private static Vektor V(IIfcCartesianPoint? p) => p is null ? default : new(p.X, p.Y, p.Coordinates.Count > 2 ? p.Z : 0);
    private static Vektor? V(IIfcDirection? d) => d is null ? null : new Vektor(d.X, d.Y, d.DirectionRatios.Count > 2 ? d.Z : 0).Einheit;

    /// <summary>Lage im Modell; null, wenn sie anders als über Achsen angegeben ist (etwa an einem Raster).</summary>
    private static Achsen? Lage(IIfcObjectPlacement? p, int tiefe) => p switch
    {
        null => Achsen.Gleich,
        IIfcLocalPlacement l when tiefe < MaxTiefe => Lage(l.PlacementRelTo, tiefe + 1) is { } a ? a.Mal(Lage(l.RelativePlacement)) : null,
        _ => null
    };
    private static Achsen Lage(IIfcAxis2Placement? p)
    {
        switch (p)
        {
            case IIfcAxis2Placement3D a: return Dreibein(V(a.Location), V(a.Axis), V(a.RefDirection));
            case IIfcAxis2Placement2D a: return Dreibein(V(a.Location), null, V(a.RefDirection));
            default: return Achsen.Gleich;
        }
    }
    private static Achsen Dreibein(Vektor o, Vektor? achse, Vektor? bezug)
    {
        var z = achse ?? new(0, 0, 1); var r = bezug ?? new(1, 0, 0);
        var x = (r - z * r.Mal(z)).Einheit ?? (Math.Abs(z.X) < 0.9 ? new Vektor(1, 0, 0) - z * z.X : new Vektor(0, 1, 0) - z * z.Y).Einheit!.Value;
        return new(o, x, z.Kreuz(x), z);
    }
    private static Achsen Abbildung(IIfcCartesianTransformationOperator t)
    {
        var a3 = V((t as IIfcCartesianTransformationOperator3D)?.Axis3); var m = Dreibein(V(t.LocalOrigin), a3, V(t.Axis1)); var f = (double)t.Scl;
        var y = V(t.Axis2) is { } a2 && a2.Mal(m.Y) < 0 ? m.Y * -1 : m.Y; // gespiegelt
        return new(m.O, m.X * f, y * f, m.Z * f);
    }

    // ---------- Körper ----------

    private void Koerper(object teil, Achsen lage, List<Raumkoerper> l, List<string> fremd, int tiefe)
    {
        Raumkoerper? k = null;
        switch (teil)
        {
            case IIfcMappedItem m when tiefe < MaxTiefe:
                var quelle = lage.Mal(Abbildung(m.MappingTarget)).Mal(Lage(m.MappingSource.MappingOrigin).Zurueck);
                foreach (var t in m.MappingSource.MappedRepresentation.Items) Koerper(t, quelle, l, fremd, tiefe + 1);
                return;
            // Abgeschnitten wird bei Räumen fast immer nur oben, etwa unter Dachschrägen
            case IIfcBooleanResult { Operator: IfcBooleanOperator.DIFFERENCE } b when tiefe < MaxTiefe: Koerper(b.FirstOperand, lage, l, fremd, tiefe + 1); return;
            case IIfcExtrudedAreaSolid e: k = Hochgezogen(e, lage); break;
            case IIfcManifoldSolidBrep b: k = AusFlaechen(Flaechen(b.Outer), lage); break;
            case IIfcShellBasedSurfaceModel m: k = AusFlaechen(Alle(m.SbsmBoundary.OfType<IIfcConnectedFaceSet>()), lage); break;
            case IIfcFaceBasedSurfaceModel m: k = AusFlaechen(Alle(m.FbsmFaces), lage); break;
            case IIfcTriangulatedFaceSet f: k = AusFlaechen(Flaechen(f), lage); break;
            case IIfcPolygonalFaceSet f: k = AusFlaechen(Flaechen(f), lage); break;
        }
        if (k is not null) l.Add(k); else fremd.Add(teil.GetType().Name);
    }

    private Raumkoerper? Hochgezogen(IIfcExtrudedAreaSolid k, Achsen lage)
    {
        var a = k.Position is null ? lage : lage.Mal(Lage(k.Position));
        if (a.X.Kreuz(a.Y).Einheit is not { } n || Math.Abs(n.Z) < Senkrecht || V(k.ExtrudedDirection) is not { } r) return null;
        var hoch = a.Richtung(r); if (hoch.Einheit is not { } h || Math.Abs(h.Z) < Senkrecht) return null;
        var (aussen, innen) = Profil(k.SweptArea, a); if (aussen is null) return null;
        var hoehe = (double)k.Depth * hoch.Z; return new(aussen, a.O.Z + Math.Min(0, hoehe), Math.Abs(hoehe), innen);
    }

    /// <summary>Größte geschlossene Linie; weitere darin sind Aussparungen. Höhe 0, wenn kein Hüllquader dabei ist.</summary>
    private Raumkoerper? Grundrisslinie(List<IIfcRepresentationItem> teile, IIfcBoundingBox? quader, Achsen lage)
    {
        if (Math.Abs(lage.Z.Z) < Senkrecht) return null;
        var l = teile.SelectMany(t => t is IIfcGeometricSet m ? m.Elements.OfType<IIfcCurve>() : t is IIfcCurve c ? [c] : []).Select(c => Geschlossen(c, lage)).OfType<Umriss>().OrderByDescending(u => u.Flaeche).ToList();
        if (l.Count == 0) return null;
        var hoehe = quader is null ? 0 : (double)quader.ZDim; var unten = quader is null ? lage.O.Z : lage.Punkt(V(quader.Corner)).Z;
        return new(l[0], lage.Z.Z > 0 ? unten : unten - hoehe, hoehe, l.Skip(1).Where(u => l[0].Enthaelt(u.Punkte[0])).Sum(u => u.Flaeche));
    }

    private (Umriss?, double) Profil(IIfcProfileDef p, Achsen a)
    {
        switch (p)
        {
            case IIfcArbitraryClosedProfileDef f:
                return (Geschlossen(f.OuterCurve, a), f is IIfcArbitraryProfileDefWithVoids m ? m.InnerCurves.Sum(c => Geschlossen(c, a)?.Flaeche ?? 0) : 0);
            case IIfcRectangleProfileDef r:
                var (x, y) = ((double)r.XDim / 2, (double)r.YDim / 2);
                return (Umriss([(new(-x, -y), 0), (new(x, -y), 0), (new(x, y), 0), (new(-x, y), 0)], a.Mal(Lage(r.Position))), 0);
            case IIfcCircleProfileDef k: return (Umriss(Kreis(k.Radius), a.Mal(Lage(k.Position))), 0);
            default: return (null, 0);
        }
    }

    // ---------- Kurven ----------

    /// <summary>Ecke mit der Wölbung der folgenden Kante, noch im Achsensystem des Profils.</summary>
    private readonly record struct Stelle(double X, double Y)
    {
        public double Bis(Stelle b) => Math.Sqrt((X - b.X) * (X - b.X) + (Y - b.Y) * (Y - b.Y));
    }
    private static List<(Stelle Ort, double Bogen)> Kreis(double r) => [(new(-r, 0), 1), (new(r, 0), 1)];

    private Umriss? Geschlossen(IIfcCurve c, Achsen a)
    {
        if (c is IIfcCircle k) return Umriss(Kreis(k.Radius), a.Mal(Lage(k.Position)));
        if (Zug(c, 0) is not { Count: > 2 } l || l[0].Ort.Bis(l[^1].Ort) > Math.Max(_mm, 1e-9)) return null;
        l.RemoveAt(l.Count - 1); return Umriss(l, a);
    }

    private static Umriss? Umriss(List<(Stelle Ort, double Bogen)> l, Achsen a)
    {
        var gespiegelt = a.X.X * a.Y.Y - a.X.Y * a.Y.X < 0;
        var u = new Umriss("", [.. l.Select(s => a.Punkt(new(s.Ort.X, s.Ort.Y, 0))).Select(p => new Punkt(p.X, p.Y))], [.. l.Select(s => gespiegelt ? -s.Bogen : s.Bogen)]);
        return u.Flaeche > 0 ? u : null;
    }

    /// <summary>Linienzug mit Anfangs- und Endpunkt; null bei Kurven, die nicht aus Geraden und Kreisbögen bestehen.</summary>
    private List<(Stelle Ort, double Bogen)>? Zug(IIfcCurve c, int tiefe)
    {
        switch (c)
        {
            case IIfcPolyline p: return [.. p.Points.Select(q => (new Stelle(q.X, q.Y), 0.0))];
            case IIfcIndexedPolyCurve p: return Indiziert(p);
            case IIfcTrimmedCurve t: return Begrenzt(t);
            case IIfcCompositeCurve k when tiefe < MaxTiefe:
                var l = new List<(Stelle Ort, double Bogen)>();
                foreach (var s in k.Segments)
                {
                    if (Zug(s.ParentCurve, tiefe + 1) is not { Count: > 1 } z) return null;
                    if (!s.SameSense) z = Umgekehrt(z);
                    if (l.Count > 0) { if (l[^1].Ort.Bis(z[0].Ort) > 10 * _mm) return null; l.RemoveAt(l.Count - 1); }
                    l.AddRange(z);
                }
                return l;
            default: return null;
        }
    }
    private static List<(Stelle Ort, double Bogen)> Umgekehrt(List<(Stelle Ort, double Bogen)> l) => [.. Enumerable.Range(0, l.Count).Select(i => (l[l.Count - 1 - i].Ort, i == l.Count - 1 ? 0 : -l[l.Count - 2 - i].Bogen))];

    private static List<(Stelle Ort, double Bogen)>? Indiziert(IIfcIndexedPolyCurve p)
    {
        if (p.Points is not IIfcCartesianPointList2D liste) return null;
        var orte = liste.CoordList.Select(q => new Stelle(q[0], q[1])).ToList();
        if (p.Segments.Count == 0) return [.. orte.Select(o => (o, 0.0))];
        var l = new List<(Stelle Ort, double Bogen)>();
        foreach (var s in p.Segments)
        {
            var n = ((IEnumerable)((Xbim.Common.IExpressValueType)s).Value).Cast<object>().Select(i => Convert.ToInt32(i.ToString(), CultureInfo.InvariantCulture) - 1).ToList();
            if (n.Count < 2 || n.Any(i => i < 0 || i >= orte.Count)) return null;
            if (l.Count > 0) l.RemoveAt(l.Count - 1); // Anfang ist das Ende des vorigen Abschnitts
            if (s is Xbim.Ifc4.GeometryResource.IfcArcIndex) { if (n.Count != 3) return null; l.Add((orte[n[0]], Bogen(orte[n[0]], orte[n[1]], orte[n[2]]))); l.Add((orte[n[2]], 0)); }
            else l.AddRange(n.Select(i => (orte[i], 0.0)));
        }
        return l;
    }
    /// <summary>Wölbung eines Bogens durch drei Punkte: Tangens eines Viertels des Öffnungswinkels, positiv gegen den Uhrzeigersinn.</summary>
    private static double Bogen(Stelle a, Stelle m, Stelle b)
    {
        var (x1, y1, x2, y2) = (m.X - a.X, m.Y - a.Y, b.X - m.X, b.Y - m.Y);
        return Math.Tan(Math.Atan2(x1 * y2 - y1 * x2, x1 * x2 + y1 * y2) / 2);
    }

    private List<(Stelle Ort, double Bogen)>? Begrenzt(IIfcTrimmedCurve t)
    {
        static (Stelle?, double?) Grenze(IEnumerable<IIfcTrimmingSelect> g) => (g.OfType<IIfcCartesianPoint>().Select(p => (Stelle?)new Stelle(p.X, p.Y)).FirstOrDefault(),
            g.OfType<Xbim.Ifc4.MeasureResource.IfcParameterValue>().Select(p => (double?)(double)p).FirstOrDefault());
        var (p1, w1) = Grenze(t.Trim1); var (p2, w2) = Grenze(t.Trim2);
        if (t.BasisCurve is IIfcLine g)
        {
            var (o, r) = (V(g.Pnt), (V(g.Dir.Orientation) ?? default) * (double)g.Dir.Magnitude);
            Stelle? Auf(Stelle? p, double? w) => p ?? (w is { } u ? new(o.X + r.X * u, o.Y + r.Y * u) : null);
            return Auf(p1, w1) is { } a && Auf(p2, w2) is { } b ? [(a, 0), (b, 0)] : null;
        }
        if (t.BasisCurve is not IIfcCircle k) return null;
        var achsen = Lage(k.Position); var radius = (double)k.Radius;
        double? Winkel(Stelle? p, double? w) => w is { } u ? u * winkel : p is { } q && new Vektor(q.X, q.Y, 0) - achsen.O is var d ? Math.Atan2(d.Mal(achsen.Y), d.Mal(achsen.X)) : null;
        if (Winkel(p1, w1) is not { } von || Winkel(p2, w2) is not { } bis) return null;
        var weg = t.SenseAgreement ? bis - von : von - bis; weg -= 2 * Math.PI * Math.Floor(weg / (2 * Math.PI)); if (weg < 1e-9) weg = 2 * Math.PI;
        if (!t.SenseAgreement) weg = -weg;
        Stelle Bei(double w) { var v = achsen.Punkt(new(radius * Math.Cos(w), radius * Math.Sin(w), 0)); return new(v.X, v.Y); }
        // Zwei Hälften, weil sich ein Vollkreis nicht als eine Kante beschreiben lässt
        var bogen = Math.Tan(weg / 8); return [(Bei(von), bogen), (Bei(von + weg / 2), bogen), (Bei(von + weg), 0)];
    }

    // ---------- Körper aus ebenen Flächen ----------

    private static IEnumerable<List<List<Vektor>>> Alle(IEnumerable<IIfcConnectedFaceSet> s) => s.SelectMany(Flaechen);
    /// <summary>Je Fläche ihre Ränder, der äußere und die Löcher.</summary>
    private static IEnumerable<List<List<Vektor>>> Flaechen(IIfcConnectedFaceSet s) => s.CfsFaces.Select(f => f.Bounds.Select(b => b.Bound).OfType<IIfcPolyLoop>().Select(p => p.Polygon.Select(q => V(q)).ToList()).ToList());
    private static IEnumerable<List<List<Vektor>>> Flaechen(IIfcTessellatedFaceSet s)
    {
        var orte = s.Coordinates.CoordList.Select(p => new Vektor(p[0], p[1], p[2])).ToList();
        var umweg = (s switch { IIfcTriangulatedFaceSet t => t.PnIndex, IIfcPolygonalFaceSet p => p.PnIndex, _ => null })?.Select(i => Convert.ToInt32(i.ToString(), CultureInfo.InvariantCulture)).ToList();
        List<Vektor> Rand(IEnumerable<Xbim.Ifc4.MeasureResource.IfcPositiveInteger> n) => [.. n.Select(i => Convert.ToInt32(i.ToString(), CultureInfo.InvariantCulture)).Select(i => orte[(umweg is { Count: > 0 } ? umweg[i - 1] : i) - 1])];
        return s switch
        {
            IIfcTriangulatedFaceSet t => t.CoordIndex.Select(d => new List<List<Vektor>> { Rand(d) }),
            IIfcPolygonalFaceSet p => p.Faces.Select(f => new[] { Rand(f.CoordIndex) }.Concat(f is IIfcIndexedPolygonalFaceWithVoids v ? v.InnerCoordIndices.Select(i => Rand(i)) : []).ToList()),
            _ => []
        };
    }

    /// <summary>Rand der untersten waagerechten Flächen: Kanten, die zwei Flächen gemeinsam haben, liegen innen und fallen weg.</summary>
    private Raumkoerper? AusFlaechen(IEnumerable<List<List<Vektor>>> flaechen, Achsen lage)
    {
        List<List<List<Vektor>>> alle;
        try { alle = [.. flaechen.Select(f => f.Select(r => r.Select(lage.Punkt).ToList()).ToList())]; } catch (ArgumentOutOfRangeException) { return null; }
        var orte = alle.SelectMany(f => f).SelectMany(r => r).ToList(); if (orte.Count == 0) return null;
        var (unten, oben) = (orte.Min(p => p.Z), orte.Max(p => p.Z)); if (oben - unten < _mm) return null;

        (long, long) Knoten(Vektor p) => ((long)Math.Round(p.X / _mm), (long)Math.Round(p.Y / _mm));
        var stelle = new Dictionary<(long, long), Punkt>(); var kanten = new HashSet<((long, long) A, (long, long) B)>();
        foreach (var rand in alle.Where(f => f.All(r => r.All(p => p.Z - unten < 2 * _mm))).SelectMany(f => f))
            for (var i = 0; i < rand.Count; i++)
            {
                var (p, q) = (rand[i], rand[(i + 1) % rand.Count]); var (a, b) = (Knoten(p), Knoten(q)); if (a == b) continue;
                stelle.TryAdd(a, new(p.X, p.Y)); stelle.TryAdd(b, new(q.X, q.Y));
                var k = a.CompareTo(b) < 0 ? (a, b) : (b, a); if (!kanten.Add(k)) kanten.Remove(k);
            }

        var nachbarn = kanten.SelectMany(k => new[] { (Von: k.A, Nach: k.B), (Von: k.B, Nach: k.A) }).GroupBy(k => k.Von).ToDictionary(g => g.Key, g => g.Select(k => k.Nach).ToList());
        var raender = new List<Umriss>();
        while (nachbarn.FirstOrDefault(n => n.Value.Count > 0) is { Value: not null } anfang)
        {
            var l = new List<(long, long)>(); var hier = anfang.Key;
            do
            {
                if (nachbarn[hier] is not { Count: > 0 } weiter) return null; // Rand nicht geschlossen
                var naechster = weiter[0]; weiter.RemoveAt(0); nachbarn[naechster].Remove(hier); l.Add(hier); hier = naechster;
            } while (hier != anfang.Key);
            if (l.Count > 2) raender.Add(new("", [.. l.Select(k => stelle[k])], new double[l.Count]));
        }
        if (raender.MaxBy(r => r.Flaeche) is not { Flaeche: > 0 } aussen) return null;
        // Ränder außerhalb des größten sind getrennte Teilflächen; ein einzelner Umriss kann sie nicht beschreiben
        var rest = raender.Where(r => r != aussen).ToList(); if (rest.Any(r => !aussen.Enthaelt(r.Punkte[0]))) return null;
        return new(aussen, unten, oben - unten, rest.Sum(r => r.Flaeche));
    }
}
