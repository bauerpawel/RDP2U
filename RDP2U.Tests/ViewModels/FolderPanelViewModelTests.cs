using RDP2U.Models;
using RDP2U.Services;
using RDP2U.ViewModels;

namespace RDP2U.Tests.ViewModels;

public class FolderPanelViewModelTests : IDisposable
{
    private readonly string _tempPath = Path.Combine(Path.GetTempPath(), $"rdp2u_fp_{Guid.NewGuid()}.enc");
    private readonly StorageService _storage;
    private readonly ConnectionStore _store;
    private const string Pass = "test";

    public FolderPanelViewModelTests()
    {
        var enc = new EncryptionService();
        _storage = new StorageService(enc, _tempPath);
        _store = new ConnectionStore();
    }

    private FolderPanelViewModel Create() => new(_store, _storage, Pass);

    [Fact]
    public void RootItems_ContainsAllFoldersSentinelFirst()
    {
        var vm = Create();
        Assert.IsType<AllFoldersItem>(vm.RootItems[0]);
    }

    [Fact]
    public void AddFolder_AppendsToRootItemsAndStore()
    {
        var vm = Create();
        vm.AddFolder();
        Assert.Equal(2, vm.RootItems.Count); // AllFoldersItem + 1 folder
        Assert.IsType<ConnectionFolderViewModel>(vm.RootItems[1]);
        Assert.Single(_store.Folders);
    }

    [Fact]
    public void AddSubfolder_AddsToParentSubFolders()
    {
        var vm = Create();
        vm.AddFolder();
        var parent = (ConnectionFolderViewModel)vm.RootItems[1];

        vm.AddSubfolderCommand.Execute(parent);

        Assert.Single(parent.SubFolders);
        Assert.Single(parent.Model.Folders);
    }

    [Fact]
    public void DeleteFolder_RemovesFromRootItemsAndStore()
    {
        var vm = Create();
        vm.AddFolder();
        var folder = (ConnectionFolderViewModel)vm.RootItems[1];

        vm.DeleteFolderCommand.Execute(folder);

        Assert.Single(vm.RootItems); // only AllFoldersItem remains
        Assert.Empty(_store.Folders);
    }

    [Fact]
    public void DeleteSubfolder_RemovesFromParent()
    {
        var vm = Create();
        vm.AddFolder();
        var parent = (ConnectionFolderViewModel)vm.RootItems[1];
        vm.AddSubfolderCommand.Execute(parent);
        var sub = parent.SubFolders[0];

        vm.DeleteFolderCommand.Execute(sub);

        Assert.Empty(parent.SubFolders);
        Assert.Empty(parent.Model.Folders);
    }

    [Fact]
    public void MoveFolder_FromRootToSubfolder_MovesCorrectly()
    {
        var vm = Create();
        vm.AddFolder(); // target
        vm.AddFolder(); // moving this one
        var target = (ConnectionFolderViewModel)vm.RootItems[1];
        var moving = (ConnectionFolderViewModel)vm.RootItems[2];

        vm.MoveFolder(moving, target);

        Assert.Equal(2, vm.RootItems.Count); // AllFoldersItem + target only
        Assert.Single(target.SubFolders);
    }

    [Fact]
    public void ReplaceStore_RebuildsRootItems()
    {
        var vm = Create();
        vm.AddFolder();
        var newStore = new ConnectionStore
        {
            Folders = [new ConnectionFolder { Name = "NewFolder" }]
        };

        vm.ReplaceStore(newStore);

        Assert.Equal(2, vm.RootItems.Count);
        Assert.Equal("NewFolder", ((ConnectionFolderViewModel)vm.RootItems[1]).Name);
    }

    [Fact]
    public void MoveFolder_FromSubfolderToRoot_MovesCorrectly()
    {
        var vm = Create();
        vm.AddFolder(); // parent
        var parent = (ConnectionFolderViewModel)vm.RootItems[1];
        vm.AddSubfolderCommand.Execute(parent);
        var sub = parent.SubFolders[0];

        vm.MoveFolder(sub, null);

        Assert.Empty(parent.SubFolders);
        Assert.Empty(parent.Model.Folders);
        Assert.Equal(3, vm.RootItems.Count); // AllFoldersItem + parent + sub (now root)
    }

    [Fact]
    public void DeleteFolder_SelectedIsDescendant_ClearsSelection()
    {
        var vm = Create();
        vm.AddFolder();
        var parent = (ConnectionFolderViewModel)vm.RootItems[1];
        vm.AddSubfolderCommand.Execute(parent);
        var sub = parent.SubFolders[0];
        vm.SelectedFolder = sub; // select descendant

        vm.DeleteFolderCommand.Execute(parent); // delete parent

        Assert.Null(vm.SelectedFolder);
    }

    [Fact]
    public void MergeStore_NewFolderAdded_ExistingPreserved()
    {
        var vm = Create();
        vm.AddFolder();
        var existingId = _store.Folders[0].Id;

        var incoming = new ConnectionStore
        {
            Folders = [
                new ConnectionFolder { Id = existingId, Name = "Existing" }, // duplicate
                new ConnectionFolder { Name = "NewFolder" }                   // new
            ]
        };

        vm.MergeStore(incoming);

        Assert.Equal(2, _store.Folders.Count); // original + NewFolder
        Assert.Equal(3, vm.RootItems.Count);   // AllFoldersItem + 2 folders
    }

    [Fact]
    public void DeleteFolder_Grandchild_RemovesCorrectly()
    {
        var vm = Create();
        vm.AddFolder(); // grandparent
        var grandparent = (ConnectionFolderViewModel)vm.RootItems[1];
        vm.AddSubfolderCommand.Execute(grandparent);
        var parent = grandparent.SubFolders[0];
        vm.AddSubfolderCommand.Execute(parent);
        var child = parent.SubFolders[0];

        vm.DeleteFolderCommand.Execute(child);

        Assert.Empty(parent.SubFolders);
        Assert.Empty(parent.Model.Folders);
    }

    [Fact]
    public void AddSubfolder_UpdatesBothSubFoldersAndChildren()
    {
        var vm = Create();
        vm.AddFolder();
        var parent = (ConnectionFolderViewModel)vm.RootItems[1];

        vm.AddSubfolderCommand.Execute(parent);

        Assert.Single(parent.SubFolders);
        Assert.Single(parent.Children);
        Assert.Same(parent.SubFolders[0], parent.Children[0]);
    }

    public void Dispose()
    {
        if (File.Exists(_tempPath)) File.Delete(_tempPath);
    }
}
