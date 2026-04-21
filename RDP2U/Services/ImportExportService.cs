using System.IO;
using System.Text;
using System.Text.Json;
using RDP2U.Models;

namespace RDP2U.Services;

public class ImportExportService
{
    private static readonly byte[] EncryptedMagic = "RDP2UE"u8.ToArray();
    private static readonly byte[] PlainMagic = "RDP2UP"u8.ToArray();

    private readonly EncryptionService _encryption;
    private static readonly JsonSerializerOptions _json = new() { WriteIndented = true };

    public ImportExportService(EncryptionService encryption) => _encryption = encryption;

    public byte[] Export(ConnectionStore store, bool includePasswords, string? exportPassword)
    {
        var exportStore = includePasswords ? store : StripPasswords(store);
        var json = JsonSerializer.Serialize(exportStore, _json);

        if (exportPassword is not null)
        {
            var encrypted = _encryption.Encrypt(json, exportPassword);
            return [.. EncryptedMagic, .. encrypted];
        }
        else
        {
            var jsonBytes = Encoding.UTF8.GetBytes(json);
            return [.. PlainMagic, .. jsonBytes];
        }
    }

    public (ConnectionStore store, bool wasEncrypted) Import(byte[] data, string? importPassword)
    {
        if (data.Length < 6) throw new InvalidDataException("File too short.");

        var magic = data[..6];

        if (magic.SequenceEqual(EncryptedMagic))
        {
            if (importPassword is null) throw new InvalidOperationException("File is encrypted. Provide a password.");
            var json = _encryption.Decrypt(data[6..], importPassword);
            return (JsonSerializer.Deserialize<ConnectionStore>(json, _json)!, true);
        }
        else if (magic.SequenceEqual(PlainMagic))
        {
            var json = Encoding.UTF8.GetString(data[6..]);
            return (JsonSerializer.Deserialize<ConnectionStore>(json, _json)!, false);
        }
        throw new InvalidDataException("Unrecognized file format.");
    }

    private static ConnectionStore StripPasswords(ConnectionStore store)
    {
        var json = JsonSerializer.Serialize(store, _json);
        var copy = JsonSerializer.Deserialize<ConnectionStore>(json, _json)!;
        ClearPasswords(copy.Connections);
        foreach (var folder in copy.Folders) ClearFolderPasswords(folder);
        return copy;
    }

    private static void ClearFolderPasswords(ConnectionFolder folder)
    {
        ClearPasswords(folder.Connections);
        foreach (var sub in folder.Folders) ClearFolderPasswords(sub);
    }

    private static void ClearPasswords(List<ConnectionEntry> connections)
    {
        foreach (var c in connections) c.Password = "";
    }
}
