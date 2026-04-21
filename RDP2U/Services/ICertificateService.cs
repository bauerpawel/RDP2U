using System.Security.Cryptography.X509Certificates;

namespace RDP2U.Services;

public interface ICertificateService
{
    X509Certificate2? GetActiveCertificate();
    void Generate(string publisherName);
    void Export(string path, string password);
    void Import(string path, string password);
    void Remove();
}
