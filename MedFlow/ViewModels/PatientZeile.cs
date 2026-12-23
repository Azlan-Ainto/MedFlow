using System.Globalization;
using System.Text;
using MedFlow.Models;

namespace MedFlow.ViewModels;

/// <summary>
/// Ein Patient, aufbereitet für Liste und Karteikarte.
/// </summary>
public sealed class PatientZeile
{
    private static readonly CultureInfo Deutsch = CultureInfo.GetCultureInfo("de-DE");

    private readonly string _suchtext;

    public Patient Patient { get; }

    public int Id => Patient.Id;

    public string Anzeigename => $"{Patient.Vn} {Patient.Nn}";

    public string Listenname => $"{Patient.Nn}, {Patient.Vn}";

    public string Vnr => Patient.Vnr;

    public string GeburtsdatumKurz { get; }

    public string GeburtsdatumLang { get; }

    public string Alterstext { get; }

    /// <summary>Buchstabe im Register, unter dem der Patient einsortiert ist.</summary>
    public string Buchstabe { get; }

    /// <summary>Der Buchstabe, falls die Zeile die erste ihrer Gruppe ist; sonst null.</summary>
    public string? Marke { get; private set; }


    public PatientZeile(Patient patient, DateOnly heute)
    {
        Patient = patient;

        GeburtsdatumKurz = patient.Gebdat.ToString("dd.MM.yyyy", Deutsch);
        GeburtsdatumLang = patient.Gebdat.ToString("d. MMMM yyyy", Deutsch);

        int alter = patient.AlterAm(heute);
        Alterstext = alter == 1 ? "1 Jahr" : $"{alter} Jahre";

        Buchstabe = RegisterbuchstabeVon(patient.Nn);

        string text = $"{patient.Vn} {patient.Nn} {patient.Vnr} {GeburtsdatumKurz}";
        _suchtext = $"{Vereinfachen(text)} {Vereinfachen(UmlauteAusschreiben(text))}";
    }


    /// <summary>
    /// Alle Wörter der Suche müssen vorkommen. „jose“ findet „José“,
    /// „mueller“ und „muller“ finden „Müller“.
    /// </summary>
    public bool PasstZu(string suche)
    {
        return Vereinfachen(suche)
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .All(wort => _suchtext.Contains(wort, StringComparison.Ordinal));
    }

    internal void MarkeSetzen(bool istErsteDerGruppe)
    {
        Marke = istErsteDerGruppe ? Buchstabe : null;
    }


    private static string RegisterbuchstabeVon(string name)
    {
        char erster = Vereinfachen(name).FirstOrDefault(char.IsLetter);

        return erster is >= 'a' and <= 'z' ? char.ToUpperInvariant(erster).ToString() : "#";
    }

    private static string UmlauteAusschreiben(string text)
    {
        return text.ToLowerInvariant()
            .Replace("ä", "ae").Replace("ö", "oe").Replace("ü", "ue");
    }

    /// <summary>Kleinschreibung, ohne Akzente und Umlautpunkte.</summary>
    private static string Vereinfachen(string text)
    {
        var ergebnis = new StringBuilder(text.Length);

        foreach (char c in text.ToLowerInvariant().Replace("ß", "ss").Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
            {
                ergebnis.Append(c);
            }
        }

        return ergebnis.ToString();
    }
}
