using System.Globalization;
using HubeSoft.Raumbuch.Fachlogik;
using HubeSoft.Raumbuch.Modell;
using Xbim.Common;
using Xbim.Ifc4;
using Xbim.Ifc4.ActorResource;
using Xbim.Ifc4.ExternalReferenceResource;
using Xbim.Ifc4.GeometricConstraintResource;
using Xbim.Ifc4.GeometryResource;
using Xbim.Ifc4.Interfaces;
using Xbim.Ifc4.GeometricModelResource;
using Xbim.Ifc4.Kernel;
using Xbim.Ifc4.MeasureResource;
using Xbim.Ifc4.ProductExtension;
using Xbim.Ifc4.ProfileResource;
using Xbim.Ifc4.DateTimeResource;
using Xbim.Ifc4.PropertyResource;
using Xbim.Ifc4.QuantityResource;
using Xbim.Ifc4.RepresentationResource;
using Xbim.Ifc4.SharedBldgElements;
using Xbim.Ifc4.UtilityResource;
using Xbim.IO.Memory;

namespace HubeSoft.Raumbuch.Ausgabe;

/// <summary>
/// IFC 4: Projekt, Gebäude, Geschosse, Räume mit Raumtyp (IfcSpaceType) und Ausstattung, Bereiche und Raumeinheiten (IfcZone) sowie Türen und Fenster,
/// mit Mengen (Qto) und Eigenschaften. Texte stehen in der Austauschsprache des Projekts, nicht in der des Nutzers. 3D-Geometrie haben nur Räume, deren Umriss und Lage aus einem Gebäudemodell stammen.
/// Räume behalten ihre GlobalId aus dem Modell; sonst folgt sie aus Art und Id und bleibt bei jedem Export gleich.
/// </summary>
public static class Ifc
{
    public static byte[] Schreiben(Projektdaten d) => InAustauschsprache(d.Projekt, () => Datei(d));

    /// <summary>Führt die Ausgabe in der Austauschsprache aus, damit jeder Nutzer dieselbe Datei erhält.</summary>
    internal static T InAustauschsprache<T>(Projekt p, Func<T> tun)
    {
        var (k, u) = (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture);
        try { CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = new CultureInfo(p.Austauschsprache.ToString().ToLowerInvariant()); return tun(); }
        finally { (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture) = (k, u); }
    }

    private static byte[] Datei(Projektdaten d)
    {
        using var m = new MemoryModel(new EntityFactoryIfc4());
        m.Header.FileName.Name = d.Projekt.Name; m.Header.FileName.OriginatingSystem = "HS-Raumbuch"; m.Header.FileName.PreprocessorVersion = "HS-Raumbuch";
        m.Header.FileDescription.Description.Clear(); m.Header.FileDescription.Description.Add("ViewDefinition [notYetAssigned]");
        using (var tx = m.BeginTransaction("Export")) { new Schreiber(m, d).Alles(); tx.Commit(); }
        using var s = new MemoryStream(); m.SaveAsStep21(s); return s.ToArray();
    }

    internal static string Kennung(string art, int id) => Kennungen.Von(art, id);

    private sealed class Schreiber(MemoryModel m, Projektdaten d)
    {
        private IEntityCollection I => m.Instances;
        private IfcAxis2Placement3D? _null; private IfcGeometricRepresentationContext? _raum3d;
        private readonly Dictionary<int, string> _kennungen = Kennungen.Raeume(d.Raeume);
        private readonly Dictionary<int, IfcSpace> _raeume = [];
        private readonly SortedDictionary<string, List<IfcDefinitionSelect>> _klassen = new(StringComparer.Ordinal);

        private T Neu<T>(string art, int id, string name, string? lang = null) where T : IfcRoot, IInstantiableEntity =>
            I.New<T>(x => { x.GlobalId = Kennung(art, id); x.Name = name; if (!string.IsNullOrEmpty(lang)) x.Description = lang; });

        private IfcLocalPlacement Lage(IfcObjectPlacement? zu, double z = 0, double x = 0, double y = 0) => I.New<IfcLocalPlacement>(p =>
        {
            p.PlacementRelTo = zu;
            p.RelativePlacement = (x, y, z) == (0, 0, 0) ? _null ??= Punkt(0) : Punkt(z, x, y);
        });
        private IfcAxis2Placement3D Punkt(double z, double x = 0, double y = 0) => I.New<IfcAxis2Placement3D>(a => a.Location = I.New<IfcCartesianPoint>(p => p.SetXYZ(x, y, z)));

        public void Alles()
        {
            var p = d.Projekt;
            var projekt = Neu<IfcProject>("Projekt", p.Id, p.Name, p.Bemerkung);
            if (p.Nummer is { } nr) projekt.LongName = $"{nr} {p.Name}";
            projekt.UnitsInContext = I.New<IfcUnitAssignment>(u =>
            {
                void E(IfcUnitEnum art, IfcSIUnitName name, IfcSIPrefix? vor = null) => u.Units.Add(I.New<IfcSIUnit>(s => { s.UnitType = art; s.Name = name; s.Prefix = vor; }));
                E(IfcUnitEnum.LENGTHUNIT, IfcSIUnitName.METRE, IfcSIPrefix.MILLI); E(IfcUnitEnum.AREAUNIT, IfcSIUnitName.SQUARE_METRE); E(IfcUnitEnum.VOLUMEUNIT, IfcSIUnitName.CUBIC_METRE);
                E(IfcUnitEnum.PLANEANGLEUNIT, IfcSIUnitName.RADIAN); E(IfcUnitEnum.THERMODYNAMICTEMPERATUREUNIT, IfcSIUnitName.DEGREE_CELSIUS); E(IfcUnitEnum.POWERUNIT, IfcSIUnitName.WATT); E(IfcUnitEnum.ILLUMINANCEUNIT, IfcSIUnitName.LUX);
            });
            projekt.RepresentationContexts.Add(_raum3d = I.New<IfcGeometricRepresentationContext>(c => { c.ContextType = "Model"; c.CoordinateSpaceDimension = 3; c.Precision = 0.01; c.WorldCoordinateSystem = _null ??= Punkt(0); }));

            var ort = Neu<IfcSite>("Standort", p.Id, p.Ort ?? p.Name); ort.CompositionType = IfcElementCompositionEnum.ELEMENT; ort.ObjectPlacement = Lage(null);
            Zerlegt(projekt, "Projekt", p.Id, [ort]);
            var gebaeude = new List<IfcObjectDefinition>();
            foreach (var g in p.Gebaeude)
            {
                var b = Neu<IfcBuilding>("Gebaeude", g.Id, g.Kurz, g.Bemerkung); b.LongName = g.Name; b.CompositionType = IfcElementCompositionEnum.ELEMENT; b.ObjectPlacement = Lage(ort.ObjectPlacement);
                if ((g.Strasse ?? g.Plz ?? g.Ort) is not null)
                    b.BuildingAddress = I.New<IfcPostalAddress>(a => { if (g.Strasse is { } s) a.AddressLines.Add(s); if (g.Plz is { } z) a.PostalCode = z; if (g.Ort is { } o) a.Town = o; });
                gebaeude.Add(b); Kennzeichen(b, g, "Gebaeude");
                Gebaeude(g, b);
            }
            if (gebaeude.Count > 0) Zerlegt(ort, "Standort", p.Id, gebaeude);
            Raumtypen(projekt);
            Klassifizierung(projekt);
        }

        private void Klasse(IKlassifiziert satz, params IEnumerable<IfcObjectDefinition> x)
        {
            if (satz.Klasse is not { } code) return;
            if (!_klassen.TryGetValue(code, out var l)) _klassen[code] = l = [];
            l.AddRange(x);
        }

        /// <summary>Codes als Verweise auf das Klassifikationssystem des Projekts. Das System hängt am Projekt, wie IFC es vorsieht.</summary>
        private void Klassifizierung(IfcProject projekt)
        {
            if (_klassen.Count == 0) return;
            var p = d.Projekt;
            var system = I.New<IfcClassification>(k => { k.Name = p.Klassifikationssystem ?? Texte.T("G_Klassifizierung"); if (p.Klassifikationsausgabe is { } a) k.Edition = a; });
            void Zu(string art, IfcClassificationSelect was, IEnumerable<IfcDefinitionSelect> x) => I.New<IfcRelAssociatesClassification>(r => { r.GlobalId = Kennung(art, p.Id); r.RelatingClassification = was; r.RelatedObjects.AddRange(x); });
            Zu("Klassifikation", system, [projekt]);
            foreach (var (code, x) in _klassen) Zu("Klasse|" + code, I.New<IfcClassificationReference>(k => { k.Identification = code; k.ReferencedSource = system; }), x);
        }

        /// <summary>Kennzeichen und Klasse als Eigenschaften, für Gebäude, Geschosse und Bereiche ohne weitere eigene Sätze.</summary>
        private void Kennzeichen(IfcObject x, Datensatz satz, string art)
        {
            if (satz is IKlassifiziert k) Klasse(k, x);
            foreach (var s in IfcMerkmale.Von(d, satz, art).Where(s => s.Name == IfcMerkmale.Vorsatz + "Kennzeichen")) Satz(x, s.Art, satz.Id, s.Name, [.. s.Merkmale.Select(V)]);
        }

        private void Raumtypen(IfcProject projekt)
        {
            if (d.Projekt.Raumtypen.Count == 0) return;
            var typen = new List<IfcSpaceType>();
            foreach (var t in d.Projekt.Raumtypen)
            {
                var x = Neu<IfcSpaceType>("Raumtyp", t.Id, t.Name, t.Bemerkung); x.PredefinedType = IfcSpaceTypeEnum.INTERNAL; typen.Add(x); Klasse(t, x);
                if (t.Nutzungsart is { } n) x.ElementType = d.Werte.KatalogText("Nutzungsart", n);
                if (IfcMerkmale.Raumtyp(d, t) is { } soll) x.HasPropertySets.Add(Eigenschaftssatz(soll.Art, t.Id, soll.Name, soll.Merkmale.Select(V)));
                var raeume = d.Raeume.Where(r => r.RaumtypId == t.Id && _raeume.ContainsKey(r.Id)).Select(r => _raeume[r.Id]).ToList();
                if (raeume.Count > 0) I.New<IfcRelDefinesByType>(r => { r.GlobalId = Kennung("RaumtypRaeume", t.Id); r.RelatingType = x; r.RelatedObjects.AddRange(raeume); });
            }
            I.New<IfcRelDeclares>(r => { r.GlobalId = Kennung("Raumtypen", d.Projekt.Id); r.RelatingContext = projekt; r.RelatedDefinitions.AddRange(typen); });
        }

        private void Gebaeude(Gebaeude g, IfcBuilding b)
        {
            var raeume = d.Raeume.Where(r => r.GebaeudeId == g.Id).ToList();
            var ifcRaeume = new Dictionary<int, IfcSpace>(); var geschosse = new List<IfcObjectDefinition>(); var jeGeschoss = new Dictionary<int, IfcBuildingStorey>();
            foreach (var e in g.Geschosse)
            {
                var st = Neu<IfcBuildingStorey>("Geschoss", e.Id, e.Kurz, e.Bemerkung); st.LongName = e.Name; st.Elevation = e.HoehenlageMm; st.CompositionType = IfcElementCompositionEnum.ELEMENT; st.ObjectPlacement = Lage(b.ObjectPlacement, e.HoehenlageMm);
                geschosse.Add(st); jeGeschoss[e.Id] = st; Kennzeichen(st, e, "Geschoss");
                var hier = raeume.Where(r => r.GeschossId == e.Id).ToList();
                foreach (var r in hier) ifcRaeume[r.Id] = Raum(r, st, e.HoehenlageMm);
                if (hier.Count > 0) Zerlegt(st, "Geschoss", e.Id, hier.Select(r => ifcRaeume[r.Id]));
            }
            if (geschosse.Count > 0) Zerlegt(b, "Gebaeude", g.Id, geschosse);
            foreach (var z in g.Bereiche)
            {
                var mit = raeume.Where(r => r.BereichId == z.Id).ToList();
                if (mit.Count == 0) continue;
                var zone = Neu<IfcZone>("Bereich", z.Id, z.Kurz, z.Bemerkung); zone.LongName = z.Name; Kennzeichen(zone, z, "Bereich");
                I.New<IfcRelAssignsToGroup>(r => { r.GlobalId = Kennung("BereichRaeume", z.Id); r.RelatingGroup = zone; r.RelatedObjects.AddRange(mit.Select(x => ifcRaeume[x.Id])); });
            }
            var gemeinsam = new List<IfcProduct>();
            foreach (var e in g.Raumeinheiten)
            {
                var mit = raeume.Where(r => r.RaumeinheitId == e.Id).ToList();
                if (mit.Count > 0)
                {
                    var zone = Neu<IfcZone>("Raumeinheit", e.Id, e.Kurz, e.Bemerkung); zone.LongName = e.Name; zone.ObjectType = Texte.Wert(e.Art); Klasse(e, zone);
                    foreach (var s in IfcMerkmale.Raumeinheit(d, e)) Satz(zone, s.Art, e.Id, s.Name, [.. s.Merkmale.Select(V)]);
                    I.New<IfcRelAssignsToGroup>(r => { r.GlobalId = Kennung("RaumeinheitRaeume", e.Id); r.RelatingGroup = zone; r.RelatedObjects.AddRange(mit.Select(x => ifcRaeume[x.Id])); });
                }
                if (d.Einheiten.Any(x => x.Id == e.Id)) gemeinsam.AddRange(Stuecke(e.Ausstattungen, b.ObjectPlacement));
            }
            // Gemeinsame Ausstattung gehört zu keinem Geschoss und hängt deshalb am Gebäude
            if (gemeinsam.Count > 0) I.New<IfcRelContainedInSpatialStructure>(r => { r.GlobalId = Kennung("AusstattungGebaeude", g.Id); r.RelatingStructure = b; r.RelatedElements.AddRange(gemeinsam); });
            // Öffnungselemente liegen im Geschoss des ersten angrenzenden Raums
            var enthalten = new Dictionary<int, List<IfcProduct>>();
            void Dazu(int geschoss, IfcProduct x) { if (!enthalten.TryGetValue(geschoss, out var l)) enthalten[geschoss] = l = []; l.Add(x); }
            foreach (var r in raeume)
                foreach (var f in r.Waende.SelectMany(w => w.Fenster))
                {
                    var x = Neu<IfcWindow>("Fenster", f.Id, f.Nummer, f.Bemerkung); x.Tag = f.Nummer; x.ObjectPlacement = Lage(jeGeschoss[r.GeschossId].ObjectPlacement); if (f.BreiteMm is { } fb) x.OverallWidth = fb; if (f.HoeheMm is { } fh) x.OverallHeight = fh;
                    x.PredefinedType = IfcWindowTypeEnum.WINDOW; Dazu(r.GeschossId, x);
                    Saetze(x, f, "Fenster", f.Id, "Pset_WindowCommon", [V("IsExternal", new IfcBoolean(true)), P("ThermalTransmittance", f.UWert, v => new IfcThermalTransmittanceMeasure(v)), P("SecurityRating", f.Einbruchschutz), P("FireRating", f.Brandschutz)]);
                }
            foreach (var t in d.Tueren.Where(t => t.GebaeudeId == g.Id && t.Seiten.Count > 0))
            {
                var geschoss = t.Seiten[0].Wand?.Raum?.GeschossId; if (geschoss is null) continue;
                var x = Neu<IfcDoor>("Tuer", t.Id, t.Nummer, t.Bemerkung); x.Tag = t.Nummer; x.ObjectPlacement = Lage(jeGeschoss[geschoss.Value].ObjectPlacement); if (t.BreiteMm is { } tb) x.OverallWidth = tb; if (t.HoeheMm is { } th) x.OverallHeight = th;
                x.PredefinedType = IfcDoorTypeEnum.DOOR; Dazu(geschoss.Value, x);
                Saetze(x, t, "Tuer", t.Id, "Pset_DoorCommon", [P("FireRating", t.Brandschutz), P("AcousticRating", t.Schalldaemmung is { } s ? $"{s} dB" : null), P("SecurityRating", t.Einbruchschutz), J("FireExit", t.Panikfunktion)]);
            }
            foreach (var (id, l) in enthalten) I.New<IfcRelContainedInSpatialStructure>(r => { r.GlobalId = Kennung("Enthalten", id); r.RelatingStructure = jeGeschoss[id]; r.RelatedElements.AddRange(l); });
        }

        private IfcSpace Raum(Raum r, IfcBuildingStorey st, int hoehenlage)
        {
            var x = Neu<IfcSpace>("Raum", r.Id, r.Nummer, r.Bemerkung); x.LongName = r.Bezeichnung; x.CompositionType = IfcElementCompositionEnum.ELEMENT; x.PredefinedType = IfcSpaceTypeEnum.INTERNAL; x.GlobalId = _kennungen[r.Id];
            if (!Koerper(x, r, st, hoehenlage)) x.ObjectPlacement = Lage(st.ObjectPlacement);
            if (r.Nutzungsart is { } n) x.ObjectType = d.Werte.KatalogText("Nutzungsart", n);
            var q = I.New<IfcElementQuantity>(e => { e.GlobalId = Kennung("RaumMengen", r.Id); e.Name = "Qto_SpaceBaseQuantities"; });
            void Menge<T>(string name, decimal? wert, Action<T, double> setzen) where T : IfcPhysicalQuantity, IInstantiableEntity { if (wert is { } w) q.Quantities.Add(I.New<T>(z => { z.Name = name; setzen(z, (double)w); })); }
            Menge<IfcQuantityArea>("NetFloorArea", r.Flaeche, (z, w) => z.AreaValue = w);
            Menge<IfcQuantityLength>("FinishCeilingHeight", r.HoeheMm, (z, w) => z.LengthValue = w);
            Menge<IfcQuantityVolume>("NetVolume", Berechnung.Volumen(r), (z, w) => z.VolumeValue = w);
            if (r.Waende.Count > 0)
            {
                Menge<IfcQuantityLength>("GrossPerimeter", Berechnung.UmfangBrutto(r) * 1000, (z, w) => z.LengthValue = w);
                Menge<IfcQuantityLength>("NetPerimeter", Berechnung.UmfangNetto(r, d.Abzug) * 1000, (z, w) => z.LengthValue = w);
                Menge<IfcQuantityArea>("NetWallArea", r.Waende.Sum(w => Berechnung.WandflaecheNetto(w, d.Abzug)), (z, w) => z.AreaValue = w);
            }
            if (q.Quantities.Count > 0) Zuordnen([x], q, "RaumMengenZu", r.Id); else m.Delete(q);
            Saetze(x, r, "Raum", r.Id, "Pset_SpaceCommon", [P("Reference", r.Nummer), V("IsExternal", new IfcBoolean(false)), J("HandicapAccessible", r.Barrierefrei)]);
            bool? kuehlung = SollIst.Vergleichen(r, d.Projekt).Any(z => z.Feld == nameof(r.MussKuehlung)) ? true : r.MussKuehlung;
            Satz(x, "RaumAnforderung", r.Id, "Pset_SpaceThermalRequirements", [P("SpaceTemperatureMin", r.TempWinter, v => new IfcThermodynamicTemperatureMeasure(v)), P("SpaceTemperatureMax", r.TempSommer, v => new IfcThermodynamicTemperatureMeasure(v)),
                P("MechanicalVentilationRate", Berechnung.Luftwechsel(r), v => new IfcCountMeasure(v)), J("AirConditioning", kuehlung)]);
            Satz(x, "RaumBelag", r.Id, "Pset_SpaceCoveringRequirements", [P("FloorCovering", Kat("Bodenaufbau", r.Bodenaufbau)), P("CeilingCovering", Kat("Deckenaufbau", r.Deckenaufbau)), P("WallCovering", Kat("Wandaufbau", r.Waende.Select(w => w.Aufbau).FirstOrDefault(a => a is not null)))]);
            if (r.Brandschutz is not null) Satz(x, "RaumBrand", r.Id, "Pset_SpaceFireSafetyRequirements", [P("FireRiskFactor", r.Brandschutz)]);
            Ausstattung(x, r); _raeume[r.Id] = x;
            return x;
        }

        /// <summary>Jedes Stück einzeln, damit Programme die Anzahl durch Zählen erhalten. Die Angaben teilen sich alle Stücke.</summary>
        private List<IfcProduct> Stuecke(IEnumerable<Ausstattung> ausstattung, IfcObjectPlacement ort)
        {
            var alle = new List<IfcProduct>();
            foreach (var a in ausstattung)
            {
                var stuecke = Enumerable.Range(1, a.Anzahl).Select(i =>
                {
                    var s = Neu<IfcFurnishingElement>("Ausstattung|" + i, a.Id, a.Bezeichnung, a.Bemerkung); s.ObjectType = a.Bezeichnung; s.ObjectPlacement = Lage(ort);
                    if (a.Inventarnummer is { } nr) s.Tag = nr;
                    return s;
                }).ToList();
                alle.AddRange(stuecke); Klasse(a, stuecke);
                foreach (var e in IfcMerkmale.Von(d, a, "Ausstattung")) Zuordnen(stuecke, Eigenschaftssatz(e.Art, a.Id, e.Name, e.Merkmale.Select(V)), e.Art + "Zu", a.Id);
            }
            return alle;
        }

        private void Ausstattung(IfcSpace x, Raum r)
        {
            var alle = Stuecke(r.Ausstattungen, x.ObjectPlacement);
            if (alle.Count > 0) I.New<IfcRelContainedInSpatialStructure>(e => { e.GlobalId = Kennung("AusstattungRaum", r.Id); e.RelatingStructure = x; e.RelatedElements.AddRange(alle); });
        }

        /// <summary>Grundriss als hochgezogener Körper. Ohne bekannte Lage bleibt der Raum ohne Geometrie, sonst lägen alle übereinander.</summary>
        private bool Koerper(IfcSpace x, Raum r, IfcBuildingStorey st, int hoehenlage)
        {
            if (Grundriss.LageLesen(r.Lage) is not { } lage || r.HoeheMm is not > 0 || Raumform.Von(r) is not { Quelle: Formquelle.Umriss } form) return false;
            var ecken = form.Waende.SelectMany(w => w.Punkte.SkipLast(1)).Reverse().ToList(); if (ecken.Count < 3) return false; // die Raumform läuft im Uhrzeigersinn, IFC andersherum
            x.ObjectPlacement = Lage(st.ObjectPlacement, lage.Z - hoehenlage, lage.X, lage.Y);
            var linie = I.New<IfcPolyline>(); var punkte = ecken.Select(e => I.New<IfcCartesianPoint>(p => p.SetXY(Math.Round(e.X, 3), Math.Round(e.Y, 3)))).ToList(); linie.Points.AddRange([.. punkte, punkte[0]]);
            var koerper = I.New<IfcExtrudedAreaSolid>(k =>
            {
                k.SweptArea = I.New<IfcArbitraryClosedProfileDef>(p => { p.ProfileType = IfcProfileTypeEnum.AREA; p.OuterCurve = linie; });
                k.Position = _null ??= Punkt(0); k.ExtrudedDirection = _oben ??= I.New<IfcDirection>(n => n.SetXYZ(0, 0, 1)); k.Depth = r.HoeheMm.Value;
            });
            x.Representation = I.New<IfcProductDefinitionShape>(f => f.Representations.Add(I.New<IfcShapeRepresentation>(s => { s.ContextOfItems = _raum3d; s.RepresentationIdentifier = "Body"; s.RepresentationType = "SweptSolid"; s.Items.Add(koerper); })));
            return true;
        }
        private IfcDirection? _oben;

        private string? Kat(string art, string? s) => s is null ? null : d.Werte.KatalogText(art, s);

        // ---------- Eigenschaften ----------

        /// <summary>Genormter Eigenschaftssatz und je Feldgruppe ein eigener Satz „HSRaumbuch_…“ mit allen Angaben.</summary>
        private void Saetze(IfcObject x, Datensatz satz, string art, int id, string norm, IfcPropertySingleValue?[] p)
        {
            Satz(x, art + "Norm", id, norm, p);
            if (satz is IKlassifiziert k) Klasse(k, x);
            foreach (var s in satz is Raum r ? IfcMerkmale.Raum(d, r) : IfcMerkmale.Von(d, satz, art)) Satz(x, s.Art, id, s.Name, [.. s.Merkmale.Select(V)], s.Beschreibung);
        }

        private void Satz(IfcObject x, string art, int id, string name, IfcPropertySingleValue?[] p, string? beschreibung = null)
        {
            var da = p.OfType<IfcPropertySingleValue>().ToList();
            if (da.Count == 0) return;
            var satz = Eigenschaftssatz(art, id, name, da); if (beschreibung is not null) satz.Description = beschreibung;
            Zuordnen([x], satz, art + "Zu", id);
        }
        private IfcPropertySet Eigenschaftssatz(string art, int id, string name, IEnumerable<IfcPropertySingleValue> p) =>
            I.New<IfcPropertySet>(e => { e.GlobalId = Kennung(art, id); e.Name = name; e.HasProperties.AddRange([.. p]); });

        private IfcPropertySingleValue? P(string name, string? text) => string.IsNullOrEmpty(text) ? null : V(name, new IfcLabel(text));
        private IfcPropertySingleValue? P(string name, decimal? wert, Func<double, IfcValue> art) => wert is { } w ? V(name, art((double)w)) : null;
        /// <summary>Nicht angegeben heißt nicht „nein“ und fehlt deshalb.</summary>
        private IfcPropertySingleValue? J(string name, bool? wert) => wert is { } w ? V(name, new IfcBoolean(w)) : null;
        private IfcPropertySingleValue V(IfcMerkmal m)
        {
            var p = V(m.Name, m.Wert switch
            {
                bool b => new IfcBoolean(b), int i => new IfcInteger(i), decimal z => new IfcReal((double)z), DateOnly t => new IfcDate(t.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)),
                var w => w.ToString() is { Length: > 255 } lang ? new IfcText(lang) : new IfcLabel(w.ToString())
            });
            p.Description = m.Beschreibung; return p;
        }
        private IfcPropertySingleValue V(string name, IfcValue wert) => I.New<IfcPropertySingleValue>(e => { e.Name = name; e.NominalValue = wert; });

        private void Zuordnen(IEnumerable<IfcObject> x, IfcPropertySetDefinition s, string art, int id) =>
            I.New<IfcRelDefinesByProperties>(r => { r.GlobalId = Kennung(art, id); r.RelatingPropertyDefinition = s; r.RelatedObjects.AddRange(x); });
        private void Zerlegt(IfcObjectDefinition ganzes, string art, int id, IEnumerable<IfcObjectDefinition> teile) =>
            I.New<IfcRelAggregates>(r => { r.GlobalId = Kennung(art + "Teile", id); r.RelatingObject = ganzes; r.RelatedObjects.AddRange(teile); });
    }
}
