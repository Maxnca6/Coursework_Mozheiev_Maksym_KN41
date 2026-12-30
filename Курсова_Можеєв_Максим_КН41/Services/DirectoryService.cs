using ComplaintBook.Data;
using ComplaintBook.Models;

namespace ComplaintBook.Services;

/// <summary>Ведення довідників: магазини, категорії та працівники.</summary>
public class DirectoryService
{
    public const int MinPasswordLength = 8;

    private readonly StoreRepository _stores;
    private readonly CategoryRepository _categories;
    private readonly EmployeeRepository _employees;

    public DirectoryService(StoreRepository stores, CategoryRepository categories, EmployeeRepository employees)
    {
        _stores = stores;
        _categories = categories;
        _employees = employees;
    }

    public List<Store> GetStores(bool onlyActive = false) => Select(_stores, onlyActive);

    public List<Category> GetCategories(bool onlyActive = false) => Select(_categories, onlyActive);

    public List<Employee> GetEmployees() => Select(_employees, onlyActive: false);

    public void SaveStore(Store store)
    {
        store.Name = RequireValue(store.Name, "Назва магазину");
        store.City = RequireValue(store.City, "Місто");
        store.Address = RequireValue(store.Address, "Адреса");
        if (!ContactRules.TryNormalizePhone(store.Phone, out var phone))
        {
            throw new BusinessRuleException("Телефон має бути у форматі +380XXXXXXXXX або 0XXXXXXXXX.");
        }

        store.Phone = phone;
        EnsureUnique(_stores, store, item => item.Name, "Магазин із такою назвою вже є.");
        _stores.Save(store);
    }

    public void SaveCategory(Category category)
    {
        category.Name = RequireValue(category.Name, "Назва категорії");
        EnsureUnique(_categories, category, item => item.Name, "Така категорія вже є.");
        _categories.Save(category);
    }

    /// <param name="employee">Дані працівника.</param>
    /// <param name="newPassword">Новий пароль або порожній рядок, щоб залишити чинний.</param>
    public void SaveEmployee(Employee employee, string newPassword)
    {
        employee.Name = RequireValue(employee.Name, "Прізвище та ім'я");
        employee.Login = RequireValue(employee.Login, "Логін");
        EnsureUnique(_employees, employee, item => item.Login, "Такий логін уже зайнято.");

        if (employee.IsAdministrator)
        {
            employee.StoreId = null;
        }
        else if (employee.StoreId is null)
        {
            throw new BusinessRuleException("Для керівника потрібно вибрати магазин.");
        }

        EnsureAdministratorRemains(employee);

        if (employee.IsNew || newPassword.Length > 0)
        {
            EnsureStrongPassword(newPassword);
            employee.PasswordHash = PasswordHasher.Hash(newPassword);
        }

        _employees.Save(employee);
    }

    private static List<T> Select<T>(DirectoryRepository<T> repository, bool onlyActive) where T : DirectoryEntity =>
        repository.GetAll()
            .Where(item => item.IsActive || !onlyActive)
            .OrderBy(item => item.Name, StringComparer.CurrentCulture)
            .ToList();

    private static string RequireValue(string value, string fieldName)
    {
        value = value.Trim();
        if (value.Length == 0)
        {
            throw new BusinessRuleException($"Заповніть поле «{fieldName}».");
        }

        return value;
    }

    private static void EnsureUnique<T>(
        DirectoryRepository<T> repository, T entity, Func<T, string> key, string message) where T : DirectoryEntity
    {
        var isDuplicate = repository.GetAll().Any(item =>
            item.Id != entity.Id && string.Equals(key(item), key(entity), StringComparison.CurrentCultureIgnoreCase));
        if (isDuplicate)
        {
            throw new BusinessRuleException(message);
        }
    }

    /// <summary>Не дає вимкнути останнього адміністратора, інакше в систему ніхто не зможе ввійти.</summary>
    private void EnsureAdministratorRemains(Employee employee)
    {
        if (employee.IsAdministrator && employee.IsActive)
        {
            return;
        }

        var hasAnother = _employees.GetAll().Any(item =>
            item.Id != employee.Id && item.IsAdministrator && item.IsActive);
        if (!hasAnother)
        {
            throw new BusinessRuleException("У системі має залишитися хоча б один активний адміністратор.");
        }
    }

    private static void EnsureStrongPassword(string password)
    {
        if (password.Length < MinPasswordLength || !password.Any(char.IsLetter) || !password.Any(char.IsDigit))
        {
            throw new BusinessRuleException(
                $"Пароль має містити щонайменше {MinPasswordLength} символів, зокрема літери та цифри.");
        }
    }
}
