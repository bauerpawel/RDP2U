using System.Windows;
using System.Windows.Input;

namespace RDP2U.Views;

public partial class MasterPasswordDialog : Window
{
    public string Password { get; private set; } = "";
    public bool RememberPassword => RememberCheck.IsChecked == true;

    public MasterPasswordDialog() => InitializeComponent();

    public void ShowError(string message)
    {
        ErrorText.Text = message;
        ErrorText.Visibility = Visibility.Visible;
        PasswordBox.Clear();
        PasswordBox.Focus();
    }

    private void Unlock_Click(object sender, RoutedEventArgs e)
    {
        Password = PasswordBox.Password;
        DialogResult = true;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;

    private void PasswordBox_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == Key.Enter) Unlock_Click(sender, new RoutedEventArgs());
    }
}
