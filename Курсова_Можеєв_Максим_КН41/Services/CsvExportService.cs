using System.IO;
using System.Text;
using ComplaintBook.Models;

namespace ComplaintBook.Services;

/// <summary>Зберігає журнал звернень у файл CSV, який відкривається в Excel.</summary>
public static class CsvExportService
{
    private const char Separator = ';';

    private static readonly string[] Headers =
    [
        "Номер", "Дата", "Вид", "Стан", "Магазин", "Категорія", "Покупець",
        "Телефон", "Пошта", "Текст", "Строк", "Дата відповіді", "Відповідь"
    ];

    public static void Export(string filePath, IEnumerable<Appeal> appeals)
    {
        var lines = new List<string> { ToLine(Headers) };
        lines.AddRange(appeals.Select(appeal => ToLine(
        [
            appeal.Number,
            $"{appeal.CreatedAt:dd.MM.yyyy HH:mm}",
            EnumText.Describe(appeal.Type),
            EnumText.Describe(appeal.Status),
            appeal.StoreName,
            appeal.CategoryName,
            appeal.CustomerName,
            appeal.Phone,
            appeal.Email,
            appeal.Text,
            $"{appeal.Deadline:dd.MM.yyyy}",
            $"{appeal.RespondedAt:dd.MM.yyyy HH:mm}",
            appeal.ResponseText ?? string.Empty
        ])));

        // Мітка BOM потрібна, щоб Excel правильно показав українські літери.
        File.WriteAllLines(filePath, lines, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
    }

    private static string ToLine(IEnumerable<string> values) => string.Join(Separator, values.Select(Escape));

    private static string Escape(string value)
    {
        // Excel виконує текст, що починається з цих знаків, як формулу. Апостроф це вимикає.
        if (value.Length > 0 && "=+-@".Contains(value[0]))
        {
            value = $"'{value}";
        }

        return $"\"{value.Replace("\"", "\"\"")}\"";
    }
}
