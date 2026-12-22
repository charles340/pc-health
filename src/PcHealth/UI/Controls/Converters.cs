using System.Globalization;
using System.Windows.Data;
using PcHealth.Core;

namespace PcHealth.UI.Controls;

/// <summary>Turns a status into its word: OK, Warning, Problem or Couldn't check.</summary>
public sealed class StatusWordConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is CheckStatus status ? StatusWords.For(status) : "";

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
