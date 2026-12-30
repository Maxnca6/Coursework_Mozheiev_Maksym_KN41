using System.Windows;
using ComplaintBook.Models;
using ComplaintBook.Services;

namespace ComplaintBook.ViewModels;

/// <summary>Повідомлення про помилки полів. Для поля без помилки повертає порожній рядок.</summary>
public class FieldErrors
{
    private readonly Dictionary<string, string> _errors;

    public FieldErrors(Dictionary<string, string>? errors = null)
    {
        _errors = errors ?? [];
    }

    public string this[string field] => _errors.GetValueOrDefault(field, string.Empty);
}

/// <summary>Форма реєстрації звернення.</summary>
public class SubmitViewModel : PageViewModel
{
    private readonly AppealService _appeals;
    private readonly DirectoryService _directories;

    private AppealDraft _draft = new();
    private FieldErrors _errors = new();
    private bool _wasRejected;
    private Appeal? _registered;
    private IReadOnlyList<Store> _stores = [];
    private IReadOnlyList<Category> _categories = [];

    public SubmitViewModel(AppealService appeals, DirectoryService directories)
    {
        _appeals = appeals;
        _directories = directories;
        SubmitCommand = new RelayCommand(Submit);
        CopyCommand = new RelayCommand(CopyToClipboard);
        NewAppealCommand = new RelayCommand(OnOpened);
    }

    public override string Title => "Нове звернення";

    public override string Subtitle => "Поля з зірочкою обов'язкові.";

    public RelayCommand SubmitCommand { get; }

    public RelayCommand CopyCommand { get; }

    public RelayCommand NewAppealCommand { get; }

    public IReadOnlyList<Option<AppealType>> Types { get; } =
        Enum.GetValues<AppealType>().Select(type => new Option<AppealType>(EnumText.Describe(type), type)).ToList();

    public IReadOnlyList<Store> Stores
    {
        get => _stores;
        private set => SetProperty(ref _stores, value);
    }

    public IReadOnlyList<Category> Categories
    {
        get => _categories;
        private set => SetProperty(ref _categories, value);
    }

    /// <summary>Дані форми. Поля вводу прив'язані до властивостей цього об'єкта.</summary>
    public AppealDraft Draft
    {
        get => _draft;
        private set => SetProperty(ref _draft, value);
    }

    /// <summary>Текст винесено окремо, щоб лічильник символів оновлювався під час введення.</summary>
    public string Text
    {
        get => Draft.Text;
        set
        {
            Draft.Text = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(TextCounter));
        }
    }

    public string TextCounter => $"{Text.Trim().Length} / {AppealValidator.MaxTextLength}";

    public int MaxTextLength => AppealValidator.MaxTextLength;

    public FieldErrors Errors
    {
        get => _errors;
        private set => SetProperty(ref _errors, value);
    }

    /// <summary>Щойно зареєстроване звернення. Поки воно є, замість форми видно номер і код.</summary>
    public Appeal? Registered
    {
        get => _registered;
        private set
        {
            if (SetProperty(ref _registered, value))
            {
                OnPropertyChanged(nameof(IsRegistered));
            }
        }
    }

    public bool IsRegistered => Registered is not null;

    public override void OnOpened()
    {
        Stores = _directories.GetStores(onlyActive: true);
        Categories = _directories.GetCategories(onlyActive: true);
        Draft = new AppealDraft();
        Text = string.Empty;
        Errors = new FieldErrors();
        ErrorMessage = string.Empty;
        Registered = null;
        _wasRejected = false;
    }

    /// <summary>
    /// Оновлює повідомлення під полями. До першої невдалої спроби нічого не показує,
    /// щоб не дорікати користувачеві за поля, які він ще не встиг заповнити.
    /// </summary>
    public void RefreshErrors()
    {
        if (_wasRejected)
        {
            ShowErrors(AppealValidator.Validate(Draft));
        }
    }

    private void Submit()
    {
        var errors = AppealValidator.Validate(Draft);
        ShowErrors(errors);
        _wasRejected = errors.Count > 0;
        if (!_wasRejected)
        {
            TryRun(() => Registered = _appeals.Register(Draft));
        }
    }

    private void ShowErrors(Dictionary<string, string> errors)
    {
        Errors = new FieldErrors(errors);
        ErrorMessage = errors.Count > 0 ? "Перевірте поля, позначені червоним." : string.Empty;
    }

    private void CopyToClipboard()
    {
        if (Registered is not null)
        {
            Clipboard.SetText($"Номер звернення: {Registered.Number}{Environment.NewLine}Код доступу: {Registered.AccessCode}");
        }
    }
}
