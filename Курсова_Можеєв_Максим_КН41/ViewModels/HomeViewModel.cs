using ComplaintBook.Services;

namespace ComplaintBook.ViewModels;

/// <summary>Стартова сторінка з трьома діями.</summary>
public class HomeViewModel : PageViewModel
{
    public HomeViewModel(Action openSubmit, Action openTrack, Action openLogin)
    {
        SubmitCommand = new RelayCommand(openSubmit);
        TrackCommand = new RelayCommand(openTrack);
        LoginCommand = new RelayCommand(openLogin);
    }

    public override string Title => "Книга скарг та пропозицій";

    public override string Subtitle => "Розкажіть, що сталося або що варто поліпшити. Відповідь надійде не пізніше ніж за 15 днів.";

    public RelayCommand SubmitCommand { get; }

    public RelayCommand TrackCommand { get; }

    public RelayCommand LoginCommand { get; }
}

/// <summary>Вхід працівника.</summary>
public class LoginViewModel : PageViewModel
{
    private readonly AuthService _auth;
    private string _login = string.Empty;

    public LoginViewModel(AuthService auth)
    {
        _auth = auth;
    }

    public override string Title => "Вхід для працівників";

    public override string Subtitle => "Обліковий запис видає адміністратор мережі.";

    public string Login
    {
        get => _login;
        set => SetProperty(ref _login, value);
    }

    public override void OnOpened()
    {
        Login = string.Empty;
        ErrorMessage = string.Empty;
    }

    /// <summary>Пароль передає вікно: WPF навмисно не дозволяє прив'язувати його до властивості.</summary>
    public void SignIn(string password) => TryRun(() => _auth.Login(Login, password));
}
