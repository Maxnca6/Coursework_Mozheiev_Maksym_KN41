using ComplaintBook.Models;
using ComplaintBook.Services;

namespace ComplaintBook.ViewModels;

/// <summary>Сторінка з трьома довідниками.</summary>
public class DirectoriesViewModel : PageViewModel
{
    public DirectoriesViewModel(DirectoryService directories)
    {
        Stores = new StoreEditorViewModel(directories);
        Categories = new CategoryEditorViewModel(directories);
        Employees = new EmployeeEditorViewModel(directories);
    }

    public override string Title => "Довідники";

    public override string Subtitle => "Записи не видаляють, а вимикають: старі звернення зберігають посилання на них.";

    public StoreEditorViewModel Stores { get; }

    public CategoryEditorViewModel Categories { get; }

    public EmployeeEditorViewModel Employees { get; }

    public override void OnOpened()
    {
        Stores.Reload();
        Categories.Reload();
        Employees.Reload();
    }
}

/// <summary>
/// Спільна поведінка редактора довідника: список, форма, кнопки «Новий» і «Зберегти».
/// Нащадки визначають лише те, чим довідники відрізняються.
/// </summary>
public abstract class DirectoryEditorViewModel<T> : ObservableObject where T : DirectoryEntity, new()
{
    private IReadOnlyList<T> _items = [];
    private T? _selected;
    private T _current = new();
    private string _message = string.Empty;
    private bool _isError;

    protected DirectoryEditorViewModel(DirectoryService directories)
    {
        Directories = directories;
        NewCommand = new RelayCommand(() => Selected = null);
        SaveCommand = new RelayCommand(Save);
    }

    public RelayCommand NewCommand { get; }

    public RelayCommand SaveCommand { get; }

    public IReadOnlyList<T> Items
    {
        get => _items;
        private set => SetProperty(ref _items, value);
    }

    public T? Selected
    {
        get => _selected;
        set
        {
            _selected = value;
            OnPropertyChanged();
            ShowMessage(string.Empty, isError: false);
            Edit(value is null ? new T() : Copy(value));
        }
    }

    /// <summary>Копія запису для форми. Список не змінюється, доки запис не збережено.</summary>
    public T Current
    {
        get => _current;
        private set => SetProperty(ref _current, value);
    }

    public string FormTitle => Current.IsNew ? "Новий запис" : "Редагування";

    public string Message
    {
        get => _message;
        private set => SetProperty(ref _message, value);
    }

    public bool IsError
    {
        get => _isError;
        private set => SetProperty(ref _isError, value);
    }

    protected DirectoryService Directories { get; }

    public virtual void Reload()
    {
        Items = Load();
        Selected = null;
    }

    protected abstract IReadOnlyList<T> Load();

    protected abstract T Copy(T item);

    protected abstract void SaveCurrent();

    protected virtual void Edit(T item)
    {
        Current = item;
        OnPropertyChanged(nameof(FormTitle));
    }

    private void Save()
    {
        try
        {
            SaveCurrent();
        }
        catch (BusinessRuleException exception)
        {
            ShowMessage(exception.Message, isError: true);
            return;
        }

        var id = Current.Id;
        Items = Load();
        Selected = Items.FirstOrDefault(item => item.Id == id);
        ShowMessage("Збережено.", isError: false);
    }

    private void ShowMessage(string message, bool isError)
    {
        IsError = isError;
        Message = message;
    }
}

/// <summary>Редактор довідника магазинів.</summary>
public class StoreEditorViewModel : DirectoryEditorViewModel<Store>
{
    public StoreEditorViewModel(DirectoryService directories) : base(directories)
    {
    }

    protected override IReadOnlyList<Store> Load() => Directories.GetStores();

    protected override Store Copy(Store item) => new()
    {
        Id = item.Id,
        Name = item.Name,
        City = item.City,
        Address = item.Address,
        Phone = item.Phone,
        IsActive = item.IsActive
    };

    protected override void SaveCurrent() => Directories.SaveStore(Current);
}

/// <summary>Редактор довідника категорій.</summary>
public class CategoryEditorViewModel : DirectoryEditorViewModel<Category>
{
    public CategoryEditorViewModel(DirectoryService directories) : base(directories)
    {
    }

    protected override IReadOnlyList<Category> Load() => Directories.GetCategories();

    protected override Category Copy(Category item) => new()
    {
        Id = item.Id,
        Name = item.Name,
        IsActive = item.IsActive
    };

    protected override void SaveCurrent() => Directories.SaveCategory(Current);
}

/// <summary>Редактор облікових записів працівників.</summary>
public class EmployeeEditorViewModel : DirectoryEditorViewModel<Employee>
{
    private IReadOnlyList<Store> _stores = [];
    private string _newPassword = string.Empty;

    public EmployeeEditorViewModel(DirectoryService directories) : base(directories)
    {
    }

    public IReadOnlyList<Option<EmployeeRole>> Roles { get; } =
        Enum.GetValues<EmployeeRole>().Select(role => new Option<EmployeeRole>(EnumText.Describe(role), role)).ToList();

    public IReadOnlyList<Store> Stores
    {
        get => _stores;
        private set => SetProperty(ref _stores, value);
    }

    public EmployeeRole Role
    {
        get => Current.Role;
        set
        {
            Current.Role = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(NeedsStore));
        }
    }

    /// <summary>Магазин указують лише для керівника.</summary>
    public bool NeedsStore => Role == EmployeeRole.Manager;

    public string NewPassword
    {
        get => _newPassword;
        set => SetProperty(ref _newPassword, value);
    }

    public string PasswordHint => Current.IsNew
        ? $"Щонайменше {DirectoryService.MinPasswordLength} символів, літери та цифри."
        : "Залиште порожнім, щоб не змінювати пароль.";

    public override void Reload()
    {
        Stores = Directories.GetStores();
        base.Reload();
    }

    protected override IReadOnlyList<Employee> Load() => Directories.GetEmployees();

    protected override Employee Copy(Employee item) => new()
    {
        Id = item.Id,
        Name = item.Name,
        Login = item.Login,
        PasswordHash = item.PasswordHash,
        Role = item.Role,
        StoreId = item.StoreId,
        StoreName = item.StoreName,
        IsActive = item.IsActive
    };

    protected override void Edit(Employee item)
    {
        base.Edit(item);
        NewPassword = string.Empty;
        OnPropertyChanged(nameof(Role));
        OnPropertyChanged(nameof(NeedsStore));
        OnPropertyChanged(nameof(PasswordHint));
    }

    protected override void SaveCurrent() => Directories.SaveEmployee(Current, NewPassword);
}
