using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace RDP2U.Services;

public class CertificateService : ICertificateService
{
    private readonly string _cfgPath;
    private readonly Action<X509Certificate2> _trustedPublisherInstaller;

    public CertificateService(string? cfgPath = null)
        : this(cfgPath, AddToTrustedPublisher) { }

    public CertificateService(string? cfgPath, Action<X509Certificate2> trustedPublisherInstaller)
    {
        _cfgPath = cfgPath ?? Path.Combine(AppContext.BaseDirectory, "cert.cfg");
        _trustedPublisherInstaller = trustedPublisherInstaller;
    }

    public X509Certificate2? GetActiveCertificate()
    {
        if (!File.Exists(_cfgPath)) return null;
        var thumbprint = File.ReadAllText(_cfgPath).Trim();
        if (string.IsNullOrEmpty(thumbprint)) return null;
        using var store = new X509Store(StoreName.My, StoreLocation.CurrentUser);
        store.Open(OpenFlags.ReadWrite);
        var found = store.Certificates.Find(X509FindType.FindByThumbprint, thumbprint, false);
        return found.Count > 0 ? found[0] : null;
    }

    public void Generate(string publisherName)
    {
        // Use RSACryptoServiceProvider (CAPI key) — rdpsign.exe cannot use CNG keys reliably.
        // certutil -importPFX sets CRYPT_KEY_PROV_INFO on the cert in the store, which rdpsign.exe requires.
#pragma warning disable CA1416
        using var rsa = new RSACryptoServiceProvider(2048);
#pragma warning restore CA1416
        var req = new CertificateRequest($"CN={publisherName}", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        req.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature, true));
        req.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension(
            new OidCollection { new Oid("1.3.6.1.5.5.7.3.3") }, false));
        var ephemeral = req.CreateSelfSigned(DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddYears(10));
        var thumbprint = ephemeral.Thumbprint;

        var pfxPw = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        var pfxPath = Path.Combine(Path.GetTempPath(), $"rdp2u_cert_{Guid.NewGuid():N}.pfx");
        try
        {
            File.WriteAllBytes(pfxPath, ephemeral.Export(X509ContentType.Pfx, pfxPw));

            // certutil -importPFX stores the key in a CAPI container and sets CRYPT_KEY_PROV_INFO
            var psi = new ProcessStartInfo("certutil")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            psi.ArgumentList.Add("-user");
            psi.ArgumentList.Add("-importPFX");
            psi.ArgumentList.Add("-p");
            psi.ArgumentList.Add(pfxPw);
            psi.ArgumentList.Add(pfxPath);

            using var p = Process.Start(psi) ?? throw new InvalidOperationException("Failed to start certutil.");
            var stderr = p.StandardError.ReadToEnd().Trim();
            p.WaitForExit();
            if (p.ExitCode != 0)
                throw new InvalidOperationException($"certutil -importPFX failed (exit {p.ExitCode}): {stderr}");
        }
        finally
        {
            try { File.Delete(pfxPath); } catch { }
        }

        File.WriteAllText(_cfgPath, thumbprint);

        using var store = new X509Store(StoreName.My, StoreLocation.CurrentUser);
        store.Open(OpenFlags.ReadOnly);
        var found = store.Certificates.Find(X509FindType.FindByThumbprint, thumbprint, false);
        if (found.Count > 0)
            _trustedPublisherInstaller(found[0]);
    }

    public void Export(string path, string password)
    {
        var cert = GetActiveCertificate() ?? throw new InvalidOperationException("Brak aktywnego certyfikatu.");
        File.WriteAllBytes(path, cert.Export(X509ContentType.Pfx, password));
    }

    public void Import(string path, string password)
    {
        var cert = X509CertificateLoader.LoadPkcs12(
            File.ReadAllBytes(path), password,
            X509KeyStorageFlags.PersistKeySet | X509KeyStorageFlags.UserKeySet);

        using var store = new X509Store(StoreName.My, StoreLocation.CurrentUser);
        store.Open(OpenFlags.ReadWrite);
        store.Add(cert);

        File.WriteAllText(_cfgPath, cert.Thumbprint);
        _trustedPublisherInstaller(cert);
    }

    public void Remove()
    {
        File.WriteAllText(_cfgPath, string.Empty);
    }

    private static void AddToTrustedPublisher(X509Certificate2 cert)
    {
        var tempCer = Path.Combine(Path.GetTempPath(), $"rdp2u_{Guid.NewGuid():N}.cer");
        try
        {
            File.WriteAllBytes(tempCer, cert.Export(X509ContentType.Cert));
            var psi = new ProcessStartInfo("certutil", $"-addstore \"TrustedPublisher\" \"{tempCer}\"")
            {
                Verb = "runas",
                UseShellExecute = true,
                WindowStyle = ProcessWindowStyle.Hidden
            };
            Process.Start(psi)?.WaitForExit();
        }
        finally
        {
            try { File.Delete(tempCer); } catch { }
        }
    }
}
