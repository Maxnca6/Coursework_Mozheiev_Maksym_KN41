namespace ComplaintBook.Models;

/// <summary>Магазин торгової мережі.</summary>
public class Store : DirectoryEntity
{
    public string City { get; set; } = string.Empty;

    public string Address { get; set; } = string.Empty;

    public string Phone { get; set; } = string.Empty;

    /// <summary>Назва разом з адресою, щоб покупець не переплутав магазини.</summary>
    public string DisplayName => $"{Name}, {City}, {Address}";
}

/// <summary>Категорія звернення (якість товару, обслуговування тощо).</summary>
public class Category : DirectoryEntity
{
}
