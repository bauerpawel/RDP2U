using RDP2U.Services;

namespace RDP2U.Tests.Services;

public class DebugServiceTests : IDisposable
{
    private readonly string _tempDir = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());

    public DebugServiceTests() => Directory.CreateDirectory(_tempDir);
    public void Dispose() => Directory.Delete(_tempDir, recursive: true);

    private DebugService CreateSut() => new(_tempDir);
    private string LogPath => Path.Combine(_tempDir, "rdp2u-debug.log");
    private string CfgPath => Path.Combine(_tempDir, "debug.cfg");

    [Fact]
    public void Default_NoCfgFile_IsDisabled()
    {
        var sut = CreateSut();
        Assert.False(sut.IsEnabled);
    }

    [Fact]
    public void Toggle_EnablesAndWritesCfg()
    {
        var sut = CreateSut();
        sut.Toggle();
        Assert.True(sut.IsEnabled);
        Assert.Equal("true", File.ReadAllText(CfgPath).Trim());
    }

    [Fact]
    public void Toggle_Twice_DisablesAndWritesCfg()
    {
        var sut = CreateSut();
        sut.Toggle();
        sut.Toggle();
        Assert.False(sut.IsEnabled);
        Assert.Equal("false", File.ReadAllText(CfgPath).Trim());
    }

    [Fact]
    public void Constructor_CfgTrue_LoadsEnabled()
    {
        File.WriteAllText(CfgPath, "true");
        var sut = CreateSut();
        Assert.True(sut.IsEnabled);
    }

    [Fact]
    public void Constructor_CfgFalse_LoadsDisabled()
    {
        File.WriteAllText(CfgPath, "false");
        var sut = CreateSut();
        Assert.False(sut.IsEnabled);
    }

    [Fact]
    public void Log_WhenEnabled_WritesTimestampedLine()
    {
        var sut = CreateSut();
        sut.Toggle(); // enable
        sut.Log("CMD", "mstsc /v:srv1");
        var line = File.ReadAllLines(LogPath).Single();
        Assert.Matches(@"^\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2} \[CMD\] mstsc /v:srv1$", line);
    }

    [Fact]
    public void Log_WhenDisabled_WritesNothing()
    {
        var sut = CreateSut();
        sut.Log("CMD", "mstsc /v:srv1");
        Assert.False(File.Exists(LogPath));
    }

    [Fact]
    public void Log_Appends_DoesNotOverwrite()
    {
        var sut = CreateSut();
        sut.Toggle();
        sut.Log("APP", "first");
        sut.Log("APP", "second");
        var lines = File.ReadAllLines(LogPath);
        Assert.Equal(2, lines.Length);
        Assert.Contains("first", lines[0]);
        Assert.Contains("second", lines[1]);
    }

    [Fact]
    public void MaskPassword_ReturnsAsterisksOfSameLength()
    {
        Assert.Equal("******", DebugService.MaskPassword("abc123"));
        Assert.Equal("*", DebugService.MaskPassword("x"));
        Assert.Equal("", DebugService.MaskPassword(""));
    }
}
