using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RDP2U.Models;
using RDP2U.Services;

namespace RDP2U.ViewModels;

/// <summary>Sentinel item: wybranie go oznacza "Wszystkie połączenia".</summary>
public sealed class AllFoldersItem
{
    public static readonly AllFoldersItem Instance = new();
    private AllFoldersItem() { }
}

public partial class FolderPanelViewModel : ObservableObject
{
    private readonly ConnectionStore _store;
    private readonly StorageService _storage;
    private string _masterPassword;

    [ObservableProperty] private ConnectionFolderViewModel? _selectedFolder;

    /// <summary>
    /// Zawiera AllFoldersItem na pozycji 0, potem ConnectionFolderViewModel dla każdego folderu root.
    /// </summary>
    public ObservableCollection<object> RootItems { get; } = [];

    public event Action? StoreChanged;

    public FolderPanelViewModel(ConnectionStore store, StorageService storage, string masterPassword)
    {
        _store = store;
        _storage = storage;
        _masterPassword = masterPassword;
        Reload();
    }

    private void Reload()
    {
        RootItems.Clear();
        RootItems.Add(AllFoldersItem.Instance);
        foreach (var f in _store.Folders)
            RootItems.Add(new ConnectionFolderViewModel(f));
    }

    [RelayCommand]
    public void AddFolder()
    {
        var folder = new ConnectionFolder { Name = "Nowy folder" };
        _store.Folders.Add(folder);
        var vm = new ConnectionFolderViewModel(folder);
        RootItems.Add(vm);
        SelectedFolder = vm;
        SaveStore();
    }

    [RelayCommand]
    public void AddSubfolder(ConnectionFolderViewModel parent)
    {
        var folder = new ConnectionFolder { Name = "Nowy folder" };
        parent.Model.Folders.Add(folder);
        var vm = new ConnectionFolderViewModel(folder);
        parent.SubFolders.Add(vm);
        parent.Children.Add(vm);
        parent.IsExpanded = true;
        SelectedFolder = vm;
        SaveStore();
    }

    [RelayCommand]
    public void DeleteFolder(ConnectionFolderViewModel folder)
    {
        RemoveFolder(folder, RootItems, _store.Folders);
        if (SelectedFolder is not null && IsDescendantOrSelf(folder, SelectedFolder))
            SelectedFolder = null;
        SaveStore();
    }

    private static bool IsDescendantOrSelf(ConnectionFolderViewModel root, ConnectionFolderViewModel target)
    {
        if (ReferenceEquals(root, target)) return true;
        return root.SubFolders.Any(sub => IsDescendantOrSelf(sub, target));
    }

    public void MoveFolder(ConnectionFolderViewModel folder, ConnectionFolderViewModel? target)
    {
        RemoveFolder(folder, RootItems, _store.Folders);
        if (target is not null)
        {
            target.Model.Folders.Add(folder.Model);
            target.SubFolders.Add(folder);
            target.Children.Add(folder);
        }
        else
        {
            _store.Folders.Add(folder.Model);
            RootItems.Add(folder);
        }
        SaveStore();
    }

    public void SaveStore()
    {
        _storage.Save(_store, _masterPassword);
        StoreChanged?.Invoke();
    }

    public void ChangeMasterPassword(string newPassword)
    {
        _masterPassword = newPassword;
        SaveStore();
    }

    public ConnectionStore GetStore() => _store;

    public void ReplaceStore(ConnectionStore newStore)
    {
        _store.Folders.Clear();
        _store.Connections.Clear();
        _store.Folders.AddRange(newStore.Folders);
        _store.Connections.AddRange(newStore.Connections);
        SelectedFolder = null;
        Reload();
        SaveStore();
    }

    public void MergeStore(ConnectionStore incoming)
    {
        var existingFolderIds = _store.Folders.Select(f => f.Id).ToHashSet();
        var existingEntryIds = _store.Connections.Select(c => c.Id).ToHashSet();
        foreach (var f in incoming.Folders.Where(f => !existingFolderIds.Contains(f.Id)))
            _store.Folders.Add(f);
        foreach (var c in incoming.Connections.Where(c => !existingEntryIds.Contains(c.Id)))
            _store.Connections.Add(c);
        Reload();
        SaveStore();
    }

    private static void RemoveFolder(
        ConnectionFolderViewModel vm,
        ObservableCollection<object> uiList,
        List<ConnectionFolder> modelList)
    {
        if (uiList.Remove(vm)) { modelList.Remove(vm.Model); return; }
        foreach (var item in uiList.OfType<ConnectionFolderViewModel>())
            RemoveFolderFromParent(vm, item);
    }

    private static void RemoveFolderFromParent(ConnectionFolderViewModel vm, ConnectionFolderViewModel parent)
    {
        if (parent.SubFolders.Remove(vm))
        {
            parent.Children.Remove(vm);
            parent.Model.Folders.Remove(vm.Model);
            return;
        }
        foreach (var sub in parent.SubFolders.ToList())
            RemoveFolderFromParent(vm, sub);
    }
}
