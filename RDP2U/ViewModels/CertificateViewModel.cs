using System.Security.Cryptography.X509Certificates;
using CommunityToolkit.Mvvm.ComponentModel;
using RDP2U.Services;

namespace RDP2U.ViewModels;

public partial class CertificateViewModel(ICertificateService certificates) : ObservableObject
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasCertificate))]
    private string _statusText = "";

    private X509Certificate2? _activeCert;

    public bool HasCertificate => _activeCert is not null;

    public ICertificateService GetService() => certificates;

    public void Refresh()
    {
        _activeCert = certificates.GetActiveCertificate();
        StatusText = _activeCert is null
            ? LocalizationService.L("Cert.StatusNone")
            : string.Format(LocalizationService.L("Cert.StatusActive"),
                _activeCert.GetNameInfo(X509NameType.SimpleName, false),
                _activeCert.NotAfter.ToShortDateString());
    }
}
