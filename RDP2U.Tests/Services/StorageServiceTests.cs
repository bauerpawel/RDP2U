using RDP2U.Models;
using RDP2U.Services;

namespace RDP2U.Tests.Services;

public class StorageServiceTests : IDisposable
{
    private readonly string _tempPath = Path.Combine(Path.GetTempPath(), $"rdp2u_test_{Guid.NewGuid()}.enc");
    private readonly EncryptionService _enc = new();

    [Fact]
    public void SaveAndLoad_EmptyStore_Roundtrips()
    {
        var svc = new StorageService(_enc, _tempPath);
        var store = new ConnectionStore();
        svc.Save(store, "pass");
        var loaded = svc.Load("pass");
        Assert.NotNull(loaded);
        Assert.Empty(loaded.Folders);
    }

    [Fact]
    public void SaveAndLoad_WithData_Roundtrips()
    {
        var svc = new StorageService(_enc, _tempPath);
        var store = new ConnectionStore
        {
            Folders =
            [
                new ConnectionFolder
                {
                    Name = "Prod",
                    Connections = [new ConnectionEntry { Name = "Web", Host = "10.0.0.1" }]
                }
            ]
        };
        svc.Save(store, "secret");
        var loaded = svc.Load("secret");
        Assert.Single(loaded.Folders);
        Assert.Equal("Prod", loaded.Folders[0].Name);
        Assert.Equal("10.0.0.1", loaded.Folders[0].Connections[0].Host);
    }

    [Fact]
    public void Load_WrongPassword_ThrowsAuthenticationTagMismatchException()
    {
        var svc = new StorageService(_enc, _tempPath);
        svc.Save(new ConnectionStore(), "right");
        Assert.Throws<System.Security.Cryptography.AuthenticationTagMismatchException>(
            () => svc.Load("wrong"));
    }

    [Fact]
    public void Load_NoFile_ReturnsEmptyStore()
    {
        var svc = new StorageService(_enc, _tempPath + ".missing");
        var result = svc.Load("any");
        Assert.NotNull(result);
        Assert.Empty(result.Folders);
    }

    public void Dispose()
    {
        if (File.Exists(_tempPath)) File.Delete(_tempPath);
    }
}
