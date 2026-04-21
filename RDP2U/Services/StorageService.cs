using System.IO;
using System.Text.Json;
using RDP2U.Models;

namespace RDP2U.Services;

public class StorageService
{
    private readonly EncryptionService _encryption;
    private readonly string _filePath;

    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        WriteIndented = false
    };

    public StorageService(EncryptionService encryption, string? filePath = null)
    {
        _encryption = encryption;
        _filePath = filePath ?? Path.Combine(
            AppContext.BaseDirectory,
            "connections.enc");
    }

    public ConnectionStore Load(string masterPassword)
    {
        if (!File.Exists(_filePath))
            return new ConnectionStore();

        var encrypted = File.ReadAllBytes(_filePath);
        var json = _encryption.Decrypt(encrypted, masterPassword);
        return JsonSerializer.Deserialize<ConnectionStore>(json, _jsonOptions)
               ?? new ConnectionStore();
    }

    public void Save(ConnectionStore store, string masterPassword)
    {
        var dir = Path.GetDirectoryName(_filePath)!;
        Directory.CreateDirectory(dir);

        var json = JsonSerializer.Serialize(store, _jsonOptions);
        var encrypted = _encryption.Encrypt(json, masterPassword);
        File.WriteAllBytes(_filePath, encrypted);
    }
}
