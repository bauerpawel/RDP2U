using RDP2U.Models;
using RDP2U.Services;

namespace RDP2U.Tests.Services;

public class RdpLauncherServiceTests
{
    [Fact]
    public void BuildMstscArgument_DefaultPort_OmitsPort()
    {
        Assert.Equal("/v:myhost", RdpLauncherService.BuildMstscArgument("myhost", 3389));
    }

    [Fact]
    public void BuildMstscArgument_CustomPort_IncludesPort()
    {
        Assert.Equal("/v:myhost:3390", RdpLauncherService.BuildMstscArgument("myhost", 3390));
    }

    [Fact]
    public void BuildUserArgument_NoDomain_ReturnsUsername()
    {
        Assert.Equal("admin", RdpLauncherService.BuildUserArgument("", "admin"));
    }

    [Fact]
    public void BuildUserArgument_NullDomain_ReturnsUsername()
    {
        Assert.Equal("admin", RdpLauncherService.BuildUserArgument(null!, "admin"));
    }

    [Fact]
    public void BuildUserArgument_WithDomain_ReturnsDomainBackslashUser()
    {
        Assert.Equal("CORP\\admin", RdpLauncherService.BuildUserArgument("CORP", "admin"));
    }

    [Fact]
    public void Launch_WithCredentials_CallsMstscWithRdpFileAndMinimizes()
    {
        var calls = new List<(string FileName, string Args)>();
        var minimized = false;
        var sut = new RdpLauncherService(new FakeRunner(calls), new FakeDebugService())
        {
            MinimizeWindow = () => minimized = true
        };
        var entry = new ConnectionEntry
        {
            Host = "srv1", Port = 3389, Username = "admin", Password = "pass", Domain = ""
        };

        sut.Launch(entry);

        Assert.True(minimized);
        var mstscCall = Assert.Single(calls, c => c.FileName == "mstsc");
        Assert.Contains(".rdp", mstscCall.Args);
    }

    [Fact]
    public void Launch_WithoutCredentials_CallsMstscWithVFlag()
    {
        var calls = new List<(string, string)>();
        var sut = new RdpLauncherService(new FakeRunner(calls), new FakeDebugService());
        var entry = new ConnectionEntry { Host = "srv1", Port = 3389, Username = "", Password = "" };

        sut.Launch(entry);

        Assert.Contains(("mstsc", "/v:srv1"), calls);
    }

    [Fact]
    public void Launch_CustomPort_WithoutCredentials_IncludesPortInMstsc()
    {
        var calls = new List<(string, string)>();
        var sut = new RdpLauncherService(new FakeRunner(calls), new FakeDebugService());
        var entry = new ConnectionEntry { Host = "srv1", Port = 3390, Username = "", Password = "" };

        sut.Launch(entry);

        Assert.Contains(("mstsc", "/v:srv1:3390"), calls);
    }

    [Fact]
    public void Launch_DebugEnabled_LogsConnecting()
    {
        var debug = new FakeDebugService(enabled: true);
        var sut = new RdpLauncherService(new FakeRunner([]), debug);
        var entry = new ConnectionEntry { Host = "srv1", Port = 3389, Username = "admin", Password = "pass", Domain = "" };

        sut.Launch(entry);

        Assert.Contains(debug.Logs, l => l.Contains("[RDP]") && l.Contains("srv1"));
    }

    [Fact]
    public void Launch_DebugEnabled_LogsMstscWithRdpFile()
    {
        var debug = new FakeDebugService(enabled: true);
        var sut = new RdpLauncherService(new FakeRunner([]), debug);
        var entry = new ConnectionEntry { Host = "srv1", Port = 3389, Username = "admin", Password = "pass", Domain = "" };

        sut.Launch(entry);

        Assert.Contains(debug.Logs, l => l.Contains("[CMD]") && l.Contains("mstsc") && l.Contains(".rdp") && l.Contains("embedded"));
    }

    [Fact]
    public void Launch_DebugEnabled_PasswordNeverInLog()
    {
        var debug = new FakeDebugService(enabled: true);
        var sut = new RdpLauncherService(new FakeRunner([]), debug);
        var entry = new ConnectionEntry { Host = "srv1", Port = 3389, Username = "admin", Password = "supersecret", Domain = "" };

        sut.Launch(entry);

        Assert.DoesNotContain(debug.Logs, l => l.Contains("supersecret"));
    }

    [Fact]
    public void Launch_DebugEnabled_LogsMstscWithVFlagWhenNoCredentials()
    {
        var debug = new FakeDebugService(enabled: true);
        var sut = new RdpLauncherService(new FakeRunner([]), debug);
        var entry = new ConnectionEntry { Host = "srv1", Port = 3389, Username = "", Password = "", Domain = "" };

        sut.Launch(entry);

        Assert.Contains(debug.Logs, l => l.Contains("[CMD]") && l.Contains("mstsc") && l.Contains("srv1"));
    }

    [Fact]
    public void Launch_WithCredentials_RdpFileContainsUsernameAndAddress()
    {
        var calls = new List<(string, string)>();
        var sut = new RdpLauncherService(new FakeRunner(calls), new FakeDebugService());
        var entry = new ConnectionEntry
        {
            Host = "srv1", Port = 3389, Username = "admin", Password = "pass", Domain = "CORP"
        };

        sut.Launch(entry);

        var mstscArgs = calls.Single(c => c.Item1 == "mstsc").Item2;
        var rdpPath = mstscArgs.Trim('"');
        Assert.True(File.Exists(rdpPath));
        var content = File.ReadAllText(rdpPath);
        Assert.Contains("full address:s:srv1", content);
        Assert.Contains("username:s:CORP\\admin", content);
        Assert.Contains("password 51:b:", content);
        Assert.Contains("prompt for credentials:i:0", content);
    }

    [Fact]
    public void Launch_CustomPort_WithCredentials_RdpFileContainsPort()
    {
        var calls = new List<(string, string)>();
        var sut = new RdpLauncherService(new FakeRunner(calls), new FakeDebugService());
        var entry = new ConnectionEntry
        {
            Host = "srv1", Port = 3390, Username = "admin", Password = "pass", Domain = ""
        };

        sut.Launch(entry);

        var mstscArgs = calls.Single(c => c.Item1 == "mstsc").Item2;
        var rdpPath = mstscArgs.Trim('"');
        var content = File.ReadAllText(rdpPath);
        Assert.Contains("full address:s:srv1:3390", content);
    }

    [Fact]
    public void Launch_WithCertificate_CallsRdpsignWithThumbprintBeforeMstsc()
    {
        var calls = new List<(string, string)>();
        var cert = MakeCert();
        var sut = new RdpLauncherService(new FakeRunner(calls), new FakeDebugService(), new FakeCertificateService(cert));
        var entry = new ConnectionEntry { Host = "srv1", Port = 3389, Username = "admin", Password = "pass" };

        sut.Launch(entry);

        var rdpsignIdx = calls.FindIndex(c => c.Item1.EndsWith("rdpsign.exe", StringComparison.OrdinalIgnoreCase));
        var mstscIdx = calls.FindIndex(c => c.Item1 == "mstsc");
        Assert.True(rdpsignIdx >= 0, "rdpsign.exe was not called");
        Assert.True(rdpsignIdx < mstscIdx, "rdpsign must be called before mstsc");
        Assert.Contains(cert.Thumbprint, calls[rdpsignIdx].Item2);
    }

    [Fact]
    public void Launch_WithNoCertificate_SkipsRdpsign()
    {
        var calls = new List<(string, string)>();
        var sut = new RdpLauncherService(new FakeRunner(calls), new FakeDebugService(), new FakeCertificateService(null));
        var entry = new ConnectionEntry { Host = "srv1", Port = 3389, Username = "admin", Password = "pass" };

        sut.Launch(entry);

        Assert.DoesNotContain(calls, c => c.Item1.EndsWith("rdpsign.exe", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Launch_WithoutCertificateService_SkipsRdpsign()
    {
        var calls = new List<(string, string)>();
        var sut = new RdpLauncherService(new FakeRunner(calls), new FakeDebugService());
        var entry = new ConnectionEntry { Host = "srv1", Port = 3389, Username = "admin", Password = "pass" };

        sut.Launch(entry);

        Assert.DoesNotContain(calls, c => c.Item1.EndsWith("rdpsign.exe", StringComparison.OrdinalIgnoreCase));
    }

    private sealed class FakeRunner(List<(string, string)> calls) : IProcessRunner
    {
        public System.Diagnostics.Process? Run(string fileName, string arguments)
        {
            calls.Add((fileName, arguments));
            return null;
        }
    }

    private sealed class FakeDebugService(bool enabled = false) : IDebugService
    {
        public bool IsEnabled => enabled;
        public List<string> Logs { get; } = [];
        public void Toggle() { }
        public void Log(string category, string message)
        {
            if (!IsEnabled) return;
            Logs.Add($"[{category}] {message}");
        }
        public void LogAppStart() => Log("APP", "Application started");
        public void LogAppStop() => Log("APP", "Application stopped");
    }

    private static System.Security.Cryptography.X509Certificates.X509Certificate2 MakeCert()
    {
        using var rsa = System.Security.Cryptography.RSA.Create(2048);
        var req = new System.Security.Cryptography.X509Certificates.CertificateRequest(
            "CN=Test", rsa,
            System.Security.Cryptography.HashAlgorithmName.SHA256,
            System.Security.Cryptography.RSASignaturePadding.Pkcs1);
        return req.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1));
    }

    private sealed class FakeCertificateService(
        System.Security.Cryptography.X509Certificates.X509Certificate2? cert) : ICertificateService
    {
        public System.Security.Cryptography.X509Certificates.X509Certificate2? GetActiveCertificate() => cert;
        public void Generate(string publisherName) { }
        public void Export(string path, string password) { }
        public void Import(string path, string password) { }
        public void Remove() { }
    }
}
