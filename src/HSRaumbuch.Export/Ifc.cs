using System.Security.Cryptography;
using System.Text;
using HubeSoft.Raumbuch.Fachlogik;
using HubeSoft.Raumbuch.Modell;
using Xbim.Common;
using Xbim.Ifc4;
using Xbim.Ifc4.ActorResource;
using Xbim.Ifc4.GeometricConstraintResource;
using Xbim.Ifc4.GeometryResource;
using Xbim.Ifc4.Interfaces;
using Xbim.Ifc4.GeometricModelResource;
using Xbim.Ifc4.Kernel;
using Xbim.Ifc4.MeasureResource;
using Xbim.Ifc4.ProductExtension;
using Xbim.Ifc4.ProfileResource;
using Xbim.Ifc4.PropertyResource;
using Xbim.Ifc4.QuantityResource;
using Xbim.Ifc4.RepresentationResource;
using Xbim.Ifc4.SharedBldgElements;
using Xbim.Ifc4.UtilityResource;
using Xbim.IO.Memory;

namespace HubeSoft.Raumbuch.Ausgabe;

/// <summary>
/// IFC 4: Projekt, Gebäude, Geschosse, Räume, Bereiche (IfcZone) sowie Türen und Fenster,
/// mit Mengen (Qto) und Eigenschaften. 3D-Geometrie haben nur Räume, deren Umriss und Lage aus einem Gebäudemodell stammen.
/// Räume behalten ihre GlobalId aus dem Modell; sonst folgt sie aus Art und Id und bleibt bei jedem Export gleich.
/// </summary>
public static class Ifc
{
    public static byte[] Schreiben(Projektdaten d)
    {
        using var m = new MemoryModel(new EntityFactoryIfc4());
        m.Header.FileName.Name = d.Projekt.Name; m.Header.FileName.OriginatingSystem = "HS-Raumbuch"; m.Header.FileName.PreprocessorVersion = "HS-Raumbuch";
        m.Header.FileDescription.Description.Clear(); m.Header.FileDescription.Description.Add("ViewDefinition [notYetAssigned]");
        using (var tx = m.BeginTransaction("Export")) { new Schreiber(m, d).Alles(); tx.Commit(); }
        using var s = new MemoryStream(); m.SaveAsStep21(s); return s.ToArray();
    }

    internal static string Kennung(string art, int id) => IfcGloballyUniqueId.ConvertToBase64(new Guid(SHA256.HashData(Encoding.UTF8.GetBytes($"HS-Raumbuch|{art}|{id}")).AsSpan(0, 16)));

    /// <summary>GlobalId je Raum-Id. Kennungen aus dem Modell gehen vor; jede kommt nur einmal vor, auch wenn zwei Räume dieselbe tragen.</summary>
    public static Dictionary<int, string> Raumkennungen(IEnumerable<Raum> raeume)
    {
        var l = new Dictionary<int, string>(); var vergeben = new HashSet<string>(StringComparer.Ordinal);
        foreach (var r in raeume.OrderBy(r => r.IfcId is null).ThenBy(r => r.Id))
            l[r.Id] = new[] { r.IfcId, Kennung("Raum", r.Id), Kennung("Raum|eigen", r.Id) }.First(k => k is not null && vergeben.Add(k))!;
        return l;
    }

    private sealed class Schreiber(MemoryModel m, Projektdaten d)
    {
        private IEntityCollection I => m.Instances;
        private IfcAxis2Placement3D? _null; private IfcGeometricRepresentationContext? _raum3d;
        private readonly Dictionary<int, string> _kennungen = Raumkennungen(d.Raeume);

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
                gebaeude.Add(b);
                Gebaeude(g, b);
            }
            if (gebaeude.Count > 0) Zerlegt(ort, "Standort", p.Id, gebaeude);
        }

        private void Gebaeude(Gebaeude g, IfcBuilding b)
        {
            var raeume = d.Raeume.Where(r => r.GebaeudeId == g.Id).ToList();
            var ifcRaeume = new Dictionary<int, IfcSpace>(); var geschosse = new List<IfcObjectDefinition>(); var jeGeschoss = new Dictionary<int, IfcBuildingStorey>();
            foreach (var e in g.Geschosse)
            {
                var st = Neu<IfcBuildingStorey>("Geschoss", e.Id, e.Kurz, e.Bemerkung); st.LongName = e.Name; st.Elevation = e.HoehenlageMm; st.CompositionType = IfcElementCompositionEnum.ELEMENT; st.ObjectPlacement = Lage(b.ObjectPlacement, e.HoehenlageMm);
                geschosse.Add(st); jeGeschoss[e.Id] = st;
                var hier = raeume.Where(r => r.GeschossId == e.Id).ToList();
                foreach (var r in hier) ifcRaeume[r.Id] = Raum(r, st, e.HoehenlageMm);
                if (hier.Count > 0) Zerlegt(st, "Geschoss", e.Id, hier.Select(r => ifcRaeume[r.Id]));
            }
            if (geschosse.Count > 0) Zerlegt(b, "Gebaeude", g.Id, geschosse);
            foreach (var z in g.Bereiche)
            {
                var mit = raeume.Where(r => r.BereichId == z.Id).ToList();
                if (mit.Count == 0) continue;
                var zone = Neu<IfcZone>("Bereich", z.Id, z.Kurz, z.Bemerkung); zone.LongName = z.Name;
                I.New<IfcRelAssignsToGroup>(r => { r.GlobalId = Kennung("BereichRaeume", z.Id); r.RelatingGroup = zone; r.RelatedObjects.AddRange(mit.Select(x => ifcRaeume[x.Id])); });
            }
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
                Saetze(x, t, "Tuer", t.Id, "Pset_DoorCommon", [P("FireRating", t.Brandschutz), P("AcousticRating", t.Schalldaemmung is { } s ? $"{s} dB" : null), P("SecurityRating", t.Einbruchschutz), V("FireExit", new IfcBoolean(t.Panikfunktion))]);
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
            if (q.Quantities.Count > 0) Zuordnen(x, q, "RaumMengenZu", r.Id); else m.Delete(q);
            Saetze(x, r, "Raum", r.Id, "Pset_SpaceCommon", [P("Reference", r.Nummer), V("IsExternal", new IfcBoolean(false)), V("HandicapAccessible", new IfcBoolean(r.Barrierefrei))]);
            Satz(x, "RaumAnforderung", r.Id, "Pset_SpaceThermalRequirements", [P("SpaceTemperatureMin", r.TempWinter, v => new IfcThermodynamicTemperatureMeasure(v)), P("SpaceTemperatureMax", r.TempSommer, v => new IfcThermodynamicTemperatureMeasure(v)),
                P("MechanicalVentilationRate", Berechnung.Luftwechsel(r), v => new IfcCountMeasure(v)), V("AirConditioning", new IfcBoolean(r.Kuehlung))]);
            Satz(x, "RaumBelag", r.Id, "Pset_SpaceCoveringRequirements", [P("FloorCovering", Kat("Bodenaufbau", r.Bodenaufbau)), P("CeilingCovering", Kat("Deckenaufbau", r.Deckenaufbau)), P("WallCovering", Kat("Wandaufbau", r.Waende.Select(w => w.Aufbau).FirstOrDefault(a => a is not null)))]);
            if (r.Brandschutz is not null) Satz(x, "RaumBrand", r.Id, "Pset_SpaceFireSafetyRequirements", [P("FireRiskFactor", r.Brandschutz)]);
            return x;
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
            foreach (var g in Feld.Von(satz.GetType()).GroupBy(f => f.Gruppe))
                Satz(x, art + g.Key, id, "HSRaumbuch_" + g.Key, [.. g.Select(f => (IfcPropertySingleValue?)(f.Lesen(satz) switch
                {
                    null or "" => null,
                    bool b => V(f.Name, new IfcBoolean(b)),
                    int i => V(f.Name, new IfcInteger(i)),
                    decimal z => V(f.Name, new IfcReal((double)z)),
                    var w => P(f.Name, d.Werte.Text(f, w))
                }))]);
        }

        private void Satz(IfcObject x, string art, int id, string name, IfcPropertySingleValue?[] p)
        {
            var da = p.OfType<IfcPropertySingleValue>().ToList();
            if (da.Count == 0) return;
            var s = I.New<IfcPropertySet>(e => { e.GlobalId = Kennung(art, id); e.Name = name; e.HasProperties.AddRange(da); });
            Zuordnen(x, s, art + "Zu", id);
        }

        private IfcPropertySingleValue? P(string name, string? text) => string.IsNullOrEmpty(text) ? null : V(name, new IfcLabel(text));
        private IfcPropertySingleValue? P(string name, decimal? wert, Func<double, IfcValue> art) => wert is { } w ? V(name, art((double)w)) : null;
        private IfcPropertySingleValue V(string name, IfcValue wert) => I.New<IfcPropertySingleValue>(e => { e.Name = name; e.NominalValue = wert; });

        private void Zuordnen(IfcObject x, IfcPropertySetDefinition s, string art, int id) =>
            I.New<IfcRelDefinesByProperties>(r => { r.GlobalId = Kennung(art, id); r.RelatingPropertyDefinition = s; r.RelatedObjects.Add(x); });
        private void Zerlegt(IfcObjectDefinition ganzes, string art, int id, IEnumerable<IfcObjectDefinition> teile) =>
            I.New<IfcRelAggregates>(r => { r.GlobalId = Kennung(art + "Teile", id); r.RelatingObject = ganzes; r.RelatedObjects.AddRange(teile); });
    }
}
