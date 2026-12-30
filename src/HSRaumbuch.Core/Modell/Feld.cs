using System.Collections.Concurrent;
using System.Reflection;

namespace HubeSoft.Raumbuch.Modell;

/// <summary>Fachbereich, der einen Datensatz oder eine Feldgruppe ändern darf.</summary>
[Flags]
public enum Fachbereich { Keiner = 0, Architektur = 1, HLS = 2, ELT = 4, Labor = 8, Alle = 15 }

/// <summary>
/// Beschreibt ein Fachfeld. Formulare, Listen, Export, Import, Kopieren und Rechteprüfung
/// lesen ausschließlich diese Angaben – ein neues Feld braucht nur Eigenschaft und Texte.
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class FeldAttribute(string gruppe) : Attribute
{
    public string Gruppe { get; } = gruppe;
    public string? Einheit { get; init; }
    public double Min { get; init; } = double.NaN;
    public double Max { get; init; } = double.NaN;
    /// <summary>Art der Auswahlwerte im Katalog.</summary>
    public string? Katalog { get; init; }
    public int Laenge { get; init; } = 100;
    public int Nachkomma { get; init; } = 2;
    public bool Pflicht { get; init; }
    public bool Mehrzeilig { get; init; }
    /// <summary>Nicht kopierbar sind Nummern und Werte, die an den einzelnen Raum gebunden sind.</summary>
    public bool Kopierbar { get; init; } = true;
    /// <summary>Preis oder Kostenangabe: nur mit dem Kostenrecht sichtbar. Die Eigenschaft muss „leer“ zulassen.</summary>
    public bool Kosten { get; init; }
    /// <summary>Ändern dürfen nur Administratoren des Programms, nicht die Verwaltung des Projekts.</summary>
    public bool NurAdmin { get; init; }
}

[AttributeUsage(AttributeTargets.Class)]
public sealed class DatensatzartAttribute(Fachbereich fach) : Attribute
{
    public Fachbereich Fach { get; } = fach;
}

public sealed class Feld
{
    internal Feld(PropertyInfo p, FeldAttribute a) { Eigenschaft = p; Angaben = a; Typ = Nullable.GetUnderlyingType(p.PropertyType) ?? p.PropertyType; }
    public PropertyInfo Eigenschaft { get; }
    public FeldAttribute Angaben { get; }
    /// <summary>Datentyp ohne Nullable.</summary>
    public Type Typ { get; }
    public string Name => Eigenschaft.Name;
    public string Gruppe => Angaben.Gruppe;
    public bool IstZahl => Typ == typeof(int) || Typ == typeof(decimal);
    public object? Lesen(object satz) => Eigenschaft.GetValue(satz);
    public void Schreiben(object satz, object? wert) => Eigenschaft.SetValue(satz, wert);

    private static readonly ConcurrentDictionary<Type, IReadOnlyList<Feld>> Zwischenspeicher = new();

    public static IReadOnlyList<Feld> Von(Type typ) => Zwischenspeicher.GetOrAdd(typ, t =>
        t.GetProperties(BindingFlags.Public | BindingFlags.Instance)
         .Select(p => (p, a: p.GetCustomAttribute<FeldAttribute>()))
         .Where(x => x.a is not null).OrderBy(x => x.p.MetadataToken).Select(x => new Feld(x.p, x.a!)).ToArray());

    public static IReadOnlyList<Feld> Von<T>() => Von(typeof(T));
    public static Feld Von(Type typ, string name) => Von(typ).First(f => f.Name == name);
}
