using CommunityToolkit.Mvvm.ComponentModel;
using RDP2U.Models;
using RDP2U.Services;

namespace RDP2U.ViewModels;

public partial class MainViewModel : ObservableObject
{
    public FolderPanelViewModel FolderPanel { get; }
    public ConnectionListViewModel ConnectionList { get; }

    public MainViewModel(
        StorageService storage,
        ConnectionStore store,
        string masterPassword,
        RdpLauncherService launcher)
    {
        FolderPanel = new FolderPanelViewModel(store, storage, masterPassword);
        ConnectionList = new ConnectionListViewModel(store, storage, masterPassword, launcher);

        // Synchronizuj wybrany folder: FolderPanel → ConnectionList
        FolderPanel.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(FolderPanelViewModel.SelectedFolder))
                ConnectionList.SelectedFolder = FolderPanel.SelectedFolder;
        };

        // Odśwież listę połączeń gdy zmieni się store (np. po usunięciu folderu)
        FolderPanel.StoreChanged += ConnectionList.Refresh;
    }
}
