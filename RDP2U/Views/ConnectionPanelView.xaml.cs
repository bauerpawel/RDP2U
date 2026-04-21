using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using RDP2U.ViewModels;

namespace RDP2U.Views;

public partial class ConnectionPanelView : System.Windows.Controls.UserControl
{
    public ConnectionPanelView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
    }

    private ConnectionListViewModel? VM => DataContext as ConnectionListViewModel;

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.OldValue is ConnectionListViewModel oldVm)
            oldVm.EditRequested -= OnEditRequested;
        if (e.NewValue is ConnectionListViewModel newVm)
            newVm.EditRequested += OnEditRequested;
    }

    private void OnEditRequested(ConnectionEntryViewModel entry)
    {
        var editVm = new ConnectionEditViewModel();
        editVm.LoadFrom(entry, VM?.AvailableTags ?? []);
        var dialog = new ConnectionEditDialog(editVm) { Owner = Window.GetWindow(this) };
        if (dialog.ShowDialog() == true)
        {
            editVm.ApplyTo(entry);
            VM?.SaveStore();
            VM?.Refresh();
        }
    }

    private ConnectionEntryViewModel? GetEntry(object sender)
    {
        if (sender is not System.Windows.Controls.MenuItem mi) return null;
        // DataContext is set when ContextMenu is on a DataTemplate item
        if (mi.DataContext is ConnectionEntryViewModel vm) return vm;
        // Fallback: use PlacementTarget (reliable for ContextMenu inside DataTemplate)
        if (mi.Parent is System.Windows.Controls.ContextMenu cm &&
            (cm.PlacementTarget as FrameworkElement)?.DataContext is ConnectionEntryViewModel pVm)
            return pVm;
        return null;
    }

    private ConnectionEntryViewModel? SelectedListEntry
        => ListView.SelectedItem as ConnectionEntryViewModel;

    private void ListView_PreviewMouseRightButtonDown(object sender, MouseButtonEventArgs e)
    {
        var dep = e.OriginalSource as DependencyObject;
        while (dep is not null && dep is not System.Windows.Controls.ListViewItem)
            dep = System.Windows.Media.VisualTreeHelper.GetParent(dep);
        if (dep is System.Windows.Controls.ListViewItem item)
            item.IsSelected = true;
    }

    private void Item_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (SelectedListEntry is { } entry)
            VM?.LaunchCommand.Execute(entry);
    }

    private void Item_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == Key.Enter && SelectedListEntry is { } entry)
            VM?.LaunchCommand.Execute(entry);
    }

    private void Tile_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2 && sender is FrameworkElement fe && fe.Tag is ConnectionEntryViewModel entry)
        {
            VM?.LaunchCommand.Execute(entry);
            e.Handled = true;
        }
    }

    private void Connect_Click(object sender, RoutedEventArgs e)
    {
        var entry = GetEntry(sender) ?? SelectedListEntry;
        if (entry is not null)
            VM?.LaunchCommand.Execute(entry);
    }

    private void Edit_Click(object sender, RoutedEventArgs e)
    {
        var entry = GetEntry(sender) ?? SelectedListEntry;
        if (entry is not null)
            VM?.EditConnectionCommand.Execute(entry);
    }

    private void Delete_Click(object sender, RoutedEventArgs e)
    {
        var entry = GetEntry(sender) ?? SelectedListEntry;
        if (entry is null) return;
        if (System.Windows.MessageBox.Show(
                string.Format(L("Msg.DeleteConnection"), entry.Name), L("Msg.Confirm"),
                MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            VM?.DeleteConnectionCommand.Execute(entry);
    }

    private static string L(string key) => RDP2U.Services.LocalizationService.L(key);
}
