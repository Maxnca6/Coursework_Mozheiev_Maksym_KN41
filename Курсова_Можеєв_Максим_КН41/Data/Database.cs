using Microsoft.Data.Sqlite;

namespace ComplaintBook.Data;

/// <summary>Відкриває з'єднання з файлом бази даних і створює її структуру.</summary>
public class Database
{
    private const string Schema = """
        CREATE TABLE IF NOT EXISTS Stores (
            Id        INTEGER PRIMARY KEY AUTOINCREMENT,
            Name      TEXT    NOT NULL UNIQUE,
            City      TEXT    NOT NULL,
            Address   TEXT    NOT NULL,
            Phone     TEXT    NOT NULL,
            IsActive  INTEGER NOT NULL DEFAULT 1
        );

        CREATE TABLE IF NOT EXISTS Categories (
            Id        INTEGER PRIMARY KEY AUTOINCREMENT,
            Name      TEXT    NOT NULL UNIQUE,
            IsActive  INTEGER NOT NULL DEFAULT 1
        );

        CREATE TABLE IF NOT EXISTS Employees (
            Id           INTEGER PRIMARY KEY AUTOINCREMENT,
            Name         TEXT    NOT NULL,
            Login        TEXT    NOT NULL UNIQUE,
            PasswordHash TEXT    NOT NULL,
            Role         INTEGER NOT NULL CHECK (Role IN (1, 2)),
            StoreId      INTEGER NULL REFERENCES Stores (Id),
            IsActive     INTEGER NOT NULL DEFAULT 1
        );

        CREATE TABLE IF NOT EXISTS Appeals (
            Id              INTEGER PRIMARY KEY AUTOINCREMENT,
            Number          TEXT    NOT NULL UNIQUE,
            AccessCode      TEXT    NOT NULL,
            Type            INTEGER NOT NULL CHECK (Type BETWEEN 1 AND 3),
            Status          INTEGER NOT NULL CHECK (Status BETWEEN 1 AND 5),
            StoreId         INTEGER NOT NULL REFERENCES Stores (Id),
            CategoryId      INTEGER NOT NULL REFERENCES Categories (Id),
            CustomerName    TEXT    NOT NULL,
            Phone           TEXT    NOT NULL,
            Email           TEXT    NOT NULL,
            Text            TEXT    NOT NULL,
            CreatedAt       TEXT    NOT NULL,
            ReviewStartedAt TEXT    NOT NULL,
            Deadline        TEXT    NOT NULL,
            ResponseText    TEXT    NULL,
            RespondedAt     TEXT    NULL
        );

        CREATE TABLE IF NOT EXISTS AppealHistory (
            Id         INTEGER PRIMARY KEY AUTOINCREMENT,
            AppealId   INTEGER NOT NULL REFERENCES Appeals (Id) ON DELETE CASCADE,
            EmployeeId INTEGER NULL REFERENCES Employees (Id),
            ChangedAt  TEXT    NOT NULL,
            Status     INTEGER NOT NULL,
            Comment    TEXT    NOT NULL
        );

        CREATE INDEX IF NOT EXISTS IX_Appeals_StoreId_Status ON Appeals (StoreId, Status);
        CREATE INDEX IF NOT EXISTS IX_AppealHistory_AppealId ON AppealHistory (AppealId);
        """;

    private readonly string _connectionString;

    public Database(string filePath)
    {
        _connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = filePath,
            ForeignKeys = true
        }.ToString();
    }

    /// <summary>Повертає відкрите з'єднання. Закрити його має той, хто викликав метод.</summary>
    public SqliteConnection OpenConnection()
    {
        var connection = new SqliteConnection(_connectionString);
        connection.Open();
        return connection;
    }

    /// <summary>Створює таблиці, якщо їх ще немає.</summary>
    public void EnsureCreated()
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = Schema;
        command.ExecuteNonQuery();
    }
}
