using System.IO.Compression;
using HubeSoft.Raumbuch.Fachlogik;
using HubeSoft.Raumbuch.Modell;
using Xbim.Common;
using Xbim.Ifc4.Interfaces;
using Xbim.IO.Memory;

namespace HubeSoft.Raumbuch.Ausgabe;

/// <summary>Liest Gebäude, Geschosse, Räume und deren Einrichtung aus einem Gebäudemodell (IFC 2x3, IFC 4, auch als ifczip).</summary>
public static class IfcLesen
{
    public static List<Fundraum> Raeume(string datei, Werte werte)
    {
        using var m = Oeffnen(datei);
        var l = new List<Fundraum>(); var (laenge, flaeche, winkel) = Einheiten(m); var geometrie = new IfcGeometrie(laenge, winkel);
        // Einrichtung je Raum, gleich benannte Stücke zusammengezählt
        var einrichtung = m.Instances.OfType<IIfcRelContainedInSpatialStructure>().Where(r => r.RelatingStructure is IIfcSpace)
            .SelectMany(r => r.RelatedElements.OfType<IIfcFurnishingElement>().Select(e => (Raum: r.RelatingStructure.EntityLabel, Name: Text(e.ObjectType) ?? Text(e.Name) ?? "")))
            .Where(x => x.Name.Length > 0).ToLookup(x => x.Raum, x => x.Name);
        foreach (var s in m.Instances.OfType<IIfcSpace>())
        {
            var (geschoss, gebaeude) = (Ueber<IIfcBuildingStorey>(s), Ueber<IIfcBuilding>(s));
            var f = new Fundraum
            {
                Zeile = s.EntityLabel, Gebaeude = Text(gebaeude?.Name), GebaeudeName = Text(gebaeude?.LongName) ?? Text(gebaeude?.Name), Geschoss = Text(geschoss?.Name), GeschossName = Text(geschoss?.LongName) ?? Text(geschoss?.Name),
                HoehenlageMm = geschoss?.Elevation is { } h ? (int)Math.Round((double)h * laenge * 1000) : null
            };
            if (s.GlobalId.ToString() is { Length: 22 } kennung) f.IfcId = kennung;
            var (nummer, name) = (Text(s.Name), Text(s.LongName)); if (nummer is { Length: > 30 }) { f.Hinweise.Add($"{Texte.T("F_Raum_Nummer")} „{nummer}“"); nummer = nummer[..30]; }
            if (nummer is not null) f.Felder[nameof(Raum.Nummer)] = nummer; if (name is not null) f.Felder[nameof(Raum.Bezeichnung)] = name.Length > 100 ? name[..100] : name;
            var saetze = s.IsDefinedBy.Select(r => r.RelatingPropertyDefinition).ToList();
            var mengen = saetze.OfType<IIfcElementQuantity>().SelectMany(q => q.Quantities).ToList(); var k = geometrie.Raum(s, f.Hinweise);
            double? Fl(string n) => mengen.OfType<IIfcQuantityArea>().FirstOrDefault(q => Text(q.Name) == n) is { } q ? (double)q.AreaValue * flaeche : null;
            double? La(string n) => mengen.OfType<IIfcQuantityLength>().FirstOrDefault(q => Text(q.Name) == n) is { } q ? (double)q.LengthValue * laenge : null;
            var a = Fl("NetFloorArea") ?? Fl("GrossFloorArea") ?? k?.Flaeche * laenge * laenge; if (a > 0) f.Felder[nameof(Raum.Flaeche)] = Math.Round((decimal)a.Value, 2);
            var hm = La("FinishCeilingHeight") ?? La("NetHeight") ?? La("Height") ?? k?.Hoehe * laenge; if (hm > 0) f.Felder[nameof(Raum.HoeheMm)] = (int)Math.Round(hm.Value * 1000);
            if (k is not null)
            {
                var ecken = k.Umriss.Ecken(laenge * 1000); f.KantenMm = [.. k.Umriss.Kanten().Select(x => (int)Math.Round(x * laenge * 1000))]; f.Umriss = Grundriss.Schreiben(ecken);
                if (f.Umriss is not null) f.Lage = Grundriss.LageSchreiben(ecken.Min(e => e.X), ecken.Min(e => e.Y), k.Unten * laenge * 1000);
            }
            if (Text(s.ObjectType) is { } nutzung && Import.Wert(Feld.Von(typeof(Raum), nameof(Raum.Nutzungsart)), nutzung, werte, out var na)) f.Felder[nameof(Raum.Nutzungsart)] = na;
            foreach (var g in einrichtung[s.EntityLabel].GroupBy(x => x)) f.Ausstattung[g.Key] = g.Count();
            l.Add(f);
        }
        return [.. l.OrderBy(f => f.Gebaeude, Nummern.Natuerlich).ThenBy(f => f.Nummer, Nummern.Natuerlich)];
    }

    /// <summary>Gibt den Text des Modells weiter, bei .ifczip entpackt. Die Datei muss mit <see cref="Raeume"/> schon gelesen worden sein.</summary>
    public static async Task Weitergeben(string datei, Func<Stream, Task> an)
    {
        await using var s = File.OpenRead(datei); var kopf = new byte[2]; await s.ReadExactlyAsync(kopf); s.Position = 0;
        if (kopf is not [(byte)'P', (byte)'K']) { await an(s); return; }
        using var z = new ZipArchive(s); await using var e = z.Entries.First(x => x.Name.EndsWith(".ifc", StringComparison.OrdinalIgnoreCase)).Open(); await an(e);
    }

    private static MemoryModel Oeffnen(string datei)
    {
        try
        {
            using var s = File.OpenRead(datei); var kopf = new byte[2]; s.ReadExactly(kopf); s.Position = 0;
            if (kopf is not [(byte)'P', (byte)'K']) return MemoryModel.OpenReadStep21(s);
            using var z = new ZipArchive(s); var e = z.Entries.FirstOrDefault(x => x.Name.EndsWith(".ifc", StringComparison.OrdinalIgnoreCase)) ?? throw new InvalidDataException();
            if (e.Length > 1024L * 1024 * 1024) throw new InvalidDataException(); // entpackt unplausibel groß
            using var q = e.Open(); using var speicher = new MemoryStream(); q.CopyTo(speicher); speicher.Position = 0; return MemoryModel.OpenReadStep21(speicher);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException) { throw new InvalidDataException("I_IfcUngueltig", ex); }
    }

    /// <summary>Faktoren auf Meter, Quadratmeter und Bogenmaß.</summary>
    private static (double Laenge, double Flaeche, double Winkel) Einheiten(IModel m)
    {
        var l = m.Instances.OfType<IIfcProject>().FirstOrDefault()?.UnitsInContext?.Units.ToList() ?? [];
        static double Vor(IfcSIPrefix? p) => p switch { IfcSIPrefix.MILLI => 1e-3, IfcSIPrefix.CENTI => 1e-2, IfcSIPrefix.DECI => 1e-1, IfcSIPrefix.KILO => 1e3, _ => 1 };
        double? F(IfcUnitEnum art) => l.OfType<IIfcNamedUnit>().FirstOrDefault(u => u.UnitType == art) switch
        {
            IIfcSIUnit s => art == IfcUnitEnum.AREAUNIT ? Vor(s.Prefix) * Vor(s.Prefix) : Vor(s.Prefix),
            IIfcConversionBasedUnit c => Convert.ToDouble(c.ConversionFactor.ValueComponent.Value, System.Globalization.CultureInfo.InvariantCulture) * (c.ConversionFactor.UnitComponent is IIfcSIUnit s ? art == IfcUnitEnum.AREAUNIT ? Vor(s.Prefix) * Vor(s.Prefix) : Vor(s.Prefix) : 1),
            _ => null
        };
        var laenge = F(IfcUnitEnum.LENGTHUNIT) ?? 1; return (laenge, F(IfcUnitEnum.AREAUNIT) ?? laenge * laenge, F(IfcUnitEnum.PLANEANGLEUNIT) ?? 1);
    }

    private static string? Text(object? wert) => wert?.ToString()?.Trim() is { Length: > 0 } t ? t : null;
    private static T? Ueber<T>(IIfcObjectDefinition o) where T : class { for (var (x, i) = (o, 0); x is not null && i < 20; i++) { if (x is T t) return t; x = x.Decomposes.FirstOrDefault()?.RelatingObject; } return null; }
}
