using RDP2U.Services;

namespace RDP2U.Tests.Services;

public class EncryptionServiceTests
{
    private readonly EncryptionService _sut = new();

    [Fact]
    public void Roundtrip_SamePassword_ReturnsOriginalText()
    {
        var original = "Hello, World! Ąę ✓";
        var encrypted = _sut.Encrypt(original, "master123");
        var decrypted = _sut.Decrypt(encrypted, "master123");
        Assert.Equal(original, decrypted);
    }

    [Fact]
    public void Decrypt_WrongPassword_ThrowsAuthenticationTagMismatchException()
    {
        var encrypted = _sut.Encrypt("secret", "correct");
        Assert.Throws<System.Security.Cryptography.AuthenticationTagMismatchException>(
            () => _sut.Decrypt(encrypted, "wrong"));
    }

    [Fact]
    public void Encrypt_SameInput_ProducesDifferentCiphertext()
    {
        var a = _sut.Encrypt("same", "pass");
        var b = _sut.Encrypt("same", "pass");
        Assert.NotEqual(a, b);
    }

    [Fact]
    public void Encrypt_OutputContainsHeaderBytes()
    {
        var result = _sut.Encrypt("x", "p");
        Assert.True(result.Length > 4 + 32 + 12 + 16);
    }
}
