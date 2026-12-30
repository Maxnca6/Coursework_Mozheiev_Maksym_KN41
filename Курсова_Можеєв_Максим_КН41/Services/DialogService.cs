using System.Windows;
using Microsoft.Win32;

namespace ComplaintBook.Services;

/// <summary>Діалоги, потрібні сторінкам. Інтерфейс відокремлює логіку від вікон Windows.</summary>
public interface IDialogService
{
    void ShowInfo(string message);

    void ShowError(string message);

    bool Confirm(string message);

    /// <summary>Повертає вибраний шлях або null, якщо користувач скасував вибір.</summary>
    string? AskSavePath(string suggestedFileName);
}

/// <summary>Стандартні діалоги Windows.</summary>
public class DialogService : IDialogService
{
    private const string Caption = "Книга скарг та пропозицій";

    public void ShowInfo(string message) =>
        MessageBox.Show(message, Caption, MessageBoxButton.OK, MessageBoxImage.Information);

    public void ShowError(string message) =>
        MessageBox.Show(message, Caption, MessageBoxButton.OK, MessageBoxImage.Error);

    public bool Confirm(string message) =>
        MessageBox.Show(message, Caption, MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;

    public string? AskSavePath(string suggestedFileName)
    {
        var dialog = new SaveFileDialog
        {
            FileName = suggestedFileName,
            Filter = "Таблиця CSV (*.csv)|*.csv",
            DefaultExt = ".csv"
        };
        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }
}
