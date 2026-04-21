using CommunityToolkit.Mvvm.ComponentModel;

namespace RDP2U.ViewModels;

public partial class TagStateViewModel(string name, bool isSelected) : ObservableObject
{
    public string Name { get; } = name;
    [ObservableProperty] private bool _isSelected = isSelected;
}
