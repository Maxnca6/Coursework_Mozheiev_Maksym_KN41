namespace ComplaintBook.Models;

/// <summary>Дані форми, які покупець заповнює перед реєстрацією звернення.</summary>
public class AppealDraft
{
    public AppealType Type { get; set; } = AppealType.Complaint;

    public int? StoreId { get; set; }

    public int? CategoryId { get; set; }

    public string CustomerName { get; set; } = string.Empty;

    public string Phone { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string Text { get; set; } = string.Empty;

    /// <summary>Згода на обробку персональних даних.</summary>
    public bool HasConsent { get; set; }
}

/// <summary>Умови відбору звернень у журналі. Порожнє поле означає «без обмеження».</summary>
public class AppealFilter
{
    public string SearchText { get; set; } = string.Empty;

    public AppealType? Type { get; set; }

    public AppealStatus? Status { get; set; }

    public int? StoreId { get; set; }

    public DateTime? From { get; set; }

    public DateTime? To { get; set; }

    public bool OnlyOverdue { get; set; }
}
