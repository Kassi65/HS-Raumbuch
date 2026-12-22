namespace HubeSoft.Raumbuch.Web.Bausteine;

/// <summary>Auswahl eines verknüpften Datensatzes (z. B. Geschoss eines Raums) in einem Formular.</summary>
public sealed record Verweis(string Eigenschaft, bool Pflicht, IReadOnlyList<(int Id, string Text)> Auswahl)
{
    public string Text(object? id) => id is int i ? Auswahl.FirstOrDefault(a => a.Id == i).Text ?? $"#{i}" : "";
}
