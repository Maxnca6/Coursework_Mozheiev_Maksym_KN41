using System.Security.Cryptography;
using ComplaintBook.Data;
using ComplaintBook.Models;

namespace ComplaintBook.Services;

/// <summary>Головні операції зі зверненнями: реєстрація, перевірка стану та розгляд.</summary>
public class AppealService
{
    public const int MinCommentLength = 10;

    private readonly AppealRepository _appeals;
    private readonly HistoryRepository _history;
    private readonly Func<DateTime> _clock;

    public AppealService(AppealRepository appeals, HistoryRepository history, Func<DateTime>? clock = null)
    {
        _appeals = appeals;
        _history = history;
        _clock = clock ?? (() => DateTime.Now);
    }

    /// <summary>Реєструє звернення покупця. Форму потрібно спершу перевірити.</summary>
    public Appeal Register(AppealDraft draft)
    {
        var errors = AppealValidator.Validate(draft);
        if (errors.Count > 0)
        {
            throw new BusinessRuleException(string.Join(Environment.NewLine, errors.Values));
        }

        ContactRules.TryNormalizePhone(draft.Phone, out var phone);
        var now = _clock();
        var appeal = new Appeal
        {
            AccessCode = RandomNumberGenerator.GetInt32(100_000, 1_000_000).ToString(),
            Type = draft.Type,
            StoreId = draft.StoreId!.Value,
            CategoryId = draft.CategoryId!.Value,
            CustomerName = draft.CustomerName.Trim(),
            Phone = phone,
            Email = draft.Email.Trim(),
            Text = draft.Text.Trim(),
            CreatedAt = now,
            ReviewStartedAt = now,
            Deadline = DeadlinePolicy.GetInitialDeadline(now)
        };

        _appeals.Add(appeal, CreateRecord(appeal, null, "Звернення зареєстровано."));
        return appeal;
    }

    /// <summary>Знаходить звернення для покупця за номером і кодом доступу.</summary>
    public Appeal Track(string number, string accessCode)
    {
        var appeal = _appeals.GetByNumber(number.Trim());

        // Однакове повідомлення не підказує, чи існує звернення з таким номером.
        if (appeal is null || appeal.AccessCode != accessCode.Trim())
        {
            throw new BusinessRuleException("Звернення з таким номером і кодом не знайдено.");
        }

        return appeal;
    }

    public List<HistoryRecord> GetHistory(int appealId) => _history.GetByAppeal(appealId);

    /// <summary>Повертає звернення, доступні працівникові, за умовами відбору.</summary>
    public List<Appeal> Find(AppealFilter filter, Employee employee)
    {
        if (!employee.IsAdministrator)
        {
            // Нуль не збігається з жодним магазином: керівник без магазину не побачить нічого.
            filter.StoreId = employee.StoreId ?? 0;
        }

        var now = _clock();
        return _appeals.Find(filter)
            .Where(appeal => !filter.OnlyOverdue || appeal.IsOverdueAt(now))
            .Where(appeal => MatchesSearch(appeal, filter.SearchText.Trim()))
            .ToList();
    }

    public Appeal TakeToWork(int appealId, Employee employee) =>
        ChangeStatus(appealId, AppealStatus.InProgress, employee, "Звернення взято в роботу.");

    public Appeal Answer(int appealId, string response, Employee employee)
    {
        response = RequireText(response, "Текст відповіді");
        return ChangeStatus(appealId, AppealStatus.Answered, employee, $"Надано відповідь: {response}", appeal =>
        {
            appeal.ResponseText = response;
            appeal.RespondedAt = _clock();
        });
    }

    public Appeal Reject(int appealId, string reason, Employee employee)
    {
        reason = RequireText(reason, "Причина відхилення");
        return ChangeStatus(appealId, AppealStatus.Rejected, employee, $"Відхилено: {reason}", appeal =>
        {
            appeal.ResponseText = reason;
            appeal.RespondedAt = _clock();
        });
    }

    public Appeal Close(int appealId, Employee employee) =>
        ChangeStatus(appealId, AppealStatus.Closed, employee, "Звернення закрито.");

    /// <summary>Продовжує строк розгляду до наступної дозволеної межі.</summary>
    public Appeal ExtendDeadline(int appealId, string reason, Employee employee)
    {
        reason = RequireText(reason, "Причина продовження строку");
        var appeal = Load(appealId, employee);
        if (!appeal.IsPending)
        {
            throw new BusinessRuleException("Розгляд уже завершено, строк продовжити не можна.");
        }

        var next = DeadlinePolicy.GetNextDeadline(appeal.ReviewStartedAt, appeal.Deadline)
            ?? throw new BusinessRuleException("Досягнуто граничного строку розгляду: 45 днів.");
        appeal.Deadline = next;
        _appeals.Update(appeal, CreateRecord(appeal, employee, $"Строк продовжено до {next:dd.MM.yyyy}: {reason}"));
        return appeal;
    }

    /// <summary>Покупець погоджується з відповіддю, і звернення закривається.</summary>
    public Appeal ConfirmByCustomer(int appealId) =>
        ChangeStatus(appealId, AppealStatus.Closed, null, "Покупець підтвердив, що питання вирішено.");

    /// <summary>
    /// Покупець не згоден з відповіддю, і починається новий цикл розгляду.
    /// Попередня відповідь залишається в журналі змін.
    /// </summary>
    public Appeal ReopenByCustomer(int appealId, string comment)
    {
        comment = RequireText(comment, "Пояснення");
        return ChangeStatus(appealId, AppealStatus.InProgress, null, $"Повернено на розгляд: {comment}", appeal =>
        {
            appeal.ResponseText = null;
            appeal.RespondedAt = null;
            appeal.ReviewStartedAt = _clock();
            appeal.Deadline = DeadlinePolicy.GetInitialDeadline(appeal.ReviewStartedAt);
        });
    }

    /// <summary>
    /// Єдине місце, де змінюється стан звернення: перевіряє право доступу й
    /// допустимість переходу, застосовує зміни та записує їх у журнал.
    /// </summary>
    private Appeal ChangeStatus(
        int appealId, AppealStatus newStatus, Employee? employee, string comment, Action<Appeal>? applyChanges = null)
    {
        var appeal = Load(appealId, employee);
        AppealWorkflow.EnsureCanMove(appeal.Status, newStatus);

        appeal.Status = newStatus;
        applyChanges?.Invoke(appeal);
        _appeals.Update(appeal, CreateRecord(appeal, employee, comment));
        return appeal;
    }

    /// <summary>Читає актуальний стан із бази, щоб не працювати із застарілими даними екрана.</summary>
    private Appeal Load(int appealId, Employee? employee)
    {
        var appeal = _appeals.GetById(appealId)
            ?? throw new BusinessRuleException("Звернення не знайдено.");
        if (employee is not null && !employee.CanAccessStore(appeal.StoreId))
        {
            throw new BusinessRuleException("Немає доступу до звернень іншого магазину.");
        }

        return appeal;
    }

    private HistoryRecord CreateRecord(Appeal appeal, Employee? employee, string comment) => new()
    {
        EmployeeId = employee?.Id,
        ChangedAt = _clock(),
        Status = appeal.Status,
        Comment = comment
    };

    private static string RequireText(string text, string fieldName)
    {
        text = text.Trim();
        if (text.Length < MinCommentLength)
        {
            throw new BusinessRuleException($"{fieldName}: введіть щонайменше {MinCommentLength} символів.");
        }

        return text;
    }

    private static bool MatchesSearch(Appeal appeal, string search)
    {
        if (search.Length == 0)
        {
            return true;
        }

        string[] fields = [appeal.Number, appeal.CustomerName, appeal.Phone, appeal.Email, appeal.Text];
        return fields.Any(field => field.Contains(search, StringComparison.CurrentCultureIgnoreCase));
    }
}
