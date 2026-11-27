using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using OnlineStore.Contracts.Orders;

namespace OnlineStore.Wpf.Infrastructure;

public static class Format
{
    private static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("ru-RU");

    public static string Money(decimal value) => value.ToString("N0", Culture) + " ₽";

    public static string DateTimeText(DateTime utc) => DateTime.SpecifyKind(utc, DateTimeKind.Utc).ToLocalTime().ToString("dd.MM.yyyy HH:mm", Culture);

    public static string Percent(decimal current, decimal previous)
    {
        if (previous == 0)
        {
            return current == 0 ? "без изменений" : "нет данных за прошлый период";
        }

        var change = (current - previous) / previous * 100;
        var sign = change > 0 ? "+" : string.Empty;
        return $"{sign}{change.ToString("N0", Culture)}%";
    }
}

public class MoneyConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value is decimal money ? Format.Money(money) : string.Empty;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotSupportedException();
}

public class DateTimeConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value is DateTime date ? Format.DateTimeText(date) : string.Empty;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotSupportedException();
}

public class StatusTitleConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value is string status ? OrderStatuses.Title(status) : string.Empty;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotSupportedException();
}

public class StatusBrushConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var key = (value as string) switch
        {
            OrderStatuses.New => "Accent",
            OrderStatuses.Processing => "TextSecondary",
            OrderStatuses.Shipped => "TextSecondary",
            OrderStatuses.Delivered => "Positive",
            OrderStatuses.Cancelled => "Negative",
            _ => "TextMuted"
        };
        return Application.Current.Resources[key] as Brush ?? Brushes.Gray;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotSupportedException();
}

public class StockBrushConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var quantity = value is int number ? number : 0;
        var key = quantity == 0 ? "Negative" : quantity <= 5 ? "Accent" : "Positive";
        return Application.Current.Resources[key] as Brush ?? Brushes.Gray;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotSupportedException();
}

public class NullToCollapsedConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value == null || (value is string text && text.Length == 0) ? Visibility.Collapsed : Visibility.Visible;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotSupportedException();
}

public class NullToVisibleConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value == null || (value is string text && text.Length == 0) ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotSupportedException();
}
