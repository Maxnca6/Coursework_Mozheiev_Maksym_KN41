using ComplaintBook.Models;
using Microsoft.Data.Sqlite;

namespace ComplaintBook.Data;

/// <summary>Репозиторій довідника: крім читання вміє зберігати запис.</summary>
public abstract class DirectoryRepository<T> : RepositoryBase<T> where T : DirectoryEntity
{
    protected DirectoryRepository(Database database) : base(database)
    {
    }

    /// <summary>Додає новий запис або оновлює наявний.</summary>
    public void Save(T entity)
    {
        if (entity.IsNew)
        {
            entity.Id = Add(entity);
        }
        else
        {
            Update(entity);
        }
    }

    protected abstract int Add(T entity);

    protected abstract void Update(T entity);
}

/// <summary>Доступ до таблиці Stores.</summary>
public class StoreRepository : DirectoryRepository<Store>
{
    public StoreRepository(Database database) : base(database)
    {
    }

    protected override string Alias => "s";

    protected override string SelectSql =>
        "SELECT s.Id, s.Name, s.City, s.Address, s.Phone, s.IsActive FROM Stores s";

    protected override Store Map(SqliteDataReader reader) => new()
    {
        Id = ReadInt(reader, "Id"),
        Name = ReadString(reader, "Name"),
        City = ReadString(reader, "City"),
        Address = ReadString(reader, "Address"),
        Phone = ReadString(reader, "Phone"),
        IsActive = ReadInt(reader, "IsActive") == 1
    };

    protected override int Add(Store store) => Insert(
        """
        INSERT INTO Stores (Name, City, Address, Phone, IsActive)
        VALUES (@name, @city, @address, @phone, @isActive)
        """,
        ("@name", store.Name),
        ("@city", store.City),
        ("@address", store.Address),
        ("@phone", store.Phone),
        ("@isActive", store.IsActive));

    protected override void Update(Store store) => Execute(
        """
        UPDATE Stores
        SET Name = @name, City = @city, Address = @address, Phone = @phone, IsActive = @isActive
        WHERE Id = @id
        """,
        ("@name", store.Name),
        ("@city", store.City),
        ("@address", store.Address),
        ("@phone", store.Phone),
        ("@isActive", store.IsActive),
        ("@id", store.Id));
}

/// <summary>Доступ до таблиці Categories.</summary>
public class CategoryRepository : DirectoryRepository<Category>
{
    public CategoryRepository(Database database) : base(database)
    {
    }

    protected override string Alias => "c";

    protected override string SelectSql => "SELECT c.Id, c.Name, c.IsActive FROM Categories c";

    protected override Category Map(SqliteDataReader reader) => new()
    {
        Id = ReadInt(reader, "Id"),
        Name = ReadString(reader, "Name"),
        IsActive = ReadInt(reader, "IsActive") == 1
    };

    protected override int Add(Category category) => Insert(
        "INSERT INTO Categories (Name, IsActive) VALUES (@name, @isActive)",
        ("@name", category.Name),
        ("@isActive", category.IsActive));

    protected override void Update(Category category) => Execute(
        "UPDATE Categories SET Name = @name, IsActive = @isActive WHERE Id = @id",
        ("@name", category.Name),
        ("@isActive", category.IsActive),
        ("@id", category.Id));
}

/// <summary>Доступ до таблиці Employees.</summary>
public class EmployeeRepository : DirectoryRepository<Employee>
{
    public EmployeeRepository(Database database) : base(database)
    {
    }

    protected override string Alias => "e";

    protected override string SelectSql =>
        """
        SELECT e.Id, e.Name, e.Login, e.PasswordHash, e.Role, e.StoreId, e.IsActive,
               s.Name AS StoreName
        FROM Employees e
        LEFT JOIN Stores s ON s.Id = e.StoreId
        """;

    public Employee? GetByLogin(string login) =>
        Query($"{SelectSql} WHERE e.Login = @login", ("@login", login)).FirstOrDefault();

    protected override Employee Map(SqliteDataReader reader) => new()
    {
        Id = ReadInt(reader, "Id"),
        Name = ReadString(reader, "Name"),
        Login = ReadString(reader, "Login"),
        PasswordHash = ReadString(reader, "PasswordHash"),
        Role = (EmployeeRole)ReadInt(reader, "Role"),
        StoreId = ReadNullableInt(reader, "StoreId"),
        StoreName = ReadNullableString(reader, "StoreName"),
        IsActive = ReadInt(reader, "IsActive") == 1
    };

    protected override int Add(Employee employee) => Insert(
        """
        INSERT INTO Employees (Name, Login, PasswordHash, Role, StoreId, IsActive)
        VALUES (@name, @login, @passwordHash, @role, @storeId, @isActive)
        """,
        ("@name", employee.Name),
        ("@login", employee.Login),
        ("@passwordHash", employee.PasswordHash),
        ("@role", (int)employee.Role),
        ("@storeId", employee.StoreId),
        ("@isActive", employee.IsActive));

    protected override void Update(Employee employee) => Execute(
        """
        UPDATE Employees
        SET Name = @name, Login = @login, PasswordHash = @passwordHash,
            Role = @role, StoreId = @storeId, IsActive = @isActive
        WHERE Id = @id
        """,
        ("@name", employee.Name),
        ("@login", employee.Login),
        ("@passwordHash", employee.PasswordHash),
        ("@role", (int)employee.Role),
        ("@storeId", employee.StoreId),
        ("@isActive", employee.IsActive),
        ("@id", employee.Id));
}
