namespace ComplaintBook.Services;

/// <summary>
/// Порушення правила предметної області. Текст винятку зрозумілий користувачеві,
/// тому його можна показати на екрані без змін.
/// </summary>
public class BusinessRuleException : Exception
{
    public BusinessRuleException(string message) : base(message)
    {
    }
}
