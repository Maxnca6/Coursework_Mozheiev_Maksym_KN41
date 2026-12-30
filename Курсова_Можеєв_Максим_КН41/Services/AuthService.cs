using ComplaintBook.Data;
using ComplaintBook.Models;

namespace ComplaintBook.Services;

/// <summary>Вхід працівників. Після кількох невдалих спроб логін тимчасово блокується.</summary>
public class AuthService
{
    private const int MaxFailedAttempts = 5;
    private const string WrongCredentialsMessage = "Неправильний логін або пароль.";

    private static readonly TimeSpan LockDuration = TimeSpan.FromMinutes(1);

    private readonly EmployeeRepository _employees;
    private readonly Func<DateTime> _clock;
    private readonly Dictionary<string, (int Count, DateTime LastAttempt)> _failures =
        new(StringComparer.OrdinalIgnoreCase);

    public AuthService(EmployeeRepository employees, Func<DateTime>? clock = null)
    {
        _employees = employees;
        _clock = clock ?? (() => DateTime.Now);
    }

    /// <summary>Повідомляє про вхід або вихід працівника.</summary>
    public event EventHandler? CurrentEmployeeChanged;

    /// <summary>Працівник, який увійшов у систему, або null для покупця.</summary>
    public Employee? CurrentEmployee { get; private set; }

    public Employee Login(string login, string password)
    {
        login = login.Trim();
        if (login.Length == 0 || password.Length == 0)
        {
            throw new BusinessRuleException("Введіть логін і пароль.");
        }

        EnsureNotLocked(login);

        var employee = _employees.GetByLogin(login);
        if (employee is null || !employee.IsActive || !PasswordHasher.Verify(password, employee.PasswordHash))
        {
            RegisterFailure(login);
            throw new BusinessRuleException(WrongCredentialsMessage);
        }

        _failures.Remove(login);
        SetCurrentEmployee(employee);
        return employee;
    }

    public void Logout() => SetCurrentEmployee(null);

    private void SetCurrentEmployee(Employee? employee)
    {
        CurrentEmployee = employee;
        CurrentEmployeeChanged?.Invoke(this, EventArgs.Empty);
    }

    private void EnsureNotLocked(string login)
    {
        if (!_failures.TryGetValue(login, out var failure) || failure.Count < MaxFailedAttempts)
        {
            return;
        }

        var remaining = failure.LastAttempt + LockDuration - _clock();
        if (remaining > TimeSpan.Zero)
        {
            throw new BusinessRuleException(
                $"Забагато невдалих спроб. Повторіть через {Math.Ceiling(remaining.TotalSeconds)} с.");
        }

        _failures.Remove(login);
    }

    private void RegisterFailure(string login)
    {
        var count = _failures.TryGetValue(login, out var failure) ? failure.Count : 0;
        _failures[login] = (count + 1, _clock());
    }
}
