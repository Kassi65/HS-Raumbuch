namespace HubeSoft.Raumbuch.Fachlogik;

/// <summary>Erkennt Bilder an ihrem Inhalt. Dateiname und Typangabe des Browsers sind frei wählbar und zählen deshalb nicht.</summary>
public static class Bildformat
{
    /// <summary>Inhaltstyp eines Bildes, das der Browser anzeigen darf, sonst null.</summary>
    public static string? Erkennen(ReadOnlySpan<byte> d) =>
        d.StartsWith((ReadOnlySpan<byte>)[0x89, (byte)'P', (byte)'N', (byte)'G', 0x0D, 0x0A, 0x1A, 0x0A]) ? "image/png"
        : d.StartsWith((ReadOnlySpan<byte>)[0xFF, 0xD8, 0xFF]) ? "image/jpeg"
        : d.StartsWith("GIF87a"u8) || d.StartsWith("GIF89a"u8) ? "image/gif"
        : d.Length >= 12 && d.StartsWith("RIFF"u8) && d[8..12].SequenceEqual("WEBP"u8) ? "image/webp" : null;
}
