using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using RDP2U.Models;

namespace RDP2U.ViewModels;

public partial class ConnectionFolderViewModel : ObservableObject
{
    public ConnectionFolder Model { get; }

    [ObservableProperty] private string _name;
    [ObservableProperty] private bool _isExpanded = true;

    public ObservableCollection<object> Children { get; } = [];
    public ObservableCollection<ConnectionFolderViewModel> SubFolders { get; } = [];

    public ConnectionFolderViewModel(ConnectionFolder model)
    {
        Model = model;
        _name = model.Name;
        foreach (var sub in model.Folders)
        {
            var subVm = new ConnectionFolderViewModel(sub);
            SubFolders.Add(subVm);
            Children.Add(subVm);
        }
        foreach (var conn in model.Connections)
            Children.Add(new ConnectionEntryViewModel(conn));
    }

    partial void OnNameChanged(string value) => Model.Name = value;
}
