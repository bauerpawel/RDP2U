using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RDP2U.Models;
using RDP2U.Services;

namespace RDP2U.ViewModels;

public enum ViewMode { List, Tiles }

public partial class ConnectionListViewModel : ObservableObject
{
    private readonly ConnectionStore _store;
    private readonly StorageService _storage;
    private string _masterPassword;
    private readonly RdpLauncherService _launcher;

    // Tracks parent list for each visible entry (for delete when SelectedFolder == null)
    private readonly Dictionary<ConnectionEntryViewModel, List<ConnectionEntry>> _parentMap = [];

    [ObservableProperty] private ConnectionFolderViewModel? _selectedFolder;
    [ObservableProperty] private string _searchText = "";
    [ObservableProperty] private ViewMode _viewMode = ViewMode.Tiles;

    public bool IsListMode => ViewMode == ViewMode.List;
    public bool IsTilesMode => ViewMode == ViewMode.Tiles;

    partial void OnViewModeChanged(ViewMode value)
    {
        OnPropertyChanged(nameof(IsListMode));
        OnPropertyChanged(nameof(IsTilesMode));
    }

    public ObservableCollection<ConnectionEntryViewModel> FilteredConnections { get; } = [];
    public IReadOnlyList<string> AvailableTags => _store.AvailableTags;

    public event Action<ConnectionEntryViewModel>? EditRequested;

    public ConnectionListViewModel(
        ConnectionStore store,
        StorageService storage,
        string masterPassword,
        RdpLauncherService launcher)
    {
        _store = store;
        _storage = storage;
        _masterPassword = masterPassword;
        _launcher = launcher;
        Refresh();
    }

    partial void OnSelectedFolderChanged(ConnectionFolderViewModel? value) => Refresh();
    partial void OnSearchTextChanged(string value) => Refresh();

    public void Refresh()
    {
        FilteredConnections.Clear();
        _parentMap.Clear();

        IEnumerable<(ConnectionEntry entry, List<ConnectionEntry> parent)> source =
            SelectedFolder == null
                ? GetAllEntries(_store)
                : GetFolderEntries(SelectedFolder.Model);

        var search = SearchText;
        foreach (var (entry, parent) in source)
        {
            if (!string.IsNullOrEmpty(search) &&
                !entry.Name.Contains(search, StringComparison.OrdinalIgnoreCase) &&
                !entry.Host.Contains(search, StringComparison.OrdinalIgnoreCase))
                continue;

            var vm = new ConnectionEntryViewModel(entry);
            FilteredConnections.Add(vm);
            _parentMap[vm] = parent;
        }
    }

    [RelayCommand]
    public void Launch(ConnectionEntryViewModel entry)
    {
        entry.SyncToModel();
        _launcher.Launch(entry.Model);
    }

    public void AddConnection()
    {
        var entry = new ConnectionEntry { Name = "Nowe połączenie", Port = 3389 };
        var parentList = SelectedFolder?.Model.Connections ?? _store.Connections;
        parentList.Add(entry);
        SearchText = "";
        SaveStore();
        Refresh();

        var newVm = FilteredConnections.FirstOrDefault(v => ReferenceEquals(v.Model, entry));
        if (newVm is not null)
            EditRequested?.Invoke(newVm);
    }

    [RelayCommand]
    public void EditConnection(ConnectionEntryViewModel entry)
        => EditRequested?.Invoke(entry);

    [RelayCommand]
    public void DeleteConnection(ConnectionEntryViewModel entry)
    {
        if (!_parentMap.TryGetValue(entry, out var parent))
            return;
        parent.Remove(entry.Model);
        SaveStore();
        Refresh();
    }

    public void SaveStore() => _storage.Save(_store, _masterPassword);

    public void ChangeMasterPassword(string newPassword)
    {
        _masterPassword = newPassword;
    }

    private static IEnumerable<(ConnectionEntry, List<ConnectionEntry>)> GetAllEntries(ConnectionStore store)
    {
        foreach (var e in store.Connections)
            yield return (e, store.Connections);
        foreach (var f in store.Folders)
            foreach (var item in GetFolderEntries(f))
                yield return item;
    }

    private static IEnumerable<(ConnectionEntry, List<ConnectionEntry>)> GetFolderEntries(ConnectionFolder folder)
    {
        foreach (var e in folder.Connections)
            yield return (e, folder.Connections);
        foreach (var sub in folder.Folders)
            foreach (var item in GetFolderEntries(sub))
                yield return item;
    }
}
