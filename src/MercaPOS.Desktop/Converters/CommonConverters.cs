using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using MercaPOS.Domain.Enums;

namespace MercaPOS.Desktop.Converters;

public sealed class InverseBooleanConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is bool b ? !b : true;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is bool b ? !b : false;
}

public sealed class InverseBooleanToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is true ? Visibility.Collapsed : Visibility.Visible;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is Visibility.Collapsed;
}

public sealed class StringNotEmptyToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        string.IsNullOrWhiteSpace(value as string) ? Visibility.Collapsed : Visibility.Visible;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        Binding.DoNothing;
}

public sealed class RoleToDisplayConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is UserRole role ? role switch
        {
            UserRole.User => "Caissier",
            UserRole.Admin => "Administrateur",
            UserRole.Technician => "Technicien",
            _ => role.ToString()
        } : string.Empty;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        Binding.DoNothing;
}

public sealed class RoleToBrushConverter : IValueConverter
{
    private static readonly SolidColorBrush CashierBrush = new(Color.FromRgb(0x16, 0xB8, 0xAD));
    private static readonly SolidColorBrush AdminBrush = new(Color.FromRgb(0x24, 0x63, 0xC5));
    private static readonly SolidColorBrush TechBrush = new(Color.FromRgb(0xF0, 0xA4, 0x3A));

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is UserRole role ? role switch
        {
            UserRole.User => CashierBrush,
            UserRole.Admin => AdminBrush,
            UserRole.Technician => TechBrush,
            _ => AdminBrush
        } : AdminBrush;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        Binding.DoNothing;
}

public sealed class OutcomeToBrushConverter : IValueConverter
{
    private static readonly SolidColorBrush SuccessBrush = new(Color.FromRgb(0x17, 0x84, 0x53));
    private static readonly SolidColorBrush DeniedBrush = new(Color.FromRgb(0xF0, 0xA4, 0x3A));
    private static readonly SolidColorBrush FailureBrush = new(Color.FromRgb(0xDC, 0x35, 0x45));

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is AuditOutcome outcome ? outcome switch
        {
            AuditOutcome.Success => SuccessBrush,
            AuditOutcome.Denied => DeniedBrush,
            AuditOutcome.Failure => FailureBrush,
            _ => SuccessBrush
        } : SuccessBrush;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        Binding.DoNothing;
}

public sealed class IconKeyToGeometryConverter : IValueConverter
{
    public object? Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is string key && !string.IsNullOrWhiteSpace(key))
        {
            return System.Windows.Application.Current?.TryFindResource(key) as Geometry;
        }
        return null;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        Binding.DoNothing;
}
