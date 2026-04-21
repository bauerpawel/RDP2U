using System.Windows;
using RDP2U.ViewModels;

namespace RDP2U.Views;

public partial class ConnectionEditDialog : Window
{
    private readonly ConnectionEditViewModel _vm;

    public ConnectionEditDialog(ConnectionEditViewModel vm)
    {
        InitializeComponent();
        _vm = vm;
        DataContext = vm;
        PasswordBox.Password = vm.Password;
    }

    private void PasswordBox_PasswordChanged(object sender, RoutedEventArgs e)
        => _vm.Password = PasswordBox.Password;

    private void ShowPass_Checked(object sender, RoutedEventArgs e)
    {
        PasswordText.Text = PasswordBox.Password;
        PasswordBox.Visibility = Visibility.Collapsed;
        PasswordText.Visibility = Visibility.Visible;
    }

    private void ShowPass_Unchecked(object sender, RoutedEventArgs e)
    {
        _vm.Password = PasswordText.Text;
        PasswordBox.Password = PasswordText.Text;
        PasswordText.Visibility = Visibility.Collapsed;
        PasswordBox.Visibility = Visibility.Visible;
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (!_vm.IsValid)
        {
            System.Windows.MessageBox.Show(L("Msg.ValidationError"), L("Msg.ValidationTitle"),
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        DialogResult = true;
    }

    private static string L(string key) => RDP2U.Services.LocalizationService.L(key);
}
