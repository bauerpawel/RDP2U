using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using RDP2U.ViewModels;

namespace RDP2U.Views;

public partial class FolderPanelView : System.Windows.Controls.UserControl
{
    private System.Windows.Point _dragStart;
    private ConnectionFolderViewModel? _dragFolder;
    private object? _contextTarget;

    public FolderPanelView() => InitializeComponent();

    private FolderPanelViewModel? VM => DataContext as FolderPanelViewModel;

    private void FolderTree_SelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
    {
        if (VM is null) return;
        VM.SelectedFolder = e.NewValue as ConnectionFolderViewModel; // null for AllFoldersItem
    }

    private void FolderTree_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        _dragStart = e.GetPosition(null);
        _dragFolder = FolderTree.SelectedItem as ConnectionFolderViewModel;
    }

    private void FolderTree_PreviewMouseMove(object sender, System.Windows.Input.MouseEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed || _dragFolder is null) return;
        var pos = e.GetPosition(null);
        var diff = _dragStart - pos;
        if (Math.Abs(diff.X) < SystemParameters.MinimumHorizontalDragDistance &&
            Math.Abs(diff.Y) < SystemParameters.MinimumVerticalDragDistance) return;
        DragDrop.DoDragDrop(FolderTree, _dragFolder, System.Windows.DragDropEffects.Move);
    }

    private void FolderTree_Drop(object sender, System.Windows.DragEventArgs e)
    {
        if (VM is null || _dragFolder is null) return;
        var target = (e.OriginalSource as FrameworkElement)?.DataContext as ConnectionFolderViewModel;
        if (ReferenceEquals(_dragFolder, target)) return;
        VM.MoveFolder(_dragFolder, target);
        _dragFolder = null;
    }

    private void FolderTree_ContextMenuOpening(object sender, ContextMenuEventArgs e)
    {
        var source = e.OriginalSource as DependencyObject;
        while (source != null && source is not TreeViewItem)
            source = VisualTreeHelper.GetParent(source);
        _contextTarget = (source as FrameworkElement)?.DataContext;

        // Suppress context menu on AllFoldersItem and blank area
        if (_contextTarget is null || _contextTarget is AllFoldersItem)
        {
            e.Handled = true;
        }
    }

    private void NewSubfolder_Click(object sender, RoutedEventArgs e)
    {
        if (_contextTarget is ConnectionFolderViewModel folder)
            VM?.AddSubfolderCommand.Execute(folder);
    }

    private void Rename_Click(object sender, RoutedEventArgs e)
    {
        if (_contextTarget is not ConnectionFolderViewModel folder) return;
        var owner = Window.GetWindow(this);
        var dialog = new Window
        {
            Title = L("Dlg.RenameTitle"),
            Width = 320, Height = 130,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Owner = owner, ResizeMode = ResizeMode.NoResize
        };
        var stack = new StackPanel { Margin = new Thickness(12) };
        var tb = new System.Windows.Controls.TextBox { Text = folder.Name };
        var btn = new System.Windows.Controls.Button
        {
            Content = L("Dlg.RenameOk"), IsDefault = true, Width = 80,
            HorizontalAlignment = System.Windows.HorizontalAlignment.Right,
            Margin = new Thickness(0, 8, 0, 0)
        };
        stack.Children.Add(tb);
        stack.Children.Add(btn);
        dialog.Content = stack;
        btn.Click += (_, _) => dialog.DialogResult = true;
        if (dialog.ShowDialog() == true && !string.IsNullOrWhiteSpace(tb.Text))
        {
            folder.Name = tb.Text;
            VM?.SaveStore();
        }
    }

    private void Delete_Click(object sender, RoutedEventArgs e)
    {
        if (_contextTarget is not ConnectionFolderViewModel folder) return;
        if (System.Windows.MessageBox.Show(string.Format(L("Msg.DeleteFolder"), folder.Name),
            L("Msg.Confirm"), MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            VM?.DeleteFolderCommand.Execute(folder);
    }

    private static string L(string key) => RDP2U.Services.LocalizationService.L(key);
}
