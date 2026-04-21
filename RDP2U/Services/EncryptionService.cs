using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace RDP2U.Services;

public class EncryptionService
{
    private const int SaltSize = 32;
    private const int IvSize = 12;
    private const int TagSize = 16;
    private const int KeySize = 32;
    private const int Iterations = 600_000;
    private const int FileVersion = 1;

    public byte[] Encrypt(string plaintext, string password)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var iv = RandomNumberGenerator.GetBytes(IvSize);
        var key = DeriveKey(password, salt);

        var plaintextBytes = Encoding.UTF8.GetBytes(plaintext);
        var ciphertext = new byte[plaintextBytes.Length];
        var tag = new byte[TagSize];

        using var aes = new AesGcm(key, TagSize);
        aes.Encrypt(iv, plaintextBytes, ciphertext, tag);

        using var ms = new MemoryStream();
        ms.Write(BitConverter.GetBytes(FileVersion));
        ms.Write(salt);
        ms.Write(iv);
        ms.Write(tag);
        ms.Write(ciphertext);
        return ms.ToArray();
    }

    public string Decrypt(byte[] data, string password)
    {
        using var ms = new MemoryStream(data);

        var versionBytes = new byte[4];
        ms.ReadExactly(versionBytes);

        var salt = new byte[SaltSize];
        ms.ReadExactly(salt);

        var iv = new byte[IvSize];
        ms.ReadExactly(iv);

        var tag = new byte[TagSize];
        ms.ReadExactly(tag);

        var ciphertext = new byte[ms.Length - ms.Position];
        ms.ReadExactly(ciphertext);

        var key = DeriveKey(password, salt);
        var plaintext = new byte[ciphertext.Length];

        using var aes = new AesGcm(key, TagSize);
        aes.Decrypt(iv, ciphertext, tag, plaintext);

        return Encoding.UTF8.GetString(plaintext);
    }

    private static byte[] DeriveKey(string password, byte[] salt)
    {
        return Rfc2898DeriveBytes.Pbkdf2(
            password, salt, Iterations, HashAlgorithmName.SHA256, KeySize);
    }
}
