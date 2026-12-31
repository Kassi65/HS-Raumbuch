using HubeSoft.Raumbuch.Modell;

namespace HubeSoft.Raumbuch.Fachlogik;

/// <summary>Meldung mit Textschlüssel, damit sie in jeder Sprache angezeigt werden kann.</summary>
public sealed record Pruefmeldung(string Feld, string Schluessel, params object?[] Werte);

public static class Pruefung
{
    public static List<Pruefmeldung> Pruefen(object satz)
    {
        var m = new List<Pruefmeldung>();
        foreach (var f in Feld.Von(satz.GetType()))
        {
            var w = f.Lesen(satz); var a = f.Angaben;
            if (a.Pflicht && (w is null || w is string s0 && string.IsNullOrWhiteSpace(s0))) { m.Add(new(f.Name, "Pruef_Pflicht")); continue; }
            if (w is string s && s.Length > a.Laenge) m.Add(new(f.Name, "Pruef_Laenge", a.Laenge));
            if (w is int or decimal)
            {
                var z = Convert.ToDouble(w);
                if (z < a.Min) m.Add(new(f.Name, "Pruef_Min", a.Min));
                else if (z > a.Max) m.Add(new(f.Name, "Pruef_Max", a.Max));
            }
            if (w is Enum e && !Enum.IsDefined(e.GetType(), e)) m.Add(new(f.Name, "Pruef_Ungueltig"));
        }
        if (satz is Ausstattung { InBetriebAb: { } von, Stilllegung: { } bis } && bis < von)
            m.Add(new(nameof(Ausstattung.Stilllegung), "Pruef_Zeitraum"));
        if (satz is Merkmaldefinition md) m.AddRange(Eigenmerkmale.Pruefen(md));
        if (satz is Preisposition pp)
        {
            if (Enum.IsDefined(pp.Einheit) && !Mengen.Einheiten(pp.Bauteilart).Contains(pp.Einheit)) m.Add(new(nameof(pp.Einheit), "Pruef_Einheit", string.Join(", ", Mengen.Einheiten(pp.Bauteilart).Select(e => Texte.Wert(e)))));
            if (pp.Zaehlweise == Zaehlweise.GeteiltesBauteil && pp.Bauteilart != Preisart.Wand) m.Add(new(nameof(pp.Zaehlweise), "Pruef_NurWand"));
            if (pp.Bauteilart == Preisart.Sockel && pp.Schluessel is not null) m.Add(new(nameof(pp.Schluessel), "Pruef_OhneSchluessel"));
        }
        if (satz is Raumstand rs && rs.SollEnde < rs.SollBeginn) m.Add(new(nameof(Raumstand.SollEnde), "Pruef_Zeitraum"));
        if (satz is Katalogeintrag { Art: "Gewerk", Fach: null }) m.Add(new(nameof(Katalogeintrag.Fach), "Pruef_Pflicht"));
        if (satz is Katalogeintrag { Art: "Pruefpunkt", Gewerk: null }) m.Add(new(nameof(Katalogeintrag.Gewerk), "Pruef_Pflicht"));
        if (satz is Wartung wa && new object?[] { (object?)wa.Ausstattung ?? wa.AusstattungId, (object?)wa.Heizkoerper ?? wa.HeizkoerperId, (object?)wa.Tuer ?? wa.TuerId, (object?)wa.Brandmelder ?? wa.BrandmelderId }.Count(x => x is not (null or 0)) != 1)
            m.Add(new("Bauteil", "Pruef_Pflicht"));
        if (satz is Ausstattung au && ((object?)au.Raum ?? au.RaumId) is null or 0 == ((object?)au.Raumeinheit ?? au.RaumeinheitId) is null or 0)
            m.Add(new(nameof(Ausstattung.RaumeinheitId), "Pruef_RaumOderEinheit"));
        return m;
    }
}

/// <summary>Kopiert benannte Feldgruppen (im Altprogramm: Kopieren nach Spaltenposition).</summary>
public static class Kopieren
{
    /// <param name="merkmale">Eigene Merkmale, die der Nutzer ändern darf.</param>
    public static IEnumerable<Feld> Felder(Type typ, IEnumerable<string> gruppen, IEnumerable<Feld>? merkmale = null) =>
        Feld.Von(typ).Concat(merkmale ?? []).Where(f => f.Angaben.Kopierbar && gruppen.Contains(f.Gruppe));

    public static IEnumerable<(Feld Feld, object? Alt, object? Neu)> Vorschau(object quelle, object ziel, IEnumerable<string> gruppen, IEnumerable<Feld>? merkmale = null) =>
        Felder(ziel.GetType(), gruppen, merkmale).Select(f => (f, f.Lesen(ziel), f.Lesen(quelle))).Where(x => !Equals(x.Item2, x.Item3));

    public static void Uebernehmen(object quelle, object ziel, IEnumerable<string> gruppen, IEnumerable<Feld>? merkmale = null)
    {
        foreach (var f in Felder(ziel.GetType(), gruppen, merkmale)) f.Schreiben(ziel, f.Lesen(quelle));
    }
}
