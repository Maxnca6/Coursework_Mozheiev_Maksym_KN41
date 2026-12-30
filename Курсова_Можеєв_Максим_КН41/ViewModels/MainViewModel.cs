using ComplaintBook.Models;
using ComplaintBook.Services;

namespace ComplaintBook.ViewModels;

/// <summary>Пункт бічного меню.</summary>
/// <param name="Title">Підпис пункту.</param>
/// <param name="Icon">Символ шрифту Segoe MDL2 Assets.</param>
/// <param name="Page">Сторінка, яку відкриває пункт.</param>
public record NavigationItem(string Title, string Icon, PageViewModel Page);

/// <summary>Головне вікно: меню залежно від ролі та поточна сторінка.</summary>
public class MainViewModel : ObservableObject
{
    private readonly AuthService _auth;

    private readonly NavigationItem _home;
    private readonly NavigationItem _submit;
    private readonly NavigationItem _track;
    private readonly NavigationItem _login;
    private readonly NavigationItem _journal;
    private readonly NavigationItem _statistics;
    private readonly NavigationItem _directories;

    private IReadOnlyList<NavigationItem> _items = [];
    private NavigationItem? _selectedItem;

    public MainViewModel(
        AuthService auth, AppealService appeals, DirectoryService directories, IDialogService dialogs)
    {
        _auth = auth;

        _home = new NavigationItem("Головна", "\uE80F", new HomeViewModel(OpenSubmit, OpenTrack, OpenLogin));
        _submit = new NavigationItem("Нове звернення", "\uE70F", new SubmitViewModel(appeals, directories));
        _track = new NavigationItem("Стан звернення", "\uE721", new TrackViewModel(appeals));
        _login = new NavigationItem("Вхід для працівників", "\uE77B", new LoginViewModel(auth));
        _journal = new NavigationItem("Журнал звернень", "\uE8FD", new JournalViewModel(auth, appeals, directories, dialogs));
        _statistics = new NavigationItem("Статистика", "\uE9D2", new StatisticsViewModel(auth, appeals, directories));
        _directories = new NavigationItem("Довідники", "\uE8F1", new DirectoriesViewModel(directories));

        LogoutCommand = new RelayCommand(_auth.Logout);
        _auth.CurrentEmployeeChanged += (_, _) => RebuildMenu();
        RebuildMenu();
    }

    public RelayCommand LogoutCommand { get; }

    public IReadOnlyList<NavigationItem> Items
    {
        get => _items;
        private set => SetProperty(ref _items, value);
    }

    public NavigationItem? SelectedItem
    {
        get => _selectedItem;
        set
        {
            if (SetProperty(ref _selectedItem, value) && value is not null)
            {
                value.Page.OnOpened();
                OnPropertyChanged(nameof(CurrentPage));
            }
        }
    }

    public PageViewModel? CurrentPage => SelectedItem?.Page;

    public Employee? CurrentEmployee => _auth.CurrentEmployee;

    public bool IsEmployeeSignedIn => CurrentEmployee is not null;

    public string EmployeeRoleText => EnumText.Describe(CurrentEmployee?.Role);

    private void OpenSubmit() => SelectedItem = _submit;

    private void OpenTrack() => SelectedItem = _track;

    private void OpenLogin() => SelectedItem = _login;

    /// <summary>Складає меню: покупець, керівник магазину й адміністратор бачать різні пункти.</summary>
    private void RebuildMenu()
    {
        Items = CurrentEmployee switch
        {
            null => [_home, _submit, _track, _login],
            { IsAdministrator: true } => [_journal, _statistics, _directories],
            _ => [_journal, _statistics]
        };
        SelectedItem = Items[0];

        OnPropertyChanged(nameof(CurrentEmployee));
        OnPropertyChanged(nameof(IsEmployeeSignedIn));
        OnPropertyChanged(nameof(EmployeeRoleText));
    }
}
