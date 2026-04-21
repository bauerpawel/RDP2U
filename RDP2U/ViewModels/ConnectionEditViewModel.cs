using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;

namespace RDP2U.ViewModels;

public partial class ConnectionEditViewModel : ObservableObject
{
    [ObservableProperty] private string _name = "";
    [ObservableProperty] private string _host = "";
    [ObservableProperty] private int _port = 3389;
    [ObservableProperty] private string _username = "";
    [ObservableProperty] private string _password = "";
    [ObservableProperty] private string _domain = "";
    [ObservableProperty] private string _notes = "";

    public ObservableCollection<TagStateViewModel> TagStates { get; } = [];
    public bool HasTags => TagStates.Count > 0;

    public bool IsValid => !string.IsNullOrWhiteSpace(Host) && !string.IsNullOrWhiteSpace(Name);

    partial void OnNameChanged(string value) => OnPropertyChanged(nameof(IsValid));
    partial void OnHostChanged(string value) => OnPropertyChanged(nameof(IsValid));

    public void LoadFrom(ConnectionEntryViewModel vm, IEnumerable<string> availableTags)
    {
        Name = vm.Name; Host = vm.Host; Port = vm.Port;
        Username = vm.Username; Password = vm.Password;
        Domain = vm.Domain; Notes = vm.Notes;

        TagStates.Clear();
        foreach (var tag in availableTags)
            TagStates.Add(new TagStateViewModel(tag, vm.Tags.Contains(tag)));
    }

    public void ApplyTo(ConnectionEntryViewModel vm)
    {
        vm.Name = Name; vm.Host = Host; vm.Port = Port;
        vm.Username = Username; vm.Password = Password;
        vm.Domain = Domain; vm.Notes = Notes;

        vm.Tags.Clear();
        foreach (var ts in TagStates.Where(t => t.IsSelected))
            vm.Tags.Add(ts.Name);

        vm.SyncToModel();
    }
}
