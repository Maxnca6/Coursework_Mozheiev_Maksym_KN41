using ComplaintBook.Models;

namespace ComplaintBook.Services;

/// <summary>Обчислює показники роботи зі зверненнями.</summary>
public static class StatisticsService
{
    public static StatisticsReport Build(IReadOnlyCollection<Appeal> appeals, DateTime now)
    {
        var answered = appeals.Where(appeal => appeal.RespondedAt is not null).ToList();

        return new StatisticsReport
        {
            Total = appeals.Count,
            Pending = appeals.Count(appeal => appeal.IsPending),
            Overdue = appeals.Count(appeal => appeal.IsOverdueAt(now)),
            AverageResponseDays = answered.Count == 0
                ? null
                : answered.Average(GetResponseDays),
            OnTimePercent = answered.Count == 0
                ? null
                : 100.0 * answered.Count(appeal => appeal.RespondedAt <= appeal.Deadline) / answered.Count,
            ByType = Group(appeals, appeal => EnumText.Describe(appeal.Type)),
            ByStatus = Group(appeals, appeal => EnumText.Describe(appeal.Status)),
            ByStore = Group(appeals, appeal => appeal.StoreName),
            ByCategory = Group(appeals, appeal => appeal.CategoryName)
        };
    }

    private static double GetResponseDays(Appeal appeal) =>
        (appeal.RespondedAt!.Value - appeal.ReviewStartedAt).TotalDays;

    private static List<NamedCount> Group(IReadOnlyCollection<Appeal> appeals, Func<Appeal, string> key) =>
        appeals.GroupBy(key)
            .Select(group => new NamedCount(group.Key, group.Count(), 100.0 * group.Count() / appeals.Count))
            .OrderByDescending(item => item.Count)
            .ThenBy(item => item.Name, StringComparer.CurrentCulture)
            .ToList();
}
