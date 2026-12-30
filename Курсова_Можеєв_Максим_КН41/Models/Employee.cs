namespace ComplaintBook.Models;

/// <summary>Працівник мережі, який має обліковий запис. Name містить прізвище та ім'я.</summary>
public class Employee : DirectoryEntity
{
    public string Login { get; set; } = string.Empty;

    /// <summary>Геш пароля разом із сіллю. Сам пароль ніде не зберігається.</summary>
    public string PasswordHash { get; set; } = string.Empty;

    public EmployeeRole Role { get; set; } = EmployeeRole.Manager;

    /// <summary>Магазин керівника. Для адміністратора мережі дорівнює null.</summary>
    public int? StoreId { get; set; }

    public string? StoreName { get; set; }

    public bool IsAdministrator => Role == EmployeeRole.Administrator;

    /// <summary>Перевіряє, чи має працівник доступ до звернень указаного магазину.</summary>
    public bool CanAccessStore(int storeId) => IsAdministrator || StoreId == storeId;
}
