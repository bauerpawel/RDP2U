using System.Windows;
using RDP2U.Services;
using RDP2U.ViewModels;

namespace RDP2U.Views;

public partial class MainWindow : Window
{
    private readonly ImportExportService _importExport;
    private readonly CredentialService _credentials;
    private readonly LocalizationService _localization;
    private readonly IDebugService _debug;
    private readonly CertificateViewModel _certVm;

    public MainWindow(MainViewModel vm, ImportExportService importExport, CredentialService credentials,
        LocalizationService localization, IDebugService debug, CertificateViewModel certVm)
    {
        DataContext = vm;
        _importExport = importExport;
        _credentials = credentials;
        _localization = localization;
        _debug = debug;
        _certVm = certVm;
        InitializeComponent();
    }

    private MainViewModel VM => (MainViewModel)DataContext;

    private void Settings_Click(object sender, RoutedEventArgs e)
    {
        var settings = new SettingsWindow(VM, _importExport, _credentials, _localization, _debug, _certVm)
        {
            Owner = this
        };
        settings.ShowDialog();
    }

    private void AddConnection_Click(object sender, RoutedEventArgs e)
        => VM.ConnectionList.AddConnection();

    private void Close_Click(object sender, RoutedEventArgs e)
        => Close();

    private void ListMode_Click(object sender, RoutedEventArgs e)
        => VM.ConnectionList.ViewMode = ViewMode.List;

    private void TilesMode_Click(object sender, RoutedEventArgs e)
        => VM.ConnectionList.ViewMode = ViewMode.Tiles;
}
