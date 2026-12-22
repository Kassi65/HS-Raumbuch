using System.Globalization;
using System.Text;
using HubeSoft.Raumbuch.Modell;

namespace HubeSoft.Raumbuch.Ausgabe;

/// <summary>
/// Liest Heizkörperdaten nach VDI 3805 Blatt 6 (Satzarten 010, 100, 110, 700, 710.01, 710.02).
/// Die Normwärme wird je Baulänge ausgerechnet: Kennung M = Leistung je Meter, S = je Sektion, A und E = absolut.
/// Das Altprogramm übernahm nur die letzte Baulänge und den nicht umgerechneten Wert.
/// </summary>
public static class Vdi3805
{
    public const int Hoechstzahl = 200_000;

    public static List<VdiHeizkoerper> Lesen(Stream datei)
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        using var r = new StreamReader(datei, Encoding.GetEncoding(1252));
        var ergebnis = new List<VdiHeizkoerper>();
        string? firma = null, stand = null, art = null, serie = null, typ = null, kennung = null;
        int? hoehe = null, tiefe = null; decimal? sektion = null, blind = null;
        var laengen = new List<int>();
        while (r.ReadLine() is { } zeile)
        {
            var f = zeile.Split(';');
            string? T(int i) => i < f.Length && f[i].Trim() is { Length: > 0 } t ? t : null;
            decimal? Z(int i) => decimal.TryParse(T(i), NumberStyles.Number, CultureInfo.InvariantCulture, out var z) && Math.Abs(z) < 1_000_000_000 ? z : null;
            int? G(int i) => Z(i) is { } z ? (int)Math.Round(z, MidpointRounding.AwayFromZero) : null;
            switch (f[0].Trim())
            {
                case "010": firma = T(3); stand = T(4); break;
                case "100": art = T(3); serie = null; break;
                case "110": serie = T(4) is { } s4 && T(3) is { } s3 ? $"{s3} {s4}" : T(3) ?? T(4); break;
                case "700": hoehe = G(3); tiefe = G(4); typ = T(5); kennung = T(7); sektion = Z(8); blind = Z(10); laengen.Clear(); break;
                case "710.01" when G(2) is > 0 and { } l: laengen.Add(l); break;
                case "710.02" when firma is not null && Z(2) is { } leistung:
                    foreach (var l in laengen)
                    {
                        if (ergebnis.Count >= Hoechstzahl) throw new InvalidDataException("I_VdiUngueltig");
                        var wirksam = Math.Max(0, l - (blind ?? 0));
                        decimal? waerme = kennung switch
                        {
                            "M" => leistung * wirksam / 1000m,
                            "S" => sektion > 0 ? leistung * wirksam / sektion : null,
                            _ => leistung
                        };
                        ergebnis.Add(new()
                        {
                            Firma = firma, Stand = stand, Art = art, Serie = serie, Typ = typ, Kennung = kennung, BauhoeheMm = hoehe, BautiefeMm = tiefe, BaulaengeMm = l,
                            Normwaerme = waerme is { } w ? Math.Round(w, 1, MidpointRounding.AwayFromZero) : null, Exponent = Z(3)
                        });
                    }
                    break;
            }
        }
        return ergebnis.Count > 0 ? ergebnis : throw new InvalidDataException("I_VdiUngueltig");
    }
}
