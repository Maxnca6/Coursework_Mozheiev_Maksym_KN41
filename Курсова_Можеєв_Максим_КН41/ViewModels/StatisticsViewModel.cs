using ComplaintBook.Models;
using ComplaintBook.Services;

namespace ComplaintBook.ViewModels;

/// <summary>Показники роботи зі зверненнями за вибраний період.</summary>
public class StatisticsViewModel : PageViewModel
{
    private const int DefaultPeriodDays = 90;

    private readonly AuthService _auth;
    private readonly AppealService _appeals;
    private readonly DirectoryService _directories;

    private DateTime? _from;
    private DateTime? _to;
    private IReadOnlyList<Option<int>> _stores = [];
    private Option<int>? _selectedStore;
    private StatisticsReport _report = new();

    public StatisticsViewModel(AuthService auth, AppealService appeals, DirectoryService directories)
    {
        _auth = auth;
        _appeals = appeals;
        _directories = directories;
    }

    public override string Title => "Статистика";

    public override string Subtitle => "Показники рахуються за датою реєстрації звернення.";

    public DateTime? From
    {
        get => _from;
        set => ChangeAndReload(ref _from, value, nameof(From));
    }

    public DateTime? To
    {
        get => _to;
        set => ChangeAndReload(ref _to, value, nameof(To));
    }

    public IReadOnlyList<Option<int>> Stores
    {
        get => _stores;
        private set => SetProperty(ref _stores, value);
    }

    public Option<int>? SelectedStore
    {
        get => _selectedStore;
        set => ChangeAndReload(ref _selectedStore, value, nameof(SelectedStore));
    }

    public bool IsAdministrator => _auth.CurrentEmployee?.IsAdministrator == true;

    public StatisticsReport Report
    {
        get => _report;
        private set
        {
            _report = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(AverageText));
            OnPropertyChanged(nameof(OnTimeText));
        }
    }

    public string AverageText => Report.AverageResponseDays is { } days ? $"{days:F1} дн." : "немає даних";

    public string OnTimeText => Report.OnTimePercent is { } percent ? $"{percent:F0} %" : "немає даних";

    public override void OnOpened()
    {
        _from = DateTime.Today.AddDays(-DefaultPeriodDays);
        _to = DateTime.Today;
        Stores =
        [
            new("Усі магазини", null),
            .. _directories.GetStores().Select(store => new Option<int>(store.Name, store.Id))
        ];
        _selectedStore = Stores[0];

        OnPropertyChanged(nameof(From));
        OnPropertyChanged(nameof(To));
        OnPropertyChanged(nameof(SelectedStore));
        OnPropertyChanged(nameof(IsAdministrator));
        Reload();
    }

    private void ChangeAndReload<T>(ref T field, T value, string propertyName)
    {
        if (SetProperty(ref field, value, propertyName))
        {
            Reload();
        }
    }

    private void Reload()
    {
        if (_auth.CurrentEmployee is not { } employee)
        {
            return;
        }

        if (From > To)
        {
            ErrorMessage = "Початок періоду пізніший за кінець.";
            return;
        }

        ErrorMessage = string.Empty;
        var filter = new AppealFilter { From = From, To = To, StoreId = SelectedStore?.Value };
        Report = StatisticsService.Build(_appeals.Find(filter, employee), DateTime.Now);
    }
}
