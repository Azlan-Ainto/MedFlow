using System.Collections;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using MedFlow.Models;

namespace MedFlow.ViewModels;

/// <summary>
/// Eingabeformular für einen neuen oder bestehenden Patienten.
/// </summary>
/// <remarks>
/// Fehler erscheinen erst, wenn ein ausgefülltes Feld verlassen oder gespeichert
/// wird, nicht schon beim ersten Buchstaben. Ist ein Feld einmal rot, wird es
/// bei jedem Tastendruck neu geprüft, damit die Korrektur sofort sichtbar ist.
/// </remarks>
public partial class PatientFormularVm : ObservableObject, INotifyDataErrorInfo
{
    private static readonly string[] Felder =
        [nameof(Vorname), nameof(Nachname), nameof(Geburtsdatum), nameof(Versichertennummer)];

    private readonly Dictionary<string, string> _fehler = [];

    private readonly (string, string, string, string) _ausgangswerte;

    /// <summary>Zuletzt abgelehnte Nummer samt Begründung. Das Formular selbst kennt den Bestand nicht.</summary>
    private (string Vnr, string Grund)? _abgelehnt;

    [ObservableProperty]
    public partial string Vorname { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Nachname { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Altersvorschau))]
    public partial string Geburtsdatum { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Versichertennummer { get; set; } = string.Empty;

    /// <summary>Der bearbeitete Patient oder null bei einem neuen.</summary>
    public Patient? Original { get; }

    public bool IstNeu => Original is null;

    public string Titel => IstNeu ? "Neuer Patient" : $"{Original!.Vn} {Original.Nn}";

    public bool IstGeaendert => _ausgangswerte != Werte();

    /// <summary>Zeigt beim Tippen das Alter an, damit ein Zahlendreher auffällt.</summary>
    public string? Altersvorschau
    {
        get
        {
            if (Geburtsdatumseingabe.Pruefen(Geburtsdatum) is not null)
            {
                return null;
            }

            Geburtsdatumseingabe.TryLesen(Geburtsdatum, out DateOnly datum);

            int alter = new Patient("X", "X", datum, "X").AlterAm(DateOnly.FromDateTime(DateTime.Today));

            return alter == 1 ? "1 Jahr" : $"{alter} Jahre";
        }
    }


    public PatientFormularVm(Patient? original = null)
    {
        Original = original;

        if (original is not null)
        {
            Vorname = original.Vn;
            Nachname = original.Nn;
            Geburtsdatum = original.Gebdat.ToString("dd.MM.yyyy");
            Versichertennummer = original.Vnr;
        }

        _ausgangswerte = Werte();
    }


    /// <summary>Prüft ein Feld beim Verlassen. Leere Felder werden erst beim Speichern bemängelt.</summary>
    public void FeldVerlassen(string feld)
    {
        if (!string.IsNullOrWhiteSpace(Wert(feld)))
        {
            Pruefen(feld);
        }
    }

    public bool AllesPruefen()
    {
        // Die Nummer kann inzwischen frei sein. Das entscheidet beim Speichern der Bestand.
        _abgelehnt = null;

        foreach (string feld in Felder)
        {
            Pruefen(feld);
        }

        return !HasErrors;
    }

    /// <summary>Name des ersten Feldes mit Fehler, damit die Oberfläche dorthin springen kann.</summary>
    public string? ErstesFehlerfeld => Felder.FirstOrDefault(_fehler.ContainsKey);

    /// <summary>Merkt sich, dass die eingegebene Versichertennummer schon vergeben ist.</summary>
    public void VnrAblehnen(string grund)
    {
        _abgelehnt = (Versichertennummer.Trim(), grund);
        Pruefen(nameof(Versichertennummer));
    }


    protected override void OnPropertyChanged(PropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);

        if (e.PropertyName is not null && _fehler.ContainsKey(e.PropertyName))
        {
            Pruefen(e.PropertyName);
        }
    }

    private void Pruefen(string feld)
    {
        string? fehler = feld switch
        {
            nameof(Vorname) => NamePruefen(Vorname, "Vornamen"),
            nameof(Nachname) => NamePruefen(Nachname, "Nachnamen"),
            nameof(Geburtsdatum) => Geburtsdatumseingabe.Pruefen(Geburtsdatum),
            nameof(Versichertennummer) => VnrPruefen(),
            _ => null
        };

        FehlerSetzen(feld, fehler);
    }

    private string? VnrPruefen()
    {
        if (string.IsNullOrWhiteSpace(Versichertennummer))
        {
            return "Bitte Versichertennummer eingeben.";
        }

        return string.Equals(_abgelehnt?.Vnr, Versichertennummer.Trim(), StringComparison.OrdinalIgnoreCase)
            ? _abgelehnt!.Value.Grund
            : null;
    }

    private static string? NamePruefen(string name, string bezeichnung)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return $"Bitte {bezeichnung} eingeben.";
        }

        return Patient.IstGueltigerName(name)
            ? null
            : "Nur Buchstaben, Leerzeichen, Bindestrich und Apostroph.";
    }

    private string Wert(string feld) => feld switch
    {
        nameof(Vorname) => Vorname,
        nameof(Nachname) => Nachname,
        nameof(Geburtsdatum) => Geburtsdatum,
        nameof(Versichertennummer) => Versichertennummer,
        _ => throw new ArgumentOutOfRangeException(nameof(feld), feld, "Unbekanntes Feld.")
    };

    private (string, string, string, string) Werte()
    {
        return (Vorname, Nachname, Geburtsdatum, Versichertennummer);
    }


    // ---- INotifyDataErrorInfo: darüber fragt WPF die Fehler ab ----

    public bool HasErrors => _fehler.Count > 0;

    public event EventHandler<DataErrorsChangedEventArgs>? ErrorsChanged;

    public IEnumerable GetErrors(string? propertyName)
    {
        return propertyName is not null && _fehler.TryGetValue(propertyName, out string? text)
            ? new[] { text }
            : Array.Empty<string>();
    }

    private void FehlerSetzen(string feld, string? text)
    {
        if (_fehler.GetValueOrDefault(feld) == text)
        {
            return;
        }

        if (text is null)
        {
            _fehler.Remove(feld);
        }
        else
        {
            _fehler[feld] = text;
        }

        ErrorsChanged?.Invoke(this, new DataErrorsChangedEventArgs(feld));
    }
}
