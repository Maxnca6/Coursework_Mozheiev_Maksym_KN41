using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Threading;
using ComplaintBook.Data;
using ComplaintBook.Services;
using ComplaintBook.ViewModels;

namespace ComplaintBook;

/// <summary>Точка входу: готує базу даних, створює об'єкти та відкриває головне вікно.</summary>
public partial class App : Application
{
    private const string DatabaseFileName = "complaints.db";
    private const string LogFileName = "errors.log";

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException += OnUnhandledException;
        UseUkrainianCulture();

        var database = new Database(Path.Combine(AppContext.BaseDirectory, DatabaseFileName));
        database.EnsureCreated();

        var stores = new StoreRepository(database);
        var categories = new CategoryRepository(database);
        var employees = new EmployeeRepository(database);
        var appeals = new AppealRepository(database);
        var history = new HistoryRepository(database);
        new DemoDataSeeder(stores, categories, employees, appeals, history).SeedIfEmpty();

        var viewModel = new MainViewModel(
            new AuthService(employees),
            new AppealService(appeals, history),
            new DirectoryService(stores, categories, employees),
            new DialogService());
        MainWindow = new MainWindow { DataContext = viewModel };
        MainWindow.Show();
    }

    /// <summary>Дати й числа виглядають однаково за будь-яких налаштувань Windows.</summary>
    private static void UseUkrainianCulture()
    {
        var culture = CultureInfo.GetCultureInfo("uk-UA");
        CultureInfo.DefaultThreadCurrentCulture = culture;
        CultureInfo.CurrentCulture = culture;
        FrameworkElement.LanguageProperty.OverrideMetadata(
            typeof(FrameworkElement),
            new FrameworkPropertyMetadata(XmlLanguage.GetLanguage(culture.IetfLanguageTag)));
    }

    /// <summary>Неочікувана помилка записується у файл, а програма продовжує роботу.</summary>
    private void OnUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        var logPath = Path.Combine(AppContext.BaseDirectory, LogFileName);
        File.AppendAllText(logPath, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {e.Exception}{Environment.NewLine}");
        new DialogService().ShowError($"Сталася неочікувана помилка. Подробиці записано у файл {LogFileName}.");
        e.Handled = true;
    }
}
