using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using HubeSoft.Raumbuch.Modell;

namespace HubeSoft.Raumbuch.Fachlogik;

/// <summary>GlobalIds für IFC, 22 Zeichen. Sie folgen aus Art und Id und bleiben deshalb bei jeder Ausgabe gleich.</summary>
public static class Kennungen
{
    private const string Zeichen = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz_$";

    public static string Von(string art, int id) => Kurz(new Guid(SHA256.HashData(Encoding.UTF8.GetBytes($"HS-Raumbuch|{art}|{id}")).AsSpan(0, 16)));

    /// <summary>Schreibweise der IFC-Norm für eine Guid.</summary>
    public static string Kurz(Guid g)
    {
        var w = BinaryPrimitives.ReadUInt128BigEndian(g.ToByteArray(bigEndian: true)); var z = new char[22];
        for (var i = 21; i >= 0; i--, w >>= 6) z[i] = Zeichen[(int)(w & 63)];
        return new(z);
    }

    /// <summary>GlobalId je Raum-Id. Kennungen aus dem Modell gehen vor; jede kommt nur einmal vor, auch wenn zwei Räume dieselbe tragen.</summary>
    public static Dictionary<int, string> Raeume(IEnumerable<Raum> raeume)
    {
        var l = new Dictionary<int, string>(); var vergeben = new HashSet<string>(StringComparer.Ordinal);
        foreach (var r in raeume.OrderBy(r => r.IfcId is null).ThenBy(r => r.Id))
            l[r.Id] = new[] { r.IfcId, Von("Raum", r.Id), Von("Raum|eigen", r.Id) }.First(k => k is not null && vergeben.Add(k))!;
        return l;
    }
}
