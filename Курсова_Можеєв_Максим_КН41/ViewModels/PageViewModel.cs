using ComplaintBook.Services;

namespace ComplaintBook.ViewModels;

/// <summary>Базовий клас сторінки, яку показує головне вікно.</summary>
public abstract class PageViewModel : ObservableObject
{
    private string _errorMessage = string.Empty;

    public abstract string Title { get; }

    public abstract string Subtitle { get; }

    /// <summary>Повідомлення про помилку, яке сторінка показує під формою.</summary>
    public string ErrorMessage
    {
        get => _errorMessage;
        protected set => SetProperty(ref _errorMessage, value);
    }

    /// <summary>Викликається щоразу, коли сторінку відкривають. Тут оновлюють дані.</summary>
    public virtual void OnOpened()
    {
    }

    /// <summary>
    /// Виконує дію та показує порушення правил як повідомлення на сторінці.
    /// Інші винятки не перехоплює: їх обробляє застосунок.
    /// </summary>
    /// <returns>true, якщо дію виконано.</returns>
    protected bool TryRun(Action action)
    {
        ErrorMessage = string.Empty;
        try
        {
            action();
            return true;
        }
        catch (BusinessRuleException exception)
        {
            ErrorMessage = exception.Message;
            return false;
        }
    }
}

/// <summary>Значення списку вибору з підписом. Value = null означає «усі».</summary>
public record Option<T>(string Text, T? Value) where T : struct
{
    public override string ToString() => Text;
}
