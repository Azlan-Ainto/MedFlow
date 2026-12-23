using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace MedFlow.Desktop;

/// <summary>
/// Angehängte Eigenschaften, mit denen die Stile in Themen/Stile.xaml mehr
/// anzeigen können, als TextBox und Button von Haus aus mitbringen.
/// </summary>
public static class Zusatz
{
    public static readonly DependencyProperty BeschriftungProperty = Anmelden("Beschriftung");
    public static readonly DependencyProperty HinweisProperty = Anmelden("Hinweis");
    public static readonly DependencyProperty PlatzhalterProperty = Anmelden("Platzhalter");
    public static readonly DependencyProperty SymbolProperty = Anmelden("Symbol");

    private static DependencyProperty Anmelden(string name)
    {
        return DependencyProperty.RegisterAttached(name, typeof(string), typeof(Zusatz));
    }

    public static string? GetBeschriftung(DependencyObject o) => (string?)o.GetValue(BeschriftungProperty);
    public static void SetBeschriftung(DependencyObject o, string? wert) => o.SetValue(BeschriftungProperty, wert);

    public static string? GetHinweis(DependencyObject o) => (string?)o.GetValue(HinweisProperty);
    public static void SetHinweis(DependencyObject o, string? wert) => o.SetValue(HinweisProperty, wert);

    public static string? GetPlatzhalter(DependencyObject o) => (string?)o.GetValue(PlatzhalterProperty);
    public static void SetPlatzhalter(DependencyObject o, string? wert) => o.SetValue(PlatzhalterProperty, wert);

    public static string? GetSymbol(DependencyObject o) => (string?)o.GetValue(SymbolProperty);
    public static void SetSymbol(DependencyObject o, string? wert) => o.SetValue(SymbolProperty, wert);
}

/// <summary>Wahr, wenn eine Anzahl größer als null ist.</summary>
public sealed class GroesserNull : IValueConverter
{
    public static readonly GroesserNull Instanz = new();

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) => value is > 0;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

/// <summary>
/// Verbindet Optionsfelder mit einem Enum: angewählt ist das Feld, dessen
/// ConverterParameter dem aktuellen Wert entspricht.
/// </summary>
public sealed class IstWert : IValueConverter
{
    public static readonly IstWert Instanz = new();

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => Equals(value, parameter);

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => value is true ? parameter : Binding.DoNothing;
}

/// <summary>Kehrt einen Wahrheitswert um.</summary>
public sealed class Nicht : IValueConverter
{
    public static readonly Nicht Instanz = new();

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) => value is not true;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
