using ComplaintBook.Models;

namespace ComplaintBook.Services;

/// <summary>Правила переходу звернення з одного стану в інший.</summary>
public static class AppealWorkflow
{
    private static readonly Dictionary<AppealStatus, AppealStatus[]> Transitions = new()
    {
        [AppealStatus.New] = [AppealStatus.InProgress, AppealStatus.Rejected],
        [AppealStatus.InProgress] = [AppealStatus.Answered, AppealStatus.Rejected],
        [AppealStatus.Answered] = [AppealStatus.Closed, AppealStatus.InProgress],
        [AppealStatus.Closed] = [],
        [AppealStatus.Rejected] = []
    };

    public static bool CanMove(AppealStatus from, AppealStatus to) => Transitions[from].Contains(to);

    public static void EnsureCanMove(AppealStatus from, AppealStatus to)
    {
        if (!CanMove(from, to))
        {
            throw new BusinessRuleException(
                $"Звернення у стані «{EnumText.Describe(from)}» не можна перевести у стан «{EnumText.Describe(to)}».");
        }
    }
}

/// <summary>
/// Строки розгляду за статтею 20 Закону України «Про звернення громадян»:
/// 15 днів, до одного місяця з додатковим вивченням і не більше 45 днів загалом.
/// </summary>
public static class DeadlinePolicy
{
    /// <summary>Дозволені строки в днях: основний і два продовження.</summary>
    private static readonly int[] AllowedDays = [15, 30, 45];

    public static DateTime GetInitialDeadline(DateTime reviewStartedAt) =>
        EndOfDay(reviewStartedAt, AllowedDays[0]);

    /// <summary>Повертає наступний дозволений строк або null, якщо продовжувати вже не можна.</summary>
    public static DateTime? GetNextDeadline(DateTime reviewStartedAt, DateTime currentDeadline)
    {
        foreach (var days in AllowedDays)
        {
            var candidate = EndOfDay(reviewStartedAt, days);
            if (candidate > currentDeadline)
            {
                return candidate;
            }
        }

        return null;
    }

    private static DateTime EndOfDay(DateTime start, int days) =>
        start.Date.AddDays(days + 1).AddSeconds(-1);
}
