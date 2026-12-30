using ComplaintBook.Models;
using ComplaintBook.Services;

namespace ComplaintBook.ViewModels;

/// <summary>Перевірка стану звернення покупцем і оцінка відповіді.</summary>
public class TrackViewModel : PageViewModel
{
    private readonly AppealService _appeals;

    private string _number = string.Empty;
    private string _accessCode = string.Empty;
    private string _comment = string.Empty;
    private Appeal? _appeal;
    private IReadOnlyList<HistoryRecord> _history = [];

    public TrackViewModel(AppealService appeals)
    {
        _appeals = appeals;
        FindCommand = new RelayCommand(Find);
        ConfirmCommand = new RelayCommand(() => Apply(appeal => _appeals.ConfirmByCustomer(appeal.Id)));
        ReopenCommand = new RelayCommand(() => Apply(appeal => _appeals.ReopenByCustomer(appeal.Id, Comment)));
    }

    public override string Title => "Стан звернення";

    public override string Subtitle => "Введіть номер і код, які ви отримали після реєстрації.";

    public RelayCommand FindCommand { get; }

    public RelayCommand ConfirmCommand { get; }

    public RelayCommand ReopenCommand { get; }

    public string Number
    {
        get => _number;
        set => SetProperty(ref _number, value);
    }

    public string AccessCode
    {
        get => _accessCode;
        set => SetProperty(ref _accessCode, value);
    }

    /// <summary>Пояснення покупця, чому відповідь його не влаштувала.</summary>
    public string Comment
    {
        get => _comment;
        set => SetProperty(ref _comment, value);
    }

    public Appeal? Appeal
    {
        get => _appeal;
        private set
        {
            _appeal = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(HasAppeal));
            OnPropertyChanged(nameof(HasResponse));
            OnPropertyChanged(nameof(CanRate));
        }
    }

    public IReadOnlyList<HistoryRecord> History
    {
        get => _history;
        private set => SetProperty(ref _history, value);
    }

    public bool HasAppeal => Appeal is not null;

    public bool HasResponse => Appeal?.ResponseText is not null;

    /// <summary>Погодитися чи не погодитися можна лише з наданою відповіддю.</summary>
    public bool CanRate => Appeal?.Status == AppealStatus.Answered;

    public override void OnOpened()
    {
        Number = string.Empty;
        AccessCode = string.Empty;
        ErrorMessage = string.Empty;
        Show(null);
    }

    private void Find()
    {
        Show(null);
        TryRun(() => Show(_appeals.Track(Number, AccessCode)));
    }

    private void Apply(Func<Appeal, Appeal> action)
    {
        if (Appeal is not null)
        {
            TryRun(() => Show(action(Appeal)));
        }
    }

    private void Show(Appeal? appeal)
    {
        Appeal = appeal;
        History = appeal is null ? [] : _appeals.GetHistory(appeal.Id);
        Comment = string.Empty;
    }
}
