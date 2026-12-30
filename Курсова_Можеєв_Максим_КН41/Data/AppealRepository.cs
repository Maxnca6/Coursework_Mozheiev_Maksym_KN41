using System.Globalization;
using ComplaintBook.Models;
using Microsoft.Data.Sqlite;

namespace ComplaintBook.Data;

/// <summary>
/// Доступ до таблиці Appeals. Зміна звернення та запис про неї в журналі
/// виконуються в одній транзакції: зберігається або все, або нічого.
/// </summary>
public class AppealRepository : RepositoryBase<Appeal>
{
    public AppealRepository(Database database) : base(database)
    {
    }

    protected override string Alias => "a";

    protected override string SelectSql =>
        """
        SELECT a.*, s.Name AS StoreName, c.Name AS CategoryName
        FROM Appeals a
        JOIN Stores s ON s.Id = a.StoreId
        JOIN Categories c ON c.Id = a.CategoryId
        """;

    public Appeal? GetByNumber(string number) =>
        Query($"{SelectSql} WHERE a.Number = @number", ("@number", number)).FirstOrDefault();

    /// <summary>
    /// Повертає звернення за умовами відбору, спочатку найновіші. Пошук за текстом
    /// виконує сервіс, бо LIKE у SQLite не ігнорує регістр кириличних літер.
    /// </summary>
    public List<Appeal> Find(AppealFilter filter)
    {
        var conditions = new List<string>();
        var parameters = new List<(string Name, object? Value)>();

        void AddCondition(string condition, string name, object value)
        {
            conditions.Add(condition);
            parameters.Add((name, value));
        }

        if (filter.Type is { } type)
        {
            AddCondition("a.Type = @type", "@type", (int)type);
        }

        if (filter.Status is { } status)
        {
            AddCondition("a.Status = @status", "@status", (int)status);
        }

        if (filter.StoreId is { } storeId)
        {
            AddCondition("a.StoreId = @storeId", "@storeId", storeId);
        }

        if (filter.From is { } from)
        {
            AddCondition("a.CreatedAt >= @from", "@from", ToDbDate(from.Date));
        }

        if (filter.To is { } to)
        {
            AddCondition("a.CreatedAt < @to", "@to", ToDbDate(to.Date.AddDays(1)));
        }

        var where = conditions.Count == 0 ? string.Empty : $" WHERE {string.Join(" AND ", conditions)}";
        return Query($"{SelectSql}{where} ORDER BY a.CreatedAt DESC, a.Id DESC", parameters.ToArray());
    }

    /// <summary>Реєструє звернення: присвоює номер і створює перший запис журналу.</summary>
    public void Add(Appeal appeal, HistoryRecord record)
    {
        using var connection = Database.OpenConnection();
        using var transaction = connection.BeginTransaction();

        appeal.Number = GetNextNumber(connection, appeal.CreatedAt.Year);
        appeal.Id = Insert(
            connection,
            """
            INSERT INTO Appeals (Number, AccessCode, Type, Status, StoreId, CategoryId, CustomerName,
                                 Phone, Email, Text, CreatedAt, ReviewStartedAt, Deadline)
            VALUES (@number, @accessCode, @type, @status, @storeId, @categoryId, @customerName,
                    @phone, @email, @text, @createdAt, @reviewStartedAt, @deadline)
            """,
            ("@number", appeal.Number),
            ("@accessCode", appeal.AccessCode),
            ("@type", (int)appeal.Type),
            ("@status", (int)appeal.Status),
            ("@storeId", appeal.StoreId),
            ("@categoryId", appeal.CategoryId),
            ("@customerName", appeal.CustomerName),
            ("@phone", appeal.Phone),
            ("@email", appeal.Email),
            ("@text", appeal.Text),
            ("@createdAt", ToDbDate(appeal.CreatedAt)),
            ("@reviewStartedAt", ToDbDate(appeal.ReviewStartedAt)),
            ("@deadline", ToDbDate(appeal.Deadline)));
        InsertHistory(connection, appeal, record);

        transaction.Commit();
    }

    /// <summary>Зберігає новий стан звернення та запис журналу про цю зміну.</summary>
    public void Update(Appeal appeal, HistoryRecord record)
    {
        using var connection = Database.OpenConnection();
        using var transaction = connection.BeginTransaction();

        using (var command = CreateCommand(
            connection,
            """
            UPDATE Appeals
            SET Status = @status, ReviewStartedAt = @reviewStartedAt, Deadline = @deadline,
                ResponseText = @responseText, RespondedAt = @respondedAt
            WHERE Id = @id
            """,
            ("@status", (int)appeal.Status),
            ("@reviewStartedAt", ToDbDate(appeal.ReviewStartedAt)),
            ("@deadline", ToDbDate(appeal.Deadline)),
            ("@responseText", appeal.ResponseText),
            ("@respondedAt", appeal.RespondedAt is { } date ? ToDbDate(date) : null),
            ("@id", appeal.Id)))
        {
            command.ExecuteNonQuery();
        }

        InsertHistory(connection, appeal, record);
        transaction.Commit();
    }

    protected override Appeal Map(SqliteDataReader reader) => new()
    {
        Id = ReadInt(reader, "Id"),
        Number = ReadString(reader, "Number"),
        AccessCode = ReadString(reader, "AccessCode"),
        Type = (AppealType)ReadInt(reader, "Type"),
        Status = (AppealStatus)ReadInt(reader, "Status"),
        StoreId = ReadInt(reader, "StoreId"),
        StoreName = ReadString(reader, "StoreName"),
        CategoryId = ReadInt(reader, "CategoryId"),
        CategoryName = ReadString(reader, "CategoryName"),
        CustomerName = ReadString(reader, "CustomerName"),
        Phone = ReadString(reader, "Phone"),
        Email = ReadString(reader, "Email"),
        Text = ReadString(reader, "Text"),
        CreatedAt = ReadDate(reader, "CreatedAt"),
        ReviewStartedAt = ReadDate(reader, "ReviewStartedAt"),
        Deadline = ReadDate(reader, "Deadline"),
        ResponseText = ReadNullableString(reader, "ResponseText"),
        RespondedAt = ReadNullableString(reader, "RespondedAt") is null ? null : ReadDate(reader, "RespondedAt")
    };

    private static void InsertHistory(SqliteConnection connection, Appeal appeal, HistoryRecord record)
    {
        record.AppealId = appeal.Id;
        record.Id = Insert(
            connection,
            """
            INSERT INTO AppealHistory (AppealId, EmployeeId, ChangedAt, Status, Comment)
            VALUES (@appealId, @employeeId, @changedAt, @status, @comment)
            """,
            ("@appealId", record.AppealId),
            ("@employeeId", record.EmployeeId),
            ("@changedAt", ToDbDate(record.ChangedAt)),
            ("@status", (int)record.Status),
            ("@comment", record.Comment));
    }

    /// <summary>Повертає наступний номер у межах року, наприклад 2026-00016 після 2026-00015.</summary>
    private static string GetNextNumber(SqliteConnection connection, int year)
    {
        using var command = CreateCommand(
            connection,
            "SELECT MAX(CAST(SUBSTR(Number, 6) AS INTEGER)) FROM Appeals WHERE SUBSTR(Number, 1, 4) = @year",
            ("@year", year.ToString(CultureInfo.InvariantCulture)));
        var last = command.ExecuteScalar();
        var next = last is null or DBNull ? 1 : Convert.ToInt32(last, CultureInfo.InvariantCulture) + 1;
        return $"{year}-{next:D5}";
    }
}

/// <summary>Читання журналу змін звернень.</summary>
public class HistoryRepository : RepositoryBase<HistoryRecord>
{
    public HistoryRepository(Database database) : base(database)
    {
    }

    protected override string Alias => "h";

    protected override string SelectSql =>
        """
        SELECT h.Id, h.AppealId, h.EmployeeId, h.ChangedAt, h.Status, h.Comment,
               e.Name AS EmployeeName
        FROM AppealHistory h
        LEFT JOIN Employees e ON e.Id = h.EmployeeId
        """;

    public List<HistoryRecord> GetByAppeal(int appealId) =>
        Query($"{SelectSql} WHERE h.AppealId = @appealId ORDER BY h.Id", ("@appealId", appealId));

    protected override HistoryRecord Map(SqliteDataReader reader) => new()
    {
        Id = ReadInt(reader, "Id"),
        AppealId = ReadInt(reader, "AppealId"),
        EmployeeId = ReadNullableInt(reader, "EmployeeId"),
        EmployeeName = ReadNullableString(reader, "EmployeeName"),
        ChangedAt = ReadDate(reader, "ChangedAt"),
        Status = (AppealStatus)ReadInt(reader, "Status"),
        Comment = ReadString(reader, "Comment")
    };
}
