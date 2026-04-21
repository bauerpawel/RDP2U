using RDP2U.Models;
using RDP2U.Services;
using RDP2U.ViewModels;
using RDP2U.Views;

namespace RDP2U;

public partial class App : System.Windows.Application
{
    private DebugService? _debug;

    protected override void OnStartup(System.Windows.StartupEventArgs e)
    {
        base.OnStartup(e);

        _debug = new DebugService();

        var localization = new LocalizationService();
        LocalizationService.Apply(localization.LoadLanguage());

        var encryption = new EncryptionService();
        var credentials = new CredentialService();
        var storage = new StorageService(encryption);
        var importExport = new ImportExportService(encryption);

        string masterPassword = credentials.TryLoad(out var saved) ? saved : "";

        ConnectionStore store;
        try
        {
            store = storage.Load(masterPassword);
        }
        catch (System.Security.Cryptography.AuthenticationTagMismatchException)
        {
            if (masterPassword != "") credentials.Delete();
            masterPassword = "";
            store = null!;
            var dialog = new MasterPasswordDialog();
            while (store is null)
            {
                if (dialog.ShowDialog() != true) { Shutdown(); return; }
                try
                {
                    store = storage.Load(dialog.Password);
                    masterPassword = dialog.Password;
                    if (dialog.RememberPassword) credentials.TrySave(masterPassword);
                }
                catch (System.Security.Cryptography.AuthenticationTagMismatchException)
                {
                    dialog.ShowError("Nieprawidłowe hasło. Spróbuj ponownie.");
                }
            }
        }
        var certService = new CertificateService();
        var certVm = new CertificateViewModel(certService);
        var launcher = new RdpLauncherService(new ProcessRunner(), _debug, certService);
        var mainVm = new MainViewModel(storage, store, masterPassword, launcher);
        var mainWindow = new MainWindow(mainVm, importExport, credentials, localization, _debug, certVm);
        launcher.MinimizeWindow = () => mainWindow.WindowState = System.Windows.WindowState.Minimized;
        launcher.RestoreWindow = () => mainWindow.Dispatcher.Invoke(() =>
        {
            if (mainWindow.WindowState == System.Windows.WindowState.Minimized)
                mainWindow.WindowState = System.Windows.WindowState.Normal;
            mainWindow.Activate();
        });
        MainWindow = mainWindow;
        mainWindow.Show();
        _debug.LogAppStart();
    }

    protected override void OnExit(System.Windows.ExitEventArgs e)
    {
        _debug?.LogAppStop();
        base.OnExit(e);
    }
}
