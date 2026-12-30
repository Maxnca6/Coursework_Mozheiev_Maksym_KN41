namespace ComplaintBook.Models;

/// <summary>Рядок діаграми: назва показника, кількість і частка у відсотках.</summary>
public record NamedCount(string Name, int Count, double Percent);

/// <summary>Зведені показники за вибраний період.</summary>
public class StatisticsReport
{
    public int Total { get; init; }

    public int Pending { get; init; }

    public int Overdue { get; init; }

    /// <summary>Середня кількість днів від початку розгляду до відповіді.</summary>
    public double? AverageResponseDays { get; init; }

    /// <summary>Частка відповідей, наданих у межах строку, у відсотках.</summary>
    public double? OnTimePercent { get; init; }

    public IReadOnlyList<NamedCount> ByType { get; init; } = [];

    public IReadOnlyList<NamedCount> ByStatus { get; init; } = [];

    public IReadOnlyList<NamedCount> ByStore { get; init; } = [];

    public IReadOnlyList<NamedCount> ByCategory { get; init; } = [];
}
