using System.Globalization;
using System.Windows;
using System.Windows.Data;
using ComplaintBook.Models;

namespace ComplaintBook.Views;

/// <summary>Базовий клас перетворювачів, які працюють лише в один бік: від даних до екрана.</summary>
public abstract class OneWayConverter : IValueConverter
{
    public abstract object Convert(object? value, Type targetType, object? parameter, CultureInfo culture);

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

/// <summary>Показує українську назву значення переліку.</summary>
public class EnumTextConverter : OneWayConverter
{
    public override object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        EnumText.Describe(value);
}

/// <summary>Приховує елемент, коли значення дорівнює true.</summary>
public class InverseBoolToVisibilityConverter : OneWayConverter
{
    public override object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is true ? Visibility.Collapsed : Visibility.Visible;
}

/// <summary>Приховує елемент без тексту.</summary>
public class TextToVisibilityConverter : OneWayConverter
{
    public override object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        string.IsNullOrEmpty(value as string) ? Visibility.Collapsed : Visibility.Visible;
}
