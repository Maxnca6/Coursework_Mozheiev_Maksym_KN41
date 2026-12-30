using System.Globalization;
using ComplaintBook.Models;
using Microsoft.Data.Sqlite;

namespace ComplaintBook.Data;

/// <summary>
/// Спільна логіка репозиторіїв: виконання запитів із параметрами та
/// перетворення рядків результату на об'єкти.
/// </summary>
/// <typeparam name="T">Сутність, яку зберігає репозиторій.</typeparam>
public abstract class RepositoryBase<T> where T : EntityBase
{
    private const string DateFormat = "yyyy-MM-dd HH:mm:ss";

    protected RepositoryBase(Database database)
    {
        Database = database;
    }

    protected Database Database { get; }

    /// <summary>Запит SELECT без умови WHERE, спільний для всіх вибірок сутності.</summary>
    protected abstract string SelectSql { get; }

    /// <summary>Псевдонім таблиці, для якої перевіряють Id у <see cref="GetById"/>.</summary>
    protected abstract string Alias { get; }

    /// <summary>Створює об'єкт із поточного рядка результату.</summary>
    protected abstract T Map(SqliteDataReader reader);

    public List<T> GetAll() => Query(SelectSql);

    public T? GetById(int id) =>
        Query($"{SelectSql} WHERE {Alias}.Id = @id", ("@id", id)).FirstOrDefault();

    protected List<T> Query(string sql, params (string Name, object? Value)[] parameters)
    {
        using var connection = Database.OpenConnection();
        using var command = CreateCommand(connection, sql, parameters);
        using var reader = command.ExecuteReader();

        var result = new List<T>();
        while (reader.Read())
        {
            result.Add(Map(reader));
        }

        return result;
    }

    protected void Execute(string sql, params (string Name, object? Value)[] parameters)
    {
        using var connection = Database.OpenConnection();
        using var command = CreateCommand(connection, sql, parameters);
        command.ExecuteNonQuery();
    }

    /// <summary>Виконує INSERT і повертає ключ нового запису.</summary>
    protected int Insert(string sql, params (string Name, object? Value)[] parameters)
    {
        using var connection = Database.OpenConnection();
        return Insert(connection, sql, parameters);
    }

    protected static int Insert(
        SqliteConnection connection, string sql, params (string Name, object? Value)[] parameters)
    {
        using var command = CreateCommand(connection, $"{sql}; SELECT last_insert_rowid();", parameters);
        return Convert.ToInt32(command.ExecuteScalar(), CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Готує команду. Значення передаються лише параметрами, тому введений
    /// користувачем текст не може змінити сам запит (захист від SQL-ін'єкцій).
    /// </summary>
    protected static SqliteCommand CreateCommand(
        SqliteConnection connection, string sql, params (string Name, object? Value)[] parameters)
    {
        var command = connection.CreateCommand();
        command.CommandText = sql;
        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value ?? DBNull.Value);
        }

        return command;
    }

    protected static string ToDbDate(DateTime value) =>
        value.ToString(DateFormat, CultureInfo.InvariantCulture);

    protected static DateTime ReadDate(SqliteDataReader reader, string column) =>
        DateTime.ParseExact(ReadString(reader, column), DateFormat, CultureInfo.InvariantCulture);

    protected static string ReadString(SqliteDataReader reader, string column) =>
        reader.GetString(reader.GetOrdinal(column));

    protected static string? ReadNullableString(SqliteDataReader reader, string column) =>
        reader.IsDBNull(reader.GetOrdinal(column)) ? null : ReadString(reader, column);

    protected static int ReadInt(SqliteDataReader reader, string column) =>
        reader.GetInt32(reader.GetOrdinal(column));

    protected static int? ReadNullableInt(SqliteDataReader reader, string column) =>
        reader.IsDBNull(reader.GetOrdinal(column)) ? null : ReadInt(reader, column);
}
