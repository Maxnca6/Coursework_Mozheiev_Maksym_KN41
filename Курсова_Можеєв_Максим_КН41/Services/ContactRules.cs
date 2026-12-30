using System.Text.RegularExpressions;

namespace ComplaintBook.Services;

/// <summary>Перевірка й уніфікація контактних даних.</summary>
public static class ContactRules
{
    private static readonly Regex PhonePattern = new(@"^(?:\+?38)?(0\d{9})$", RegexOptions.Compiled);

    private static readonly Regex EmailPattern =
        new(@"^[^@\s]+@[^@\s.]+(\.[^@\s.]+)+$", RegexOptions.Compiled);

    /// <summary>
    /// Зводить номер до вигляду +380XXXXXXXXX. Пробіли, дужки й дефіси ігнорує.
    /// </summary>
    /// <returns>false, якщо рядок не є українським номером телефону.</returns>
    public static bool TryNormalizePhone(string input, out string phone)
    {
        var compact = Regex.Replace(input, @"[\s\-()]", string.Empty);
        var match = PhonePattern.Match(compact);
        phone = match.Success ? $"+38{match.Groups[1].Value}" : string.Empty;
        return match.Success;
    }

    public static bool IsEmail(string input) => EmailPattern.IsMatch(input);
}
