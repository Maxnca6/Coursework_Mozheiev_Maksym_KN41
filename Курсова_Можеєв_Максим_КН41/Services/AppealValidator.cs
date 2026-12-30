using ComplaintBook.Models;

namespace ComplaintBook.Services;

/// <summary>Перевіряє заповнену форму звернення.</summary>
public static class AppealValidator
{
    public const int MinTextLength = 20;
    public const int MaxTextLength = 2000;
    public const int MaxNameLength = 100;

    /// <summary>
    /// Повертає словник «назва поля, повідомлення». Порожній словник означає,
    /// що звернення можна реєструвати.
    /// </summary>
    public static Dictionary<string, string> Validate(AppealDraft draft)
    {
        var errors = new Dictionary<string, string>();

        if (draft.StoreId is null)
        {
            errors[nameof(draft.StoreId)] = "Виберіть магазин.";
        }

        if (draft.CategoryId is null)
        {
            errors[nameof(draft.CategoryId)] = "Виберіть категорію.";
        }

        ValidateName(draft, errors);
        ValidateContacts(draft, errors);
        ValidateText(draft, errors);

        if (!draft.HasConsent)
        {
            errors[nameof(draft.HasConsent)] = "Без згоди на обробку персональних даних зареєструвати звернення не можна.";
        }

        return errors;
    }

    private static void ValidateName(AppealDraft draft, Dictionary<string, string> errors)
    {
        var name = draft.CustomerName.Trim();
        if (name.Length < 2)
        {
            errors[nameof(draft.CustomerName)] = "Вкажіть прізвище та ім'я.";
        }
        else if (name.Length > MaxNameLength)
        {
            errors[nameof(draft.CustomerName)] = $"Не більше {MaxNameLength} символів.";
        }
        else if (name.Any(char.IsDigit))
        {
            errors[nameof(draft.CustomerName)] = "Ім'я не може містити цифр.";
        }
    }

    private static void ValidateContacts(AppealDraft draft, Dictionary<string, string> errors)
    {
        var phone = draft.Phone.Trim();
        var email = draft.Email.Trim();

        if (phone.Length > 0 && !ContactRules.TryNormalizePhone(phone, out _))
        {
            errors[nameof(draft.Phone)] = "Номер має бути у форматі +380XXXXXXXXX або 0XXXXXXXXX.";
        }

        if (email.Length > 0 && !ContactRules.IsEmail(email))
        {
            errors[nameof(draft.Email)] = "Адреса має бути у форматі name@example.com.";
        }

        // На подяку відповідь не обов'язкова, тому контакти для неї необов'язкові.
        if (phone.Length == 0 && email.Length == 0 && draft.Type != AppealType.Gratitude)
        {
            errors[nameof(draft.Phone)] = "Вкажіть телефон або електронну пошту для відповіді.";
        }
    }

    private static void ValidateText(AppealDraft draft, Dictionary<string, string> errors)
    {
        var length = draft.Text.Trim().Length;
        if (length < MinTextLength)
        {
            errors[nameof(draft.Text)] = $"Опишіть ситуацію докладніше: щонайменше {MinTextLength} символів.";
        }
        else if (length > MaxTextLength)
        {
            errors[nameof(draft.Text)] = $"Текст задовгий: не більше {MaxTextLength} символів.";
        }
    }
}
