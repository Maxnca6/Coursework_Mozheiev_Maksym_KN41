namespace ComplaintBook.Models;

/// <summary>Вид звернення покупця.</summary>
public enum AppealType
{
    Complaint = 1,
    Suggestion = 2,
    Gratitude = 3
}

/// <summary>Стан звернення в процесі розгляду.</summary>
public enum AppealStatus
{
    New = 1,
    InProgress = 2,
    Answered = 3,
    Closed = 4,
    Rejected = 5
}

/// <summary>Роль працівника, яка визначає його права в системі.</summary>
public enum EmployeeRole
{
    Manager = 1,
    Administrator = 2
}

/// <summary>Українські назви значень перелічень для інтерфейсу та звітів.</summary>
public static class EnumText
{
    public static string Describe(object? value) => value switch
    {
        AppealType.Complaint => "Скарга",
        AppealType.Suggestion => "Пропозиція",
        AppealType.Gratitude => "Подяка",
        AppealStatus.New => "Нове",
        AppealStatus.InProgress => "В роботі",
        AppealStatus.Answered => "Надано відповідь",
        AppealStatus.Closed => "Закрито",
        AppealStatus.Rejected => "Відхилено",
        EmployeeRole.Manager => "Керівник магазину",
        EmployeeRole.Administrator => "Адміністратор мережі",
        _ => string.Empty
    };
}
