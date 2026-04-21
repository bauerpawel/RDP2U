using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using RDP2U.Services;
using RDP2U.ViewModels;

namespace RDP2U.Views;

public partial class SettingsWindow : Window
{
    private readonly MainViewModel _mainVm;
    private readonly ImportExportService _importExport;
    private readonly CredentialService _credentials;
    private readonly LocalizationService _localization;
    private readonly IDebugService _debug;
    private readonly CertificateViewModel _certVm;

    public SettingsWindow(MainViewModel mainVm, ImportExportService importExport,
        CredentialService credentials, LocalizationService localization,
        IDebugService debug, CertificateViewModel certVm)
    {
        _mainVm = mainVm;
        _importExport = importExport;
        _credentials = credentials;
        _localization = localization;
        _debug = debug;
        _certVm = certVm;
        DataContext = certVm;
        InitializeComponent();
        LangPl.IsChecked = localization.CurrentLanguage == "pl";
        LangEn.IsChecked = localization.CurrentLanguage == "en";
        DebugCheck.IsChecked = debug.IsEnabled;
        certVm.Refresh();
    }

    private static string L(string key) => LocalizationService.L(key);

    // ── General tab ──────────────────────────────────────────────────────────

    private void LangPl_Click(object sender, RoutedEventArgs e) => SetLanguage("pl");
    private void LangEn_Click(object sender, RoutedEventArgs e) => SetLanguage("en");

    private void SetLanguage(string lang)
    {
        LocalizationService.Apply(lang);
        _localization.SaveLanguage(lang);
    }

    private void Debug_Click(object sender, RoutedEventArgs e)
    {
        _debug.Toggle();
        DebugCheck.IsChecked = _debug.IsEnabled;
    }

    // ── Data tab ─────────────────────────────────────────────────────────────

    private void Import_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new Microsoft.Win32.OpenFileDialog { Filter = "RDP2U backup (*.rdp2u)|*.rdp2u" };
        if (dlg.ShowDialog() != true) return;

        var bytes = File.ReadAllBytes(dlg.FileName);

        try
        {
            (Models.ConnectionStore store, bool _) importResult;
            try { importResult = _importExport.Import(bytes, null); }
            catch (InvalidOperationException)
            {
                var pwdDlg = new MasterPasswordDialog { Title = L("Dlg.ImportPassword"), Owner = this };
                if (pwdDlg.ShowDialog() != true) return;
                importResult = _importExport.Import(bytes, pwdDlg.Password);
            }
            var (store, _) = importResult;
            var result = MessageBox.Show(L("Msg.ImportStrategy"), L("Msg.ImportStrategyTitle"),
                MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
            if (result == MessageBoxResult.Cancel) return;
            if (result == MessageBoxResult.Yes) _mainVm.FolderPanel.ReplaceStore(store);
            else _mainVm.FolderPanel.MergeStore(store);
            _mainVm.FolderPanel.SaveStore();
        }
        catch (Exception ex)
        {
            MessageBox.Show(string.Format(L("Msg.ImportError"), ex.Message), L("Msg.Error"),
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void Export_Click(object sender, RoutedEventArgs e)
    {
        var withPasswords = MessageBox.Show(L("Msg.ExportPasswords"), L("Msg.Export"),
            MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;

        string? exportPassword = null;
        if (withPasswords)
        {
            var pwdDlg = new MasterPasswordDialog { Title = L("Dlg.ExportPassword"), Owner = this };
            pwdDlg.RememberCheck.Visibility = Visibility.Collapsed;
            if (pwdDlg.ShowDialog() != true) return;
            exportPassword = string.IsNullOrEmpty(pwdDlg.Password) ? null : pwdDlg.Password;
        }

        var saveDlg = new Microsoft.Win32.SaveFileDialog
            { Filter = "RDP2U backup (*.rdp2u)|*.rdp2u", DefaultExt = "rdp2u" };
        if (saveDlg.ShowDialog() != true) return;

        var bytes = _importExport.Export(_mainVm.FolderPanel.GetStore(), withPasswords, exportPassword);
        File.WriteAllBytes(saveDlg.FileName, bytes);
        MessageBox.Show(L("Msg.ExportDone"), L("Msg.Success"), MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void ChangePassword_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new Window
        {
            Title = L("Dlg.ChangeTitle"), Width = 360,
            SizeToContent = SizeToContent.Height,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Owner = this, ResizeMode = ResizeMode.NoResize
        };
        var grid = new Grid { Margin = new Thickness(16) };
        for (int i = 0; i < 6; i++)
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        var lbl1 = new TextBlock { Text = L("Dlg.NewPassword"), Margin = new Thickness(0, 0, 0, 4) };
        var pwd1 = new PasswordBox { Margin = new Thickness(0, 0, 0, 10) };
        var lbl2 = new TextBlock { Text = L("Dlg.ConfirmPassword"), Margin = new Thickness(0, 0, 0, 4) };
        var pwd2 = new PasswordBox { Margin = new Thickness(0, 0, 0, 10) };
        var rememberCheck = new CheckBox
        {
            Content = L("Master.Remember"),
            Margin = new Thickness(0, 0, 0, 14),
            IsChecked = _credentials.TryLoad(out _)
        };
        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right
        };
        var btnOk = new Button { Content = L("Dlg.ChangeBtn"), Width = 80, IsDefault = true, Margin = new Thickness(0, 0, 8, 0) };
        var btnCancel = new Button { Content = L("Btn.Cancel"), Width = 70, IsCancel = true };
        buttons.Children.Add(btnOk);
        buttons.Children.Add(btnCancel);

        Grid.SetRow(lbl1, 0); Grid.SetRow(pwd1, 1);
        Grid.SetRow(lbl2, 2); Grid.SetRow(pwd2, 3);
        Grid.SetRow(rememberCheck, 4);
        Grid.SetRow(buttons, 5);
        grid.Children.Add(lbl1); grid.Children.Add(pwd1);
        grid.Children.Add(lbl2); grid.Children.Add(pwd2);
        grid.Children.Add(rememberCheck);
        grid.Children.Add(buttons);
        dialog.Content = grid;

        btnOk.Click += (_, _) =>
        {
            if (pwd1.Password != pwd2.Password)
            {
                MessageBox.Show(L("Msg.PasswordMismatch"), L("Msg.Error"), MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            dialog.DialogResult = true;
        };

        if (dialog.ShowDialog() != true) return;
        var newPassword = pwd1.Password;
        _mainVm.FolderPanel.ChangeMasterPassword(newPassword);
        _mainVm.ConnectionList.ChangeMasterPassword(newPassword);
        if (rememberCheck.IsChecked == true)
            _credentials.TrySave(newPassword);
        else
            _credentials.Delete();
        MessageBox.Show(L("Msg.PasswordChanged"), L("Msg.Success"), MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void ManageTags_Click(object sender, RoutedEventArgs e)
    {
        var tags = _mainVm.FolderPanel.GetStore().AvailableTags;
        var workingCopy = new ObservableCollection<string>(tags);

        var dialog = new Window
        {
            Title = L("Dlg.TagsTitle"), Width = 320,
            SizeToContent = SizeToContent.Height, MaxHeight = 500,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Owner = this, ResizeMode = ResizeMode.NoResize
        };

        var root = new Grid { Margin = new Thickness(12) };
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star), MaxHeight = 300 });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        var addPanel = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8) };
        var newTagBox = new TextBox { Width = 200, Margin = new Thickness(0, 0, 8, 0), VerticalContentAlignment = VerticalAlignment.Center };
        var addBtn = new Button { Content = L("Dlg.TagsAdd"), Width = 60, Padding = new Thickness(4, 2, 4, 2) };
        addPanel.Children.Add(newTagBox);
        addPanel.Children.Add(addBtn);
        Grid.SetRow(addPanel, 0);

        var listBox = new ListBox { ItemsSource = workingCopy, Margin = new Thickness(0, 0, 0, 8), MaxHeight = 300 };
        listBox.ItemTemplate = BuildTagItemTemplate(workingCopy);
        Grid.SetRow(listBox, 1);

        var btnPanel = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        var okBtn = new Button { Content = "OK", Width = 70, IsDefault = true, Margin = new Thickness(0, 0, 8, 0) };
        var cancelBtn = new Button { Content = L("Btn.Cancel"), Width = 70, IsCancel = true };
        btnPanel.Children.Add(okBtn);
        btnPanel.Children.Add(cancelBtn);
        Grid.SetRow(btnPanel, 2);

        root.Children.Add(addPanel); root.Children.Add(listBox); root.Children.Add(btnPanel);
        dialog.Content = root;

        addBtn.Click += (_, _) =>
        {
            var name = newTagBox.Text.Trim();
            if (!string.IsNullOrEmpty(name) && !workingCopy.Contains(name, StringComparer.OrdinalIgnoreCase))
                workingCopy.Add(name);
            newTagBox.Clear(); newTagBox.Focus();
        };
        newTagBox.KeyDown += (_, ke) =>
        {
            if (ke.Key == Key.Enter) addBtn.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        };
        okBtn.Click += (_, _) => dialog.DialogResult = true;

        if (dialog.ShowDialog() != true) return;
        tags.Clear();
        foreach (var t in workingCopy) tags.Add(t);
        _mainVm.FolderPanel.SaveStore();
    }

    private DataTemplate BuildTagItemTemplate(ObservableCollection<string> list)
    {
        var factory = new FrameworkElementFactory(typeof(DockPanel));
        factory.SetValue(DockPanel.LastChildFillProperty, true);

        var delBtn = new FrameworkElementFactory(typeof(Button));
        delBtn.SetValue(DockPanel.DockProperty, Dock.Right);
        delBtn.SetValue(Button.ContentProperty, "✕");
        delBtn.SetValue(Button.WidthProperty, 22.0);
        delBtn.SetValue(Button.HeightProperty, 22.0);
        delBtn.SetValue(Button.MarginProperty, new Thickness(4, 0, 0, 0));
        delBtn.SetValue(Button.PaddingProperty, new Thickness(0));
        delBtn.AddHandler(Button.ClickEvent, new RoutedEventHandler((s, _) =>
        {
            if (s is FrameworkElement fe && fe.DataContext is string tag) list.Remove(tag);
        }));

        var txt = new FrameworkElementFactory(typeof(TextBlock));
        txt.SetBinding(TextBlock.TextProperty, new Binding());
        txt.SetValue(TextBlock.VerticalAlignmentProperty, VerticalAlignment.Center);

        factory.AppendChild(delBtn);
        factory.AppendChild(txt);
        return new DataTemplate { VisualTree = factory };
    }

    // ── Certificate tab ─────────────────────────────────────────────────────

    private void CertGenerate_Click(object sender, RoutedEventArgs e)
    {
        var nameBox = new TextBox { Width = 260, VerticalContentAlignment = VerticalAlignment.Center };
        var dlg = new Window
        {
            Title = L("Cert.GenerateTitle"), Width = 340,
            SizeToContent = SizeToContent.Height,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Owner = this, ResizeMode = ResizeMode.NoResize
        };
        var sp = new StackPanel { Margin = new Thickness(16) };
        sp.Children.Add(new TextBlock { Text = L("Cert.PublisherName"), Margin = new Thickness(0, 0, 0, 6) });
        sp.Children.Add(nameBox);
        var btnRow = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 12, 0, 0) };
        var ok = new Button { Content = "OK", Width = 70, IsDefault = true, Margin = new Thickness(0, 0, 8, 0) };
        var cancel = new Button { Content = L("Btn.Cancel"), Width = 70, IsCancel = true };
        btnRow.Children.Add(ok); btnRow.Children.Add(cancel);
        sp.Children.Add(btnRow);
        dlg.Content = sp;
        ok.Click += (_, _) => dlg.DialogResult = true;
        if (dlg.ShowDialog() != true) return;

        var publisherName = nameBox.Text.Trim();
        if (string.IsNullOrEmpty(publisherName)) return;

        try
        {
            _certVm.GetService().Generate(publisherName);
            _certVm.Refresh();
            MessageBox.Show(L("Cert.GeneratedOk"), L("Msg.Success"), MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, L("Cert.ErrorTitle"), MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void CertExport_Click(object sender, RoutedEventArgs e)
    {
        var password = PromptPassword(L("Cert.Password"), L("Cert.ExportTitle"));
        if (password is null) return;

        var saveDlg = new Microsoft.Win32.SaveFileDialog { Filter = "PFX (*.pfx)|*.pfx", DefaultExt = "pfx" };
        if (saveDlg.ShowDialog() != true) return;

        try
        {
            _certVm.GetService().Export(saveDlg.FileName, password);
            MessageBox.Show(L("Cert.ExportedOk"), L("Msg.Success"), MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, L("Cert.ErrorTitle"), MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void CertImport_Click(object sender, RoutedEventArgs e)
    {
        var openDlg = new Microsoft.Win32.OpenFileDialog { Filter = "PFX (*.pfx)|*.pfx" };
        if (openDlg.ShowDialog() != true) return;

        var password = PromptPassword(L("Cert.Password"), L("Cert.ImportTitle"));
        if (password is null) return;

        try
        {
            _certVm.GetService().Import(openDlg.FileName, password);
            _certVm.Refresh();
            MessageBox.Show(L("Cert.ImportedOk"), L("Msg.Success"), MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, L("Cert.ErrorTitle"), MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void CertRemove_Click(object sender, RoutedEventArgs e)
    {
        if (MessageBox.Show(L("Cert.ConfirmRemove"), L("Msg.Confirm"),
            MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;

        _certVm.GetService().Remove();
        _certVm.Refresh();
    }

    private string? PromptPassword(string label, string title)
    {
        var dlg = new Window
        {
            Title = title, Width = 320,
            SizeToContent = SizeToContent.Height,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Owner = this, ResizeMode = ResizeMode.NoResize
        };
        var sp = new StackPanel { Margin = new Thickness(16) };
        sp.Children.Add(new TextBlock { Text = label, Margin = new Thickness(0, 0, 0, 6) });
        var pwdBox = new PasswordBox { Margin = new Thickness(0, 0, 0, 12) };
        sp.Children.Add(pwdBox);
        var btnRow = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        var ok = new Button { Content = "OK", Width = 70, IsDefault = true, Margin = new Thickness(0, 0, 8, 0) };
        var cancel = new Button { Content = L("Btn.Cancel"), Width = 70, IsCancel = true };
        btnRow.Children.Add(ok); btnRow.Children.Add(cancel);
        sp.Children.Add(btnRow);
        dlg.Content = sp;
        ok.Click += (_, _) => dlg.DialogResult = true;
        return dlg.ShowDialog() == true ? pwdBox.Password : null;
    }
}
