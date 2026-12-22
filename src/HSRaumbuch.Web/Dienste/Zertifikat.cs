using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace HubeSoft.Raumbuch.Web.Dienste;

/// <summary>Zertifikat der Webseite samt mitzusendender Kette. Aussteller ist nur beim selbst erzeugten gesetzt.</summary>
public sealed record Serverzertifikat(X509Certificate2 Blatt, X509Certificate2Collection Kette, X509Certificate2? Aussteller)
{
    public bool LaeuftAb => Blatt.NotAfter < DateTime.Now.AddDays(30);
    public static string Fingerabdruck(X509Certificate2 z) => string.Join(':', Convert.ToHexString(z.GetCertHash(HashAlgorithmName.SHA256)).Chunk(2).Select(c => new string(c)));
}

public static class Zertifikat
{
    private const int Tage = 820; // mehr als 825 Tage lehnen Apple-Geräte ab

    public static Serverzertifikat Laden(Einstellungen e, string ordner)
    {
        var eigenes = !string.IsNullOrWhiteSpace(e.Certificate);
        var datei = eigenes ? Path.IsPathRooted(e.Certificate!) ? e.Certificate! : Path.Combine(ordner, e.Certificate!) : Path.Combine(ordner, "https.pfx");
        try
        {
            if (eigenes) return Lesen(datei, e.CertificatePassword, false);
            if (File.Exists(datei)) { var da = Lesen(datei, null, true); if (!da.LaeuftAb) return da; }
            File.WriteAllBytes(datei, Erzeugen());
            var neu = Lesen(datei, null, true);
            // Ohne privaten Schlüssel, zum Eintragen auf den Arbeitsplätzen (siehe Handbuch)
            File.WriteAllBytes(Path.Combine(ordner, "https.cer"), neu.Aussteller!.Export(X509ContentType.Cert));
            return neu;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or CryptographicException) { throw new CryptographicException(Texte.F("C_Zertifikat", datei, ex.Message), ex); }
    }

    private static Serverzertifikat Lesen(string datei, string? passwort, bool selbst)
    {
        var alle = X509CertificateLoader.LoadPkcs12CollectionFromFile(datei, passwort);
        var blatt = alle.FirstOrDefault(z => z.HasPrivateKey) ?? throw new CryptographicException(Texte.T("C_OhneSchluessel"));
        // Zwischenzertifikate gehen mit an den Browser; das Stammzertifikat kennt er selbst
        return new(blatt, [.. alle.Where(z => z != blatt && z.Subject != z.Issuer)], selbst ? alle.FirstOrDefault(z => z != blatt && z.Subject == blatt.Issuer) ?? blatt : null); // bis 1.0.0 war es sein eigener Aussteller
    }

    /// <summary>
    /// Zertifikat für Rechnername und Adressen dieses Rechners, unterschrieben von einem eigenen Aussteller. Nur dessen öffentlicher Teil wird
    /// auf den Arbeitsplätzen eingetragen; Android, iOS und Firefox nehmen dort ausschließlich Aussteller an. Dessen Schlüssel wird nach der
    /// Unterschrift verworfen, damit niemand damit weitere Zertifikate ausstellen kann.
    /// </summary>
    private static byte[] Erzeugen()
    {
        var (name, ab, bis) = (Dns.GetHostName(), DateTimeOffset.Now.AddDays(-1), DateTimeOffset.Now.AddDays(Tage));
        using var ausstellerschluessel = RSA.Create(3072);
        var a = new CertificateRequest($"CN=HS-Raumbuch {name} {DateTime.Now:yyyy-MM-dd}, O=HS-Raumbuch", ausstellerschluessel, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        a.CertificateExtensions.Add(new X509BasicConstraintsExtension(true, true, 0, true));
        a.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.KeyCertSign | X509KeyUsageFlags.CrlSign, true));
        var kennung = new X509SubjectKeyIdentifierExtension(a.PublicKey, false); a.CertificateExtensions.Add(kennung);
        using var aussteller = a.CreateSelfSigned(ab, bis);

        using var rsa = RSA.Create(3072);
        var b = new CertificateRequest($"CN={name}, O=HS-Raumbuch", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        var san = new SubjectAlternativeNameBuilder();
        var bereich = IPGlobalProperties.GetIPGlobalProperties().DomainName;
        foreach (var n in new[] { name, "localhost", string.IsNullOrEmpty(bereich) ? name : $"{name}.{bereich}" }.Distinct(StringComparer.OrdinalIgnoreCase)) san.AddDnsName(n);
        san.AddIpAddress(IPAddress.Loopback); san.AddIpAddress(IPAddress.IPv6Loopback);
        foreach (var ip in NetworkInterface.GetAllNetworkInterfaces().Where(n => n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType != NetworkInterfaceType.Loopback)
            .SelectMany(n => n.GetIPProperties().UnicastAddresses).Select(u => u.Address).Where(i => i.AddressFamily == AddressFamily.InterNetwork).Distinct()) san.AddIpAddress(ip);
        b.CertificateExtensions.Add(san.Build());
        b.CertificateExtensions.Add(new X509BasicConstraintsExtension(false, false, 0, true));
        b.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature | X509KeyUsageFlags.KeyEncipherment, true));
        b.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension([new("1.3.6.1.5.5.7.3.1")], false));
        b.CertificateExtensions.Add(new X509SubjectKeyIdentifierExtension(b.PublicKey, false));
        b.CertificateExtensions.Add(X509AuthorityKeyIdentifierExtension.CreateFromSubjectKeyIdentifier(kennung));
        using var ohne = b.Create(aussteller, ab, new DateTimeOffset(aussteller.NotAfter), RandomNumberGenerator.GetBytes(16));
        using var blatt = ohne.CopyWithPrivateKey(rsa); using var oeffentlich = X509CertificateLoader.LoadCertificate(aussteller.RawData);
        return new X509Certificate2Collection { blatt, oeffentlich }.Export(X509ContentType.Pfx)!;
    }
}
