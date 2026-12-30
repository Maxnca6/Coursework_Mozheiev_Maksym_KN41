using ComplaintBook.Models;
using ComplaintBook.Services;

namespace ComplaintBook.Data;

/// <summary>
/// Наповнює порожню базу навчальними даними: довідники, облікові записи та
/// вигадані звернення. Дати рахуються від поточного дня, щоб приклади не застарівали.
/// </summary>
public class DemoDataSeeder
{
    private readonly StoreRepository _stores;
    private readonly CategoryRepository _categories;
    private readonly EmployeeRepository _employees;
    private readonly AppealRepository _appeals;
    private readonly HistoryRepository _history;

    public DemoDataSeeder(
        StoreRepository stores,
        CategoryRepository categories,
        EmployeeRepository employees,
        AppealRepository appeals,
        HistoryRepository history)
    {
        _stores = stores;
        _categories = categories;
        _employees = employees;
        _appeals = appeals;
        _history = history;
    }

    public void SeedIfEmpty()
    {
        if (_employees.GetAll().Count > 0)
        {
            return;
        }

        Store[] stores =
        [
            new() { Name = "Магазин №1", City = "Київ", Address = "вул. Хрещатик, 1", Phone = "+380440000001" },
            new() { Name = "Магазин №2", City = "Київ", Address = "просп. Голосіївський, 2", Phone = "+380440000002" },
            new() { Name = "Магазин №3", City = "Київ", Address = "вул. Васильківська, 3", Phone = "+380440000003" }
        ];
        string[] categoryNames =
        [
            "Якість товару", "Обслуговування", "Ціни та акції", "Асортимент", "Чистота та порядок", "Черги та каси"
        ];
        var categories = categoryNames.Select(name => new Category { Name = name }).ToArray();

        Array.ForEach(stores, _stores.Save);
        Array.ForEach(categories, _categories.Save);

        var administrator = AddEmployee("Адміністратор мережі", "admin", "Admin2026", EmployeeRole.Administrator, null);
        var managers = new[]
        {
            AddEmployee("Керівник магазину №1", "manager1", "Manager2026", EmployeeRole.Manager, stores[0].Id),
            AddEmployee("Керівник магазину №2", "manager2", "Manager2026", EmployeeRole.Manager, stores[1].Id),
            AddEmployee("Керівник магазину №3", "manager3", "Manager2026", EmployeeRole.Manager, stores[2].Id)
        };

        AddAppeals(stores, categories, managers, administrator);
    }

    private Employee AddEmployee(string name, string login, string password, EmployeeRole role, int? storeId)
    {
        var employee = new Employee
        {
            Name = name,
            Login = login,
            PasswordHash = PasswordHasher.Hash(password),
            Role = role,
            StoreId = storeId
        };
        _employees.Save(employee);
        return employee;
    }

    private void AddAppeals(Store[] stores, Category[] categories, Employee[] managers, Employee administrator)
    {
        DemoAppeal[] samples =
        [
            new(40, 0, 0, AppealType.Complaint, "Коваленко Олена", "Придбала йогурт, а вдома побачила, що строк придатності минув два дні тому.",
                AppealStatus.Closed, 4, "Вибачте за цю ситуацію. Товар знято з продажу, кошти можна повернути на касі за чеком."),
            new(36, 1, 5, AppealType.Complaint, "Бондар Андрій", "Увечері працює лише одна каса з шести, у черзі стояв двадцять п'ять хвилин.",
                AppealStatus.Closed, 9, "З 17:00 до 20:00 тепер працюють щонайменше чотири каси. Дякуємо за сигнал."),
            new(31, 0, 1, AppealType.Gratitude, "Шевчук Марія", "Дякую касирці за допомогу: наздогнала мене на виході й повернула забутий гаманець.",
                AppealStatus.Closed, 1, "Дякуємо за теплі слова! Подяку передано працівниці."),
            new(27, 2, 2, AppealType.Complaint, "Ткаченко Ігор", "Ціна на полиці 54 гривні, а на касі пробили 69. Різницю повернути відмовилися.",
                AppealStatus.Answered, 6, "Цінник виправлено. Різницю буде повернено за чеком у будь-який день, підійдіть до адміністратора."),
            new(24, 1, 3, AppealType.Suggestion, "Мельник Софія", "Додайте, будь ласка, більше безлактозних продуктів: зараз є лише один вид молока.",
                AppealStatus.Answered, 11, "Пропозицію враховано: замовлено безлактозні сир, йогурт і вершки."),
            new(20, 2, 4, AppealType.Complaint, "Кравчук Петро", "Біля входу кілька днів не прибирають розлиту воду, легко послизнутися.",
                AppealStatus.InProgress, null, null),
            new(17, 0, 2, AppealType.Complaint, "Поліщук Ірина", "Акційна знижка за карткою покупця не спрацювала, хоча термін акції ще не минув.",
                AppealStatus.New, null, null),
            new(12, 0, 3, AppealType.Suggestion, "Савченко Дмитро", "Поставте автомат для приймання пластикових пляшок, у сусідніх районах такі вже є.",
                AppealStatus.InProgress, null, null),
            new(9, 1, 0, AppealType.Complaint, "Лисенко Наталія", "Купила запаковані яблука, половина з них усередині виявилася зіпсованою.",
                AppealStatus.InProgress, null, null),
            new(7, 1, 1, AppealType.Complaint, "Гончар Віктор", "Охоронець грубо розмовляв і безпідставно вимагав показати вміст рюкзака.",
                AppealStatus.Answered, 3, "Проведено розмову з охоронною компанією, працівника замінено. Просимо вибачення."),
            new(5, 2, 1, AppealType.Gratitude, "Романюк Оксана", "Дуже привітні працівники відділу випічки, завжди підкажуть, що свіже.",
                AppealStatus.New, null, null),
            new(3, 2, 0, AppealType.Complaint, "Петренко Юрій", "Заморожена риба вкрита товстим шаром льоду, після розморожування лишилася половина ваги.",
                AppealStatus.New, null, null),
            new(2, 0, 5, AppealType.Suggestion, "Іваненко Аліна", "Встановіть каси самообслуговування: з кількома товарами не хочеться стояти в загальній черзі.",
                AppealStatus.New, null, null),
            new(1, 1, 4, AppealType.Complaint, "Марченко Олег", "У залі брудні кошики для покупок, на дні залишки овочів і липкі плями.",
                AppealStatus.New, null, null)
        ];

        for (var i = 0; i < samples.Length; i++)
        {
            var sample = samples[i];
            AddAppeal(sample, stores[sample.Store].Id, categories[sample.Category].Id, managers[sample.Store], i + 1);
        }

        // Один приклад дії адміністратора: він може працювати зі зверненнями будь-якого магазину.
        var extended = _appeals.Find(new AppealFilter { StoreId = stores[1].Id, Status = AppealStatus.InProgress }).First();
        CreateService(DateTime.Now.AddDays(-1))
            .ExtendDeadline(extended.Id, "Потрібен висновок постачальника щодо партії товару.", administrator);
    }

    /// <summary>Проводить звернення тим самим шляхом, що й справжнє, але з датами в минулому.</summary>
    private void AddAppeal(DemoAppeal sample, int storeId, int categoryId, Employee manager, int order)
    {
        var createdAt = DateTime.Today.AddDays(-sample.DaysAgo).AddHours(9 + (order % 9)).AddMinutes(order * 4);
        var appeal = CreateService(createdAt).Register(new AppealDraft
        {
            Type = sample.Type,
            StoreId = storeId,
            CategoryId = categoryId,
            CustomerName = sample.Customer,
            Phone = $"+3805000000{order:D2}",
            Email = order % 2 == 0 ? $"customer{order}@example.com" : string.Empty,
            Text = sample.Text,
            HasConsent = true
        });

        if (sample.Status == AppealStatus.New)
        {
            return;
        }

        CreateService(createdAt.AddHours(5)).TakeToWork(appeal.Id, manager);
        if (sample.AnswerAfterDays is { } days)
        {
            CreateService(createdAt.AddDays(days)).Answer(appeal.Id, sample.Answer!, manager);
        }

        if (sample.Status == AppealStatus.Closed)
        {
            CreateService(createdAt.AddDays(sample.AnswerAfterDays!.Value + 1)).ConfirmByCustomer(appeal.Id);
        }
    }

    private AppealService CreateService(DateTime moment) => new(_appeals, _history, () => moment);

    private record DemoAppeal(
        int DaysAgo,
        int Store,
        int Category,
        AppealType Type,
        string Customer,
        string Text,
        AppealStatus Status,
        int? AnswerAfterDays,
        string? Answer);
}
