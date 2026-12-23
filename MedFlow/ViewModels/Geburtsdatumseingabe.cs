using System.Globalization;

namespace MedFlow.ViewModels;

/// <summary>
/// Liest ein getipptes Geburtsdatum. Zweistellige Jahre sind absichtlich nicht
/// erlaubt: „30“ könnte 1930 oder 2030 heißen, und Raten wäre hier gefährlich.
/// </summary>
public static class Geburtsdatumseingabe
{
    private const int FruehestesJahr = 1900;

    private static readonly string[] Formate =
    [
        "d.M.yyyy", "d/M/yyyy", "d-M-yyyy", "ddMMyyyy", "yyyy-MM-dd"
    ];

    public static bool TryLesen(string? text, out DateOnly datum)
    {
        return DateOnly.TryParseExact(
            text?.Trim(),
            Formate,
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out datum);
    }

    /// <summary>Fehlertext für die Oberfläche oder null, wenn die Eingabe passt.</summary>
    public static string? Pruefen(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return "Bitte Geburtsdatum eingeben.";
        }

        if (!TryLesen(text, out DateOnly datum))
        {
            return "Bitte als TT.MM.JJJJ eingeben, z. B. 14.03.1985.";
        }

        if (!Models.Patient.IstGueltigesGebdat(datum))
        {
            return "Das Geburtsdatum liegt in der Zukunft.";
        }

        if (datum.Year < FruehestesJahr)
        {
            return $"Bitte das Jahr prüfen: {datum.Year:0000}.";
        }

        return null;
    }
}
