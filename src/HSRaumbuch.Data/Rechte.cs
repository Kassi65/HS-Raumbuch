using HubeSoft.Raumbuch.Fachlogik;
using HubeSoft.Raumbuch.Modell;

namespace HubeSoft.Raumbuch.Daten;

/// <summary>Angemeldeter Nutzer. Rechte werden bei jeder Aktion neu aus der Datenbank gelesen, ein Entzug wirkt sofort.</summary>
public sealed record Nutzer(string Id, string Name);

public sealed record Rechte(bool Admin, Rolle? Rolle, Fachbereich Fach, bool Kostenhaken = false)
{
    /// <summary>Preise und Kosten sehen.</summary>
    public bool Kosten => Verwalten || Rolle is not null && Kostenhaken;
    public bool KostenAendern => Verwalten || Rolle == Modell.Rolle.Planung && Kostenhaken;
    public bool Lesen => Admin || Rolle is not null;
    public bool Verwalten => Admin || Rolle == Modell.Rolle.Verwaltung;
    /// <summary>Keiner = nur Verwaltung. Bei mehreren Fachbereichen genügt einer.</summary>
    public bool Aendern(Fachbereich f) => Verwalten || Rolle == Modell.Rolle.Planung && (Fach & f) != 0;
    public bool Aendern(Type typ) => typ == typeof(Preisposition) ? KostenAendern : typeof(IGewerkteil).IsAssignableFrom(typ) ? Baustelle(Fachbereich.Alle) : Aendern(FachVon(typ));
    /// <summary>Stand, Mängel und Prüfpunkte eines Gewerks melden; f = Fachbereich des Gewerks.</summary>
    public bool Baustelle(Fachbereich f) => Abnehmen || Aendern(f);
    /// <summary>Gewerke abnehmen, Abnahmen zurücknehmen und behobene Mängel als geprüft bestätigen.</summary>
    public bool Abnehmen => Verwalten || Rolle == Modell.Rolle.Bauleitung;
    /// <summary>Projektstände festhalten; löschen darf nur die Verwaltung.</summary>
    public bool StandSpeichern => Verwalten || Rolle is Modell.Rolle.Planung or Modell.Rolle.Bauleitung;
    /// <summary>Für Unterformulare, die sich nach dem Recht am übergeordneten Bauteil richten.</summary>
    public Rechte Nur(Type typ) => Aendern(typ) ? this : NurLesen;
    /// <summary>Für Ansichten, in denen unabhängig vom Recht nichts geändert wird.</summary>
    public Rechte NurLesen => new(false, Modell.Rolle.Lesen, Fachbereich.Keiner, Kosten);
    public static Fachbereich FachVon(Type typ) =>
        ((DatensatzartAttribute?)Attribute.GetCustomAttribute(typ, typeof(DatensatzartAttribute)))?.Fach ?? Fachbereich.Keiner;
}

public sealed class KeinZugriffException() : Exception("Kein Zugriff.");
public sealed class NichtGefundenException() : Exception("Datensatz nicht gefunden.");
public sealed class PruefException(IReadOnlyList<Pruefmeldung> meldungen) : Exception(string.Join(", ", meldungen.Select(m => $"{m.Feld}: {m.Schluessel}")))
{
    public IReadOnlyList<Pruefmeldung> Meldungen { get; } = meldungen;
    /// <summary>Satz, bei dem der Fehler auftrat (Sammelvorgänge).</summary>
    public Datensatz? Satz { get; init; }
}
/// <summary>Ein anderer Nutzer hat den Datensatz inzwischen gespeichert.</summary>
public sealed class KonfliktException(Datensatz aktuell) : Exception("Datensatz wurde zwischenzeitlich geändert.")
{
    public Datensatz Aktuell { get; } = aktuell;
}

/// <summary>Meldet Änderungen an alle offenen Sitzungen.</summary>
public sealed class Aenderungsmelder
{
    public event Action<int, int?, string>? Geaendert;
    public void Melden(int projektId, int? raumId, string nutzer)
    {
        foreach (var h in Geaendert?.GetInvocationList() ?? [])
            try { ((Action<int, int?, string>)h)(projektId, raumId, nutzer); } catch { /* eine beendete Sitzung darf andere nicht stören */ }
    }
}
