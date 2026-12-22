using System.Globalization;

namespace ServiceDesk.Services;

/// <summary>Єдиний формат дат на екрані й у акті, незалежно від мови Windows на сервері.</summary>
public static class UiFormat
{
    public static string Date(DateTime value) =>
        value.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);

    public static string DateTimeShort(DateTime value) =>
        value.ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture);
}
