using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using RDP2U.Models;

namespace RDP2U.ViewModels;

public partial class ConnectionEntryViewModel : ObservableObject
{
    public ConnectionEntry Model { get; }

    [ObservableProperty] private string _name;
    [ObservableProperty] private string _host;
    [ObservableProperty] private int _port;
    [ObservableProperty] private string _username;
    [ObservableProperty] private string _password;
    [ObservableProperty] private string _domain;
    [ObservableProperty] private string _notes;

    public ObservableCollection<string> Tags { get; } = [];
    public string TagsDisplay => string.Join(", ", Tags);

    public ConnectionEntryViewModel(ConnectionEntry model)
    {
        Model = model;
        _name = model.Name;
        _host = model.Host;
        _port = model.Port;
        _username = model.Username;
        _password = model.Password;
        _domain = model.Domain;
        _notes = model.Notes;
        foreach (var tag in model.Tags)
            Tags.Add(tag);
    }

    public void SyncToModel()
    {
        Model.Name = Name;
        Model.Host = Host;
        Model.Port = Port;
        Model.Username = Username;
        Model.Password = Password;
        Model.Domain = Domain;
        Model.Notes = Notes;
        Model.Tags = [.. Tags];
    }
}
