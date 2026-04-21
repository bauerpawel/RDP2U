using RDP2U.Models;
using RDP2U.Services;
using RDP2U.ViewModels;

namespace RDP2U.Tests.ViewModels;

public class ConnectionListViewModelTests : IDisposable
{
    private readonly string _tempPath = Path.Combine(Path.GetTempPath(), $"rdp2u_cl_{Guid.NewGuid()}.enc");
    private readonly StorageService _storage;
    private readonly ConnectionStore _store;
    private readonly RdpLauncherService _fakeLauncher;
    private const string Pass = "test";

    public ConnectionListViewModelTests()
    {
        var enc = new EncryptionService();
        _storage = new StorageService(enc, _tempPath);
        _store = new ConnectionStore();
        _fakeLauncher = new RdpLauncherService(new NoOpRunner(), new NoOpDebugService());
    }

    private ConnectionListViewModel Create() => new(_store, _storage, Pass, _fakeLauncher);

    [Fact]
    public void Refresh_NoFolderNoSearch_ReturnsAllRootConnections()
    {
        _store.Connections.Add(new ConnectionEntry { Name = "A", Host = "h1" });
        _store.Connections.Add(new ConnectionEntry { Name = "B", Host = "h2" });
        var vm = Create();

        Assert.Equal(2, vm.FilteredConnections.Count);
    }

    [Fact]
    public void Refresh_NoFolder_IncludesConnectionsFromSubfolders()
    {
        _store.Connections.Add(new ConnectionEntry { Name = "Root", Host = "r" });
        var folder = new ConnectionFolder { Name = "F1" };
        folder.Connections.Add(new ConnectionEntry { Name = "InFolder", Host = "f" });
        _store.Folders.Add(folder);
        var vm = Create();

        Assert.Equal(2, vm.FilteredConnections.Count);
    }

    [Fact]
    public void Refresh_WithFolder_ReturnsOnlyDirectFolderConnections()
    {
        var folder = new ConnectionFolder { Name = "F1" };
        folder.Connections.Add(new ConnectionEntry { Name = "InFolder", Host = "f" });
        _store.Connections.Add(new ConnectionEntry { Name = "Root", Host = "r" });
        _store.Folders.Add(folder);
        var vm = Create();
        var folderVm = new ConnectionFolderViewModel(folder);
        vm.SelectedFolder = folderVm;

        Assert.Single(vm.FilteredConnections);
        Assert.Equal("InFolder", vm.FilteredConnections[0].Name);
    }

    [Fact]
    public void SearchText_FiltersOnName()
    {
        _store.Connections.Add(new ConnectionEntry { Name = "WebServer", Host = "ws" });
        _store.Connections.Add(new ConnectionEntry { Name = "Database", Host = "db" });
        var vm = Create();

        vm.SearchText = "web";

        Assert.Single(vm.FilteredConnections);
        Assert.Equal("WebServer", vm.FilteredConnections[0].Name);
    }

    [Fact]
    public void SearchText_FiltersOnHost()
    {
        _store.Connections.Add(new ConnectionEntry { Name = "A", Host = "prod-db-01" });
        _store.Connections.Add(new ConnectionEntry { Name = "B", Host = "dev-web-01" });
        var vm = Create();

        vm.SearchText = "prod";

        Assert.Single(vm.FilteredConnections);
        Assert.Equal("A", vm.FilteredConnections[0].Name);
    }

    [Fact]
    public void SearchText_IsCaseInsensitive()
    {
        _store.Connections.Add(new ConnectionEntry { Name = "MyServer", Host = "h" });
        var vm = Create();

        vm.SearchText = "MYSERVER";

        Assert.Single(vm.FilteredConnections);
    }

    [Fact]
    public void AddConnection_AddsToRootStoreAndRefreshes()
    {
        var vm = Create();

        vm.AddConnection();

        Assert.Single(_store.Connections);
        Assert.Single(vm.FilteredConnections);
    }

    [Fact]
    public void AddConnection_WithFolderSelected_AddsToFolder()
    {
        var folder = new ConnectionFolder { Name = "F" };
        _store.Folders.Add(folder);
        var vm = Create();
        vm.SelectedFolder = new ConnectionFolderViewModel(folder);

        vm.AddConnection();

        Assert.Single(folder.Connections);
        Assert.Empty(_store.Connections);
    }

    [Fact]
    public void DeleteConnection_FromRoot_RemovesAndRefreshes()
    {
        _store.Connections.Add(new ConnectionEntry { Name = "X", Host = "h" });
        var vm = Create();
        var entry = vm.FilteredConnections[0];

        vm.DeleteConnectionCommand.Execute(entry);

        Assert.Empty(vm.FilteredConnections);
        Assert.Empty(_store.Connections);
    }

    [Fact]
    public void DeleteConnection_FromFolder_RemovesFromFolder()
    {
        var folder = new ConnectionFolder { Name = "F" };
        var entry = new ConnectionEntry { Name = "X", Host = "h" };
        folder.Connections.Add(entry);
        _store.Folders.Add(folder);
        var vm = Create();
        var folderVm = new ConnectionFolderViewModel(folder);
        vm.SelectedFolder = folderVm;
        var entryVm = vm.FilteredConnections[0];

        vm.DeleteConnectionCommand.Execute(entryVm);

        Assert.Empty(vm.FilteredConnections);
        Assert.Empty(folder.Connections);
    }

    [Fact]
    public void ViewMode_DefaultIsTiles()
    {
        var vm = Create();
        Assert.Equal(ViewMode.Tiles, vm.ViewMode);
    }

    [Fact]
    public void AddConnection_WithActiveSearch_ClearsSearchAndShowsNewEntry()
    {
        _store.Connections.Add(new ConnectionEntry { Name = "Existing", Host = "h" });
        var vm = Create();
        vm.SearchText = "doesnotmatch";
        Assert.Empty(vm.FilteredConnections);

        vm.AddConnection();

        Assert.Equal("", vm.SearchText);
        Assert.Equal(2, vm.FilteredConnections.Count);
    }

    [Fact]
    public void ViewMode_ToggleToList_UpdatesComputedProperties()
    {
        var vm = Create();

        vm.ViewMode = ViewMode.List;

        Assert.True(vm.IsListMode);
        Assert.False(vm.IsTilesMode);
    }

    [Fact]
    public void ViewMode_ToggleToTiles_UpdatesComputedProperties()
    {
        var vm = Create();
        vm.ViewMode = ViewMode.List;

        vm.ViewMode = ViewMode.Tiles;

        Assert.False(vm.IsListMode);
        Assert.True(vm.IsTilesMode);
    }

    [Fact]
    public void SearchText_ClearAfterFilter_ReturnsAllEntries()
    {
        _store.Connections.Add(new ConnectionEntry { Name = "Alpha", Host = "a" });
        _store.Connections.Add(new ConnectionEntry { Name = "Beta", Host = "b" });
        var vm = Create();
        vm.SearchText = "Alpha";
        Assert.Single(vm.FilteredConnections);

        vm.SearchText = "";

        Assert.Equal(2, vm.FilteredConnections.Count);
    }

    [Fact]
    public void Refresh_WithFolderHavingSubfolderConnections_IncludesSubfolderConnections()
    {
        var parent = new ConnectionFolder { Name = "Parent" };
        parent.Connections.Add(new ConnectionEntry { Name = "InParent", Host = "p" });
        var sub = new ConnectionFolder { Name = "Sub" };
        sub.Connections.Add(new ConnectionEntry { Name = "InSub", Host = "s" });
        parent.Folders.Add(sub);
        _store.Folders.Add(parent);

        var vm = Create();
        var parentVm = new ConnectionFolderViewModel(parent);
        vm.SelectedFolder = parentVm;

        Assert.Equal(2, vm.FilteredConnections.Count);
    }

    public void Dispose()
    {
        if (File.Exists(_tempPath)) File.Delete(_tempPath);
    }

    private sealed class NoOpRunner : IProcessRunner
    {
        public System.Diagnostics.Process? Run(string fileName, string arguments) => null;
    }

    private sealed class NoOpDebugService : IDebugService
    {
        public bool IsEnabled => false;
        public void Toggle() { }
        public void Log(string category, string message) { }
        public void LogAppStart() { }
        public void LogAppStop() { }
    }
}
