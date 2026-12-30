using System.Text.Json;

namespace HubeSoft.Raumbuch.Web.Dienste;

/// <summary>Inhalt von settings.json im Datenordner. Die Datei entsteht beim ersten Start.</summary>
public sealed class Einstellungen
{
    public int Port { get; set; } = 5443;
    /// <summary>Eigenes Zertifikat (PFX). Leer: Das Programm erzeugt selbst eines.</summary>
    public string? Certificate { get; set; }
    public string? CertificatePassword { get; set; }
    public int BackupHour { get; set; } = 2;
    public int BackupKeep { get; set; } = 14;
    /// <summary>Anderer Ordner für Sicherungen, etwa auf einer zweiten Platte.</summary>
    public string? BackupFolder { get; set; }

    public static Einstellungen Laden(string ordner)
    {
        var datei = Path.Combine(ordner, "settings.json");
        if (File.Exists(datei)) return JsonSerializer.Deserialize<Einstellungen>(File.ReadAllText(datei), Optionen) ?? new();
        var e = new Einstellungen();
        File.WriteAllText(datei, JsonSerializer.Serialize(e, Optionen));
        return e;
    }
    private static readonly JsonSerializerOptions Optionen = new() { WriteIndented = true, PropertyNameCaseInsensitive = true, ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };
}

/// <summary>Befehlszeile: /name oder /name:wert, auch mit „-“ oder „--“.</summary>
public sealed class Aufruf
{
    private static readonly string[] Bekannt = ["port", "data", "lang", "demo", "backup", "restore", "reset-admin", "version", "help", "?"];
    private readonly Dictionary<string, string?> _werte = new(StringComparer.OrdinalIgnoreCase);
    public List<string> Unbekannt { get; } = [];

    public Aufruf(string[] args)
    {
        foreach (var a in args)
        {
            var t = a.TrimStart('/', '-');
            var i = t.IndexOfAny([':', '=']);
            var name = i < 0 ? t : t[..i];
            if (a.Length == t.Length || !Bekannt.Contains(name, StringComparer.OrdinalIgnoreCase)) Unbekannt.Add(a);
            else _werte[name] = i < 0 ? null : t[(i + 1)..].Trim('"');
        }
    }
    public bool Hat(string name) => _werte.ContainsKey(name);
    public string? Wert(string name) => _werte.GetValueOrDefault(name);
}

public sealed record Pfade(string Ordner, string Sicherungen)
{
    public string Modelle => Path.Combine(Ordner, "modelle");
    public string Datenbank => Path.Combine(Ordner, "raumbuch.db");
    public static string Standard => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "HubeSoft", "HS-Raumbuch");
}
