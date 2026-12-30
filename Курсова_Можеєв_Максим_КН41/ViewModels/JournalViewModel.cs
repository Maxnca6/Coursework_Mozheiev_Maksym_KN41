using ComplaintBook.Models;
using ComplaintBook.Services;

namespace ComplaintBook.ViewModels;

/// <summary>Журнал звернень: відбір, перегляд і розгляд.</summary>
public class JournalViewModel : PageViewModel
{
    private readonly AuthService _auth;
    private readonly AppealService _appeals;
    private readonly DirectoryService _directories;
    private readonly IDialogService _dialogs;

    private AppealFilter _filter = new();
    private IReadOnlyList<Option<int>> _stores = [];
    private IReadOnlyList<Appeal> _items = [];
    private Appeal? _selected;
    private IReadOnlyList<HistoryRecord> _history = [];
    private string _comment = string.Empty;

    public JournalViewModel(
        AuthService auth, AppealService appeals, DirectoryService directories, IDialogService dialogs)
    {
        _auth = auth;
        _appeals = appeals;
        _directories = directories;
        _dialogs = dialogs;

        ResetCommand = new RelayCommand(ResetFilter);
        ExportCommand = new RelayCommand(Export, () => Items.Count > 0);
        TakeCommand = new RelayCommand(
            () => Apply((id, employee) => _appeals.TakeToWork(id, employee)),
            () => CanMoveTo(AppealStatus.InProgress) && Selected?.Status == AppealStatus.New);
        AnswerCommand = new RelayCommand(
            () => Apply((id, employee) => _appeals.Answer(id, Comment, employee)),
            () => CanMoveTo(AppealStatus.Answered));
        ExtendCommand = new RelayCommand(
            () => Apply((id, employee) => _appeals.ExtendDeadline(id, Comment, employee)),
            () => Selected?.IsPending == true);
        RejectCommand = new RelayCommand(Reject, () => CanMoveTo(AppealStatus.Rejected));
        CloseCommand = new RelayCommand(
            () => Apply((id, employee) => _appeals.Close(id, employee)),
            () => CanMoveTo(AppealStatus.Closed));
    }

    public override string Title => "Журнал звернень";

    public override string Subtitle => _auth.CurrentEmployee is { IsAdministrator: false } manager
        ? $"{manager.StoreName}. Червоним позначено прострочені звернення."
        : "Усі магазини мережі. Червоним позначено прострочені звернення.";

    public RelayCommand ResetCommand { get; }

    public RelayCommand ExportCommand { get; }

    public RelayCommand TakeCommand { get; }

    public RelayCommand AnswerCommand { get; }

    public RelayCommand ExtendCommand { get; }

    public RelayCommand RejectCommand { get; }

    public RelayCommand CloseCommand { get; }

    public IReadOnlyList<Option<AppealType>> Types { get; } =
    [
        new("Усі види", null),
        .. Enum.GetValues<AppealType>().Select(type => new Option<AppealType>(EnumText.Describe(type), type))
    ];

    public IReadOnlyList<Option<AppealStatus>> Statuses { get; } =
    [
        new("Усі стани", null),
        .. Enum.GetValues<AppealStatus>().Select(status => new Option<AppealStatus>(EnumText.Describe(status), status))
    ];

    public IReadOnlyList<Option<int>> Stores
    {
        get => _stores;
        private set => SetProperty(ref _stores, value);
    }

    public bool IsAdministrator => _auth.CurrentEmployee?.IsAdministrator == true;

    public string SearchText
    {
        get => _filter.SearchText;
        set => ChangeFilter(() => _filter.SearchText = value);
    }

    public Option<AppealType>? SelectedType
    {
        get => Types.First(option => option.Value == _filter.Type);
        set => ChangeFilter(() => _filter.Type = value?.Value);
    }

    public Option<AppealStatus>? SelectedStatus
    {
        get => Statuses.First(option => option.Value == _filter.Status);
        set => ChangeFilter(() => _filter.Status = value?.Value);
    }

    public Option<int>? SelectedStore
    {
        get => Stores.FirstOrDefault(option => option.Value == _filter.StoreId);
        set => ChangeFilter(() => _filter.StoreId = value?.Value);
    }

    public bool OnlyOverdue
    {
        get => _filter.OnlyOverdue;
        set => ChangeFilter(() => _filter.OnlyOverdue = value);
    }

    public IReadOnlyList<Appeal> Items
    {
        get => _items;
        private set
        {
            _items = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(CountText));
        }
    }

    public string CountText => $"Знайдено: {Items.Count}";

    public Appeal? Selected
    {
        get => _selected;
        set
        {
            _selected = value;
            History = value is null ? [] : _appeals.GetHistory(value.Id);
            Comment = string.Empty;
            ErrorMessage = string.Empty;
            OnPropertyChanged();
            OnPropertyChanged(nameof(HasSelected));
            OnPropertyChanged(nameof(HasResponse));
            OnPropertyChanged(nameof(CanWrite));
        }
    }

    public bool HasSelected => Selected is not null;

    public bool HasResponse => Selected?.ResponseText is not null;

    /// <summary>Поле для тексту потрібне, лише поки звернення розглядають.</summary>
    public bool CanWrite => Selected?.IsPending == true;

    public IReadOnlyList<HistoryRecord> History
    {
        get => _history;
        private set => SetProperty(ref _history, value);
    }

    /// <summary>Текст відповіді, причина відхилення або причина продовження строку.</summary>
    public string Comment
    {
        get => _comment;
        set => SetProperty(ref _comment, value);
    }

    public override void OnOpened()
    {
        Stores =
        [
            new("Усі магазини", null),
            .. _directories.GetStores().Select(store => new Option<int>(store.Name, store.Id))
        ];
        OnPropertyChanged(nameof(IsAdministrator));
        OnPropertyChanged(nameof(Subtitle));
        ResetFilter();
    }

    private void ResetFilter()
    {
        _filter = new AppealFilter();
        OnPropertyChanged(nameof(SearchText));
        OnPropertyChanged(nameof(SelectedType));
        OnPropertyChanged(nameof(SelectedStatus));
        OnPropertyChanged(nameof(SelectedStore));
        OnPropertyChanged(nameof(OnlyOverdue));
        Reload(null);
    }

    private void ChangeFilter(Action change)
    {
        change();
        Reload(Selected?.Id);
    }

    /// <summary>Перечитує список і за можливості залишає вибраним те саме звернення.</summary>
    private void Reload(int? selectedId)
    {
        if (_auth.CurrentEmployee is not { } employee)
        {
            return;
        }

        Items = _appeals.Find(_filter, employee);
        Selected = Items.FirstOrDefault(appeal => appeal.Id == selectedId);
    }

    private bool CanMoveTo(AppealStatus status) =>
        Selected is not null && AppealWorkflow.CanMove(Selected.Status, status);

    private void Apply(Func<int, Employee, Appeal> action)
    {
        if (Selected is not { } appeal || _auth.CurrentEmployee is not { } employee)
        {
            return;
        }

        if (TryRun(() => action(appeal.Id, employee)))
        {
            Reload(appeal.Id);
        }
    }

    private void Reject()
    {
        if (_dialogs.Confirm("Відхилити звернення? Повернути його в роботу буде не можна."))
        {
            Apply((id, employee) => _appeals.Reject(id, Comment, employee));
        }
    }

    private void Export()
    {
        if (_dialogs.AskSavePath($"Звернення {DateTime.Today:yyyy-MM-dd}.csv") is not { } path)
        {
            return;
        }

        try
        {
            CsvExportService.Export(path, Items);
            _dialogs.ShowInfo($"Збережено звернень: {Items.Count}.");
        }
        catch (Exception exception) when (exception is System.IO.IOException or UnauthorizedAccessException)
        {
            _dialogs.ShowError("Не вдалося зберегти файл. Можливо, він відкритий в іншій програмі.");
        }
    }
}
