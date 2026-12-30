using System.Windows;
using System.Windows.Controls;
using ComplaintBook.ViewModels;

namespace ComplaintBook.Views;

/// <summary>Форма входу працівника.</summary>
public partial class LoginView : UserControl
{
    public LoginView()
    {
        InitializeComponent();
        Loaded += (_, _) => LoginBox.Focus();
    }

    private void OnSignInClick(object sender, RoutedEventArgs e)
    {
        if (DataContext is LoginViewModel viewModel)
        {
            viewModel.SignIn(PasswordInput.Password);
            PasswordInput.Clear();
        }
    }
}
