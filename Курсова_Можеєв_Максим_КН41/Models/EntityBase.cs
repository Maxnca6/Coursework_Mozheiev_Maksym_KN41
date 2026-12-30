namespace ComplaintBook.Models;

/// <summary>Базовий клас для всіх сутностей, що зберігаються в базі даних.</summary>
public abstract class EntityBase
{
    /// <summary>Первинний ключ. Нуль означає, що запис ще не збережено.</summary>
    public int Id { get; set; }

    public bool IsNew => Id == 0;
}

/// <summary>Базовий клас для записів довідників: їх не видаляють, а вимикають.</summary>
public abstract class DirectoryEntity : EntityBase
{
    public string Name { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public override string ToString() => Name;
}
