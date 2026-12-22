using System.Collections.Concurrent;

namespace HubeSoft.Raumbuch.Web.Dienste;

/// <summary>Wer ist angemeldet, und wer hat welchen Raum geöffnet? Nur im Speicher, je offener Browsersitzung.</summary>
public sealed class Anwesenheit
{
    private sealed record Eintrag(string Name, int? RaumId, string? Raum);
    private readonly ConcurrentDictionary<object, Eintrag> _sitzungen = new();
    public event Action? Geaendert;

    public void Setzen(object sitzung, string name, int? raumId = null, string? raum = null) { _sitzungen[sitzung] = new(name, raumId, raum); Melden(); }
    public void Entfernen(object sitzung) { if (_sitzungen.TryRemove(sitzung, out _)) Melden(); }
    public List<string> ImRaum(int raumId, object ausser) => [.. _sitzungen.Where(s => s.Key != ausser && s.Value.RaumId == raumId).Select(s => s.Value.Name).Distinct().Order()];
    public List<(string Name, string? Raum)> Alle() => [.. _sitzungen.Values.Select(e => (e.Name, e.Raum)).Distinct().OrderBy(x => x.Name)];

    private void Melden()
    {
        foreach (var h in Geaendert?.GetInvocationList() ?? []) try { ((Action)h)(); } catch { /* beendete Sitzung */ }
    }
}
