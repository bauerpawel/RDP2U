using System.IO;
using System.Security.Cryptography.X509Certificates;
using RDP2U.Services;

namespace RDP2U.Tests.Services;

public class CertificateServiceTests : IDisposable
{
    private readonly string _cfgPath = Path.GetTempFileName();
    private string? _thumbprintToClean;

    public void Dispose()
    {
        if (File.Exists(_cfgPath)) File.Delete(_cfgPath);
        if (_thumbprintToClean is null) return;
        using var store = new X509Store(StoreName.My, StoreLocation.CurrentUser);
        store.Open(OpenFlags.ReadWrite);
        var found = store.Certificates.Find(X509FindType.FindByThumbprint, _thumbprintToClean, false);
        foreach (var cert in found) store.Remove(cert);
    }

    private static CertificateService Svc(string cfgPath)
        => new(cfgPath, _ => { }); // no-op trustedPublisher installer (skips UAC)

    [Fact]
    public void GetActiveCertificate_NoCfgFile_ReturnsNull()
    {
        File.Delete(_cfgPath);
        Assert.Null(Svc(_cfgPath).GetActiveCertificate());
    }

    [Fact]
    public void GetActiveCertificate_EmptyCfg_ReturnsNull()
    {
        File.WriteAllText(_cfgPath, "");
        Assert.Null(Svc(_cfgPath).GetActiveCertificate());
    }

    [Fact]
    public void GetActiveCertificate_UnknownThumbprint_ReturnsNull()
    {
        File.WriteAllText(_cfgPath, "AABBCC112233AABBCC112233AABBCC112233AABB");
        Assert.Null(Svc(_cfgPath).GetActiveCertificate());
    }

    [Fact]
    public void Generate_SavesThumbprintToCfg()
    {
        Svc(_cfgPath).Generate("Test Publisher");
        var thumbprint = File.ReadAllText(_cfgPath).Trim();
        _thumbprintToClean = thumbprint;
        Assert.NotEmpty(thumbprint);
    }

    [Fact]
    public void Generate_InstallsCertInPersonalStore()
    {
        Svc(_cfgPath).Generate("Test Publisher");
        _thumbprintToClean = File.ReadAllText(_cfgPath).Trim();
        using var store = new X509Store(StoreName.My, StoreLocation.CurrentUser);
        store.Open(OpenFlags.ReadOnly);
        var found = store.Certificates.Find(X509FindType.FindByThumbprint, _thumbprintToClean, false);
        Assert.NotEmpty(found);
    }

    [Fact]
    public void Generate_GetActiveCertificateReturnsGeneratedCert()
    {
        var sut = Svc(_cfgPath);
        sut.Generate("Test Publisher");
        _thumbprintToClean = File.ReadAllText(_cfgPath).Trim();
        var cert = sut.GetActiveCertificate();
        Assert.NotNull(cert);
        Assert.Equal(_thumbprintToClean, cert.Thumbprint);
    }

    [Fact]
    public void Export_CreatesPfxFile()
    {
        var sut = Svc(_cfgPath);
        sut.Generate("Export Test");
        _thumbprintToClean = File.ReadAllText(_cfgPath).Trim();

        var pfxPath = Path.GetTempFileName();
        try
        {
            sut.Export(pfxPath, "testpw");
            Assert.True(new FileInfo(pfxPath).Length > 0);
        }
        finally { File.Delete(pfxPath); }
    }

    [Fact]
    public void Import_SavesThumbprintToCfg()
    {
        var tempCfg2 = Path.GetTempFileName();
        var setupSvc = Svc(tempCfg2);
        setupSvc.Generate("Import Test");
        var originalThumbprint = File.ReadAllText(tempCfg2).Trim();

        var pfxPath = Path.GetTempFileName();
        setupSvc.Export(pfxPath, "pw");

        // Remove the original cert so we can re-import it cleanly
        using (var store = new X509Store(StoreName.My, StoreLocation.CurrentUser))
        {
            store.Open(OpenFlags.ReadWrite);
            foreach (var c in store.Certificates.Find(X509FindType.FindByThumbprint, originalThumbprint, false))
                store.Remove(c);
        }
        File.Delete(tempCfg2);

        Svc(_cfgPath).Import(pfxPath, "pw");
        File.Delete(pfxPath);

        _thumbprintToClean = File.ReadAllText(_cfgPath).Trim();
        Assert.Equal(originalThumbprint, _thumbprintToClean);
    }

    [Fact]
    public void Import_CertIsInPersonalStore()
    {
        var tempCfg2 = Path.GetTempFileName();
        var setupSvc = Svc(tempCfg2);
        setupSvc.Generate("Import Test 2");
        var originalThumbprint = File.ReadAllText(tempCfg2).Trim();

        var pfxPath = Path.GetTempFileName();
        setupSvc.Export(pfxPath, "pw2");
        using (var store = new X509Store(StoreName.My, StoreLocation.CurrentUser))
        {
            store.Open(OpenFlags.ReadWrite);
            foreach (var c in store.Certificates.Find(X509FindType.FindByThumbprint, originalThumbprint, false))
                store.Remove(c);
        }
        File.Delete(tempCfg2);

        Svc(_cfgPath).Import(pfxPath, "pw2");
        File.Delete(pfxPath);
        _thumbprintToClean = File.ReadAllText(_cfgPath).Trim();

        using var readStore = new X509Store(StoreName.My, StoreLocation.CurrentUser);
        readStore.Open(OpenFlags.ReadOnly);
        Assert.NotEmpty(readStore.Certificates.Find(X509FindType.FindByThumbprint, _thumbprintToClean, false));
    }

    [Fact]
    public void Remove_ClearsCfgSoGetActiveCertificateReturnsNull()
    {
        var sut = Svc(_cfgPath);
        sut.Generate("Remove Test");
        _thumbprintToClean = File.ReadAllText(_cfgPath).Trim();

        sut.Remove();

        Assert.Null(sut.GetActiveCertificate());
        Assert.Empty(File.ReadAllText(_cfgPath).Trim());
    }
}
