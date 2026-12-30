namespace ComplaintBook.Models;

/// <summary>Звернення покупця: скарга, пропозиція або подяка.</summary>
public class Appeal : EntityBase
{
    /// <summary>Реєстраційний номер у форматі РІК-ПОРЯДКОВИЙ НОМЕР, наприклад 2026-00015.</summary>
    public string Number { get; set; } = string.Empty;

    /// <summary>Код, без якого сторонній не побачить звернення, навіть знаючи номер.</summary>
    public string AccessCode { get; set; } = string.Empty;

    public AppealType Type { get; set; }

    public AppealStatus Status { get; set; } = AppealStatus.New;

    public int StoreId { get; set; }

    public string StoreName { get; set; } = string.Empty;

    public int CategoryId { get; set; }

    public string CategoryName { get; set; } = string.Empty;

    public string CustomerName { get; set; } = string.Empty;

    public string Phone { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string Text { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    /// <summary>Початок поточного циклу розгляду. Від нього рахують граничний строк.</summary>
    public DateTime ReviewStartedAt { get; set; }

    public DateTime Deadline { get; set; }

    public string? ResponseText { get; set; }

    public DateTime? RespondedAt { get; set; }

    /// <summary>Звернення очікує на дію працівника.</summary>
    public bool IsPending => Status is AppealStatus.New or AppealStatus.InProgress;

    public bool IsOverdue => IsOverdueAt(DateTime.Now);

    public bool IsOverdueAt(DateTime moment) => IsPending && Deadline < moment;

    /// <summary>Назва рядка таблиці для програм екранного читання.</summary>
    public override string ToString() => $"{EnumText.Describe(Type)} {Number}";
}

/// <summary>Запис журналу змін: хто, коли і що зробив зі зверненням.</summary>
public class HistoryRecord : EntityBase
{
    public int AppealId { get; set; }

    /// <summary>Працівник, який виконав дію, або null, якщо дію виконав покупець.</summary>
    public int? EmployeeId { get; set; }

    public string? EmployeeName { get; set; }

    public DateTime ChangedAt { get; set; }

    public AppealStatus Status { get; set; }

    public string Comment { get; set; } = string.Empty;

    public string Author => EmployeeName ?? "Покупець";
}
