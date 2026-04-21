using RDP2U.Models;
using RDP2U.Services;

namespace RDP2U.Tests.Services;

public class ImportExportServiceTests
{
    private readonly ImportExportService _sut = new(new EncryptionService());
    private readonly ConnectionStore _sampleStore = new()
    {
        Folders =
        [
            new ConnectionFolder
            {
                Name = "Dev",
                Connections = [new ConnectionEntry { Name = "VM", Host = "192.168.1.1", Password = "s3cr3t" }]
            }
        ]
    };

    [Fact]
    public void ExportImport_WithPasswords_Unencrypted_Roundtrips()
    {
        var bytes = _sut.Export(_sampleStore, includePasswords: true, exportPassword: null);
        var (imported, _) = _sut.Import(bytes, importPassword: null);
        Assert.Equal("s3cr3t", imported.Folders[0].Connections[0].Password);
    }

    [Fact]
    public void ExportImport_WithoutPasswords_PasswordsEmpty()
    {
        var bytes = _sut.Export(_sampleStore, includePasswords: false, exportPassword: null);
        var (imported, _) = _sut.Import(bytes, importPassword: null);
        Assert.Equal("", imported.Folders[0].Connections[0].Password);
    }

    [Fact]
    public void ExportImport_Encrypted_Roundtrips()
    {
        var bytes = _sut.Export(_sampleStore, includePasswords: true, exportPassword: "exportPass");
        var (imported, _) = _sut.Import(bytes, importPassword: "exportPass");
        Assert.Equal("s3cr3t", imported.Folders[0].Connections[0].Password);
    }

    [Fact]
    public void Import_DetectsEncrypted()
    {
        var bytes = _sut.Export(_sampleStore, includePasswords: true, exportPassword: "p");
        var (_, isEncrypted) = _sut.Import(bytes, importPassword: "p");
        Assert.True(isEncrypted);
    }

    [Fact]
    public void Import_DetectsUnencrypted()
    {
        var bytes = _sut.Export(_sampleStore, includePasswords: true, exportPassword: null);
        var (_, isEncrypted) = _sut.Import(bytes, importPassword: null);
        Assert.False(isEncrypted);
    }

    [Fact]
    public void Import_Encrypted_WrongPassword_Throws()
    {
        var bytes = _sut.Export(_sampleStore, includePasswords: true, exportPassword: "correct");
        Assert.Throws<System.Security.Cryptography.AuthenticationTagMismatchException>(
            () => _sut.Import(bytes, importPassword: "wrong"));
    }

    [Fact]
    public void Import_Encrypted_NullPassword_Throws()
    {
        var bytes = _sut.Export(_sampleStore, includePasswords: true, exportPassword: "p");
        Assert.Throws<InvalidOperationException>(() => _sut.Import(bytes, importPassword: null));
    }

    [Fact]
    public void Import_TooShort_Throws()
    {
        Assert.Throws<InvalidDataException>(() => _sut.Import([1, 2, 3], importPassword: null));
    }

    [Fact]
    public void Export_WithoutPasswords_Encrypted_PasswordsEmpty()
    {
        var bytes = _sut.Export(_sampleStore, includePasswords: false, exportPassword: "ep");
        var (imported, wasEncrypted) = _sut.Import(bytes, importPassword: "ep");
        Assert.True(wasEncrypted);
        Assert.Equal("", imported.Folders[0].Connections[0].Password);
    }
}
