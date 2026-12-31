using HubeSoft.Raumbuch.Fachlogik;
using HubeSoft.Raumbuch.Modell;

namespace HubeSoft.Raumbuch.Ausgabe;

public sealed record Merkmal(Raum Raum, string Abschnitt, string Element, string Name, object? Wert, string? Einheit, string? Katalog, int Nachkomma);

/// <summary>Zerlegt Räume in Abschnitt, Element, Merkmal und Wert. Grundlage der Merkmalliste und der Raumblätter.</summary>
public static class Merkmale
{
    public static IEnumerable<Merkmal> Von(Projektdaten d)
    {
        foreach (var r in d.Raeume)
        {
            foreach (var m in Felder(r, r, Texte.Art(typeof(Raum)), Eigenmerkmale.Felder(d.Projekt, typeof(Raum)))) yield return m;
            foreach (var s in Liste.Von(nameof(Raum)).Spalten.Where(s => s.Berechnet))
                if (s.Lesen(new(r, r, null), d) is { } w && w is not "") yield return new(r, Texte.T("A_Berechnet"), Texte.Art(typeof(Raum)), s.Titel, w, s.Einheit, null, s.Nachkomma);
            if (r.Raumeinheit is { } e) yield return new(r, Texte.T("Typ_Raumeinheit"), $"{e.Kurz} {e.Name}", Texte.T("F_Art"), Texte.Wert(e.Art), null, null, 0);
            foreach (var z in SollIst.Vergleichen(r, d.Projekt)) yield return new(r, Texte.T("U_SollIst"), z.Titel, Texte.T("Typ_" + z.Herkunft), z.Soll, z.Angaben.Einheit, z.Angaben.Katalog, z.Angaben.Nachkomma);
            foreach (var (satz, name) in Teile(r))
                foreach (var m in Felder(r, satz, name)) yield return m;
        }
    }

    /// <summary>Alle Bauteile eines Raums mit lesbarem Namen.</summary>
    public static IEnumerable<(Datensatz Satz, string Name)> Teile(Raum r)
    {
        foreach (var w in r.Waende)
        {
            var wand = $"{Texte.Art(typeof(Wand))} {w.Nummer}";
            yield return (w, wand);
            foreach (var f in w.Fenster) yield return (f, $"{Texte.Art(typeof(Fenster))} {f.Nummer}");
            foreach (var s in w.Tuerseiten) { if (s.Tuer is { } t) yield return (t, $"{Texte.Art(typeof(Tuer))} {t.Nummer}"); yield return (s, $"{Texte.Art(typeof(Tuer))} {s.Tuer?.Nummer} · {wand}"); }
            foreach (var h in w.Heizkoerper) yield return (h, $"{Texte.Art(typeof(Heizkoerper))} · {wand}");
            foreach (var h in w.Sanitaerobjekte) yield return (h, $"{Texte.Art(typeof(Sanitaerobjekt))} · {wand}");
            foreach (var h in w.Medienanschluesse) yield return (h, $"{Texte.Art(typeof(Medienanschluss))} · {wand}");
        }
        foreach (var l in new IEnumerable<Datensatz>[] { r.Leuchten, r.Elektroanschluesse, r.Datenanschluesse, r.Brandmelder, r.Entwaesserungen, r.Entnahmestellen })
            foreach (var x in l) yield return (x, Texte.Art(x.GetType()));
        foreach (var a in r.Ausstattungen) yield return (a, a.Bezeichnung);
    }

    /// <summary>Ort eines Raums für die Kopfzeile von Raumblättern.</summary>
    public static string Ort(Raum r, bool raumtyp) => string.Join("  ·  ", new[] { r.Gebaeude?.Name, r.Geschoss?.Name, r.Bereich?.Name, r.Raumeinheit is { } e ? $"{e.Kurz} {e.Name}" : null, raumtyp ? r.Raumtyp?.Name : null }.Where(x => !string.IsNullOrEmpty(x)));

    /// <summary>Geltendes Soll mit Herkunft, Istwert und Ergebnis. Ohne Zeilen gibt es keine Anforderung.</summary>
    public static (string[] Kopf, List<string[]> Zeilen) Solltabelle(Projektdaten d, Raum r)
    {
        string Mit(string wert, string? einheit) => wert.Length == 0 || einheit is null ? wert : $"{wert} {einheit}";
        return ([Texte.T("A_Merkmal"), Texte.T("A_Soll"), Texte.T("U_Herkunft"), Texte.T("A_Ist"), Texte.T("U_Zustand")],
            [.. SollIst.Vergleichen(r, d.Projekt).Select(z => new[] { z.Titel, Mit(z.SollText(d.Werte), z.Angaben.Einheit), Texte.T("Typ_" + z.Herkunft), z.Ist is null ? "–" : Mit(z.IstText(d.Werte), z.Angaben.Einheit), Texte.Wert(z.Zustand) })]);
    }

    /// <summary>Felder für Raumblätter. Ein „Nein“ steht dort nur bei eigenen Merkmalen, die das Projektteam bewusst abfragt.</summary>
    public static IEnumerable<Feld> Angegeben(Projektdaten d, Raum r) => Eigenmerkmale.Alle(d.Projekt, typeof(Raum)).Where(f => f.Lesen(r) is var w && (f.Merkmal is not null ? w is not null : w is not (null or "" or false)));

    private static IEnumerable<Merkmal> Felder(Raum r, Datensatz satz, string element, IEnumerable<Feld>? eigene = null) =>
        from f in Feld.Von(satz.GetType()).Concat(eigene ?? []) let w = f.Lesen(satz) where w is not null and not ""
        select new Merkmal(r, satz is Raum ? Texte.Gruppe(f.Gruppe) : Texte.Mehrzahl(satz.GetType()), element, f.Titel(satz.GetType()), w, f.Angaben.Einheit, f.Angaben.Katalog, f.Angaben.Nachkomma);
}
