using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace HubeSoft.Raumbuch.Web.Dienste;

public static class Zertifikat
{
    public static X509Certificate2 Laden(Einstellungen e, string ordner)
    {
        if (!string.IsNullOrWhiteSpace(e.Certificate))
            return X509CertificateLoader.LoadPkcs12FromFile(Path.IsPathRooted(e.Certificate) ? e.Certificate : Path.Combine(ordner, e.Certificate), e.CertificatePassword);
        var datei = Path.Combine(ordner, "https.pfx");
        if (File.Exists(datei))
        {
            var da = X509CertificateLoader.LoadPkcs12FromFile(datei, null);
            if (da.NotAfter > DateTime.Now.AddDays(30)) return da;
            da.Dispose();
        }
        File.WriteAllBytes(datei, Erzeugen());
        var neu = X509CertificateLoader.LoadPkcs12FromFile(datei, null);
        // Ohne privaten Schlüssel, zum Eintragen auf den Arbeitsplätzen (siehe ReadMe)
        File.WriteAllBytes(Path.Combine(ordner, "https.cer"), neu.Export(X509ContentType.Cert));
        return neu;
    }

    /// <summary>Selbst ausgestellt für Rechnername und Adressen dieses Rechners. Browser warnen, bis es als vertrauenswürdig eingetragen ist.</summary>
    private static byte[] Erzeugen()
    {
        using var rsa = RSA.Create(3072);
        var name = Dns.GetHostName();
        var a = new CertificateRequest($"CN={name}, O=HS-Raumbuch", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        var san = new SubjectAlternativeNameBuilder();
        var bereich = IPGlobalProperties.GetIPGlobalProperties().DomainName;
        foreach (var n in new[] { name, "localhost", string.IsNullOrEmpty(bereich) ? name : $"{name}.{bereich}" }.Distinct(StringComparer.OrdinalIgnoreCase)) san.AddDnsName(n);
        san.AddIpAddress(IPAddress.Loopback); san.AddIpAddress(IPAddress.IPv6Loopback);
        foreach (var ip in NetworkInterface.GetAllNetworkInterfaces().Where(n => n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType != NetworkInterfaceType.Loopback)
            .SelectMany(n => n.GetIPProperties().UnicastAddresses).Select(u => u.Address).Where(i => i.AddressFamily == AddressFamily.InterNetwork).Distinct()) san.AddIpAddress(ip);
        a.CertificateExtensions.Add(san.Build());
        a.CertificateExtensions.Add(new X509BasicConstraintsExtension(false, false, 0, true));
        a.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature | X509KeyUsageFlags.KeyEncipherment, true));
        a.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension([new("1.3.6.1.5.5.7.3.1")], false));
        // Browser lehnen selbst eingetragene Zertifikate mit sehr langer Laufzeit teils ab
        using var z = a.CreateSelfSigned(DateTimeOffset.Now.AddDays(-1), DateTimeOffset.Now.AddDays(820));
        return z.Export(X509ContentType.Pfx);
    }
}
