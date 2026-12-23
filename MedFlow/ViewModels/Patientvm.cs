using System.Data.Common;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MedFlow.Models;
using MedFlow.Repositories;
using MedFlow.Services;
using Microsoft.EntityFrameworkCore;

namespace MedFlow.ViewModels;

public enum Sortierung
{
    Name,
    ZuletztAngelegt
}

/// <summary>Ein Buchstabe des Registers; ohne Patienten ist er nicht anwählbar.</summary>
public sealed record Registerbuchstabe(string Buchstabe, bool HatPatienten);

/// <summary>
/// ViewModel des Hauptfensters: Patientenliste, Suche, Auswahl und Formular.
/// </summary>
public partial class Patientvm : ObservableObject
{
    private static readonly StringComparer Namensvergleich =
        StringComparer.Create(CultureInfo.GetCultureInfo("de-DE"), ignoreCase: true);

    private readonly IPatientSvc _patsvc;

    private readonly IRueckfrage _rueckfrage;

    private List<PatientZeile> _alle = [];

    /// <summary>Gefilterte und sortierte Zeilen der Liste.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<PatientZeile> Patientenliste { get; private set; } = [];

    [ObservableProperty]
    public partial IReadOnlyList<Registerbuchstabe> Register { get; private set; } = [];

    [ObservableProperty]
    public partial string Suchtext { get; set; } = string.Empty;

    [ObservableProperty]
    public partial Sortierung Sortierung { get; set; } = Sortierung.Name;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(BearbeitenCommand), nameof(LoeschenCommand))]
    public partial PatientZeile? Auswahl { get; set; }

    /// <summary>Das offene Formular oder null, wenn nur angezeigt wird.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FormularIstOffen))]
    [NotifyCanExecuteChangedFor(nameof(NeuCommand), nameof(BearbeitenCommand), nameof(LoeschenCommand),
        nameof(SpeichernCommand), nameof(AbbrechenCommand))]
    public partial PatientFormularVm? Formular { get; private set; }

    /// <summary>Kurze Erfolgsmeldung, die von selbst wieder verschwindet.</summary>
    [ObservableProperty]
    public partial string? Meldung { get; set; }

    /// <summary>Fehler, der stehen bleibt, bis die nächste Aktion gelingt.</summary>
    [ObservableProperty]
    public partial string? Fehler { get; private set; }

    [ObservableProperty]
    public partial bool IstGeladen { get; private set; }

    public bool FormularIstOffen => Formular is not null;

    public bool BestandIstLeer => IstGeladen && _alle.Count == 0;

    public bool SucheOhneTreffer => _alle.Count > 0 && Patientenliste.Count == 0;

    public string Anzahltext
    {
        get
        {
            string gesamt = _alle.Count == 1 ? "1 Patient" : $"{_alle.Count} Patienten";

            return Patientenliste.Count == _alle.Count ? gesamt : $"{Patientenliste.Count} von {gesamt}";
        }
    }


    public Patientvm(IPatientSvc patsvc, IRueckfrage rueckfrage)
    {
        _patsvc = patsvc;
        _rueckfrage = rueckfrage;
    }


    [RelayCommand]
    public async Task PatientenLadenAsync()
    {
        await AusfuehrenAsync("Die Patienten konnten nicht geladen werden.", () => NeuLadenAsync(Auswahl?.Id));
    }


    // ---------- Anlegen, Bearbeiten, Löschen ----------

    [RelayCommand(CanExecute = nameof(KannNeu))]
    private void Neu()
    {
        Formular = new PatientFormularVm();
    }

    private bool KannNeu() => !FormularIstOffen;


    [RelayCommand(CanExecute = nameof(KannAuswahlNutzen))]
    private void Bearbeiten()
    {
        Formular = new PatientFormularVm(Auswahl!.Patient);
    }

    private bool KannAuswahlNutzen() => Auswahl is not null && !FormularIstOffen;


    [RelayCommand(CanExecute = nameof(FormularIstOffen))]
    private async Task SpeichernAsync()
    {
        var f = Formular!;

        if (!f.AllesPruefen())
        {
            return;
        }

        Geburtsdatumseingabe.TryLesen(f.Geburtsdatum, out DateOnly gebdat);

        await AusfuehrenAsync("Der Patient konnte nicht gespeichert werden.", async () =>
        {
            Patient p;

            try
            {
                p = f.Original is null
                    ? await _patsvc.AnlegenAsync(f.Vorname, f.Nachname, gebdat, f.Versichertennummer)
                    : await _patsvc.AendernAsync(f.Original.Id, f.Vorname, f.Nachname, gebdat, f.Versichertennummer);
            }
            catch (VnrVergebenException)
            {
                f.VnrAblehnen(VergebenText(f));
                return;
            }

            Formular = null;

            // Sonst könnte der gespeicherte Patient von der Suche verdeckt sein.
            Suchtext = string.Empty;

            await NeuLadenAsync(p.Id);

            Meldung = $"{p.Vn} {p.Nn} wurde {(f.IstNeu ? "angelegt" : "gespeichert")}.";
        });
    }

    private string VergebenText(PatientFormularVm f)
    {
        var inhaber = _alle.FirstOrDefault(
            z => string.Equals(z.Vnr, f.Versichertennummer.Trim(), StringComparison.OrdinalIgnoreCase));

        return inhaber is null
            ? "Diese Nummer ist bereits vergeben."
            : $"Bereits vergeben an {inhaber.Anzeigename}.";
    }


    [RelayCommand(CanExecute = nameof(FormularIstOffen))]
    private async Task AbbrechenAsync()
    {
        if (await DarfFormularSchliessenAsync())
        {
            Formular = null;
            Fehler = null;
        }
    }

    /// <summary>Fragt nach, wenn im offenen Formular ungespeicherte Eingaben stehen.</summary>
    public async Task<bool> DarfFormularSchliessenAsync()
    {
        if (Formular is not { IstGeaendert: true })
        {
            return true;
        }

        return await _rueckfrage.BestaetigenAsync(
            "Eingaben verwerfen?",
            "Die Änderungen in diesem Formular sind noch nicht gespeichert.",
            "Verwerfen",
            "Weiter bearbeiten");
    }


    [RelayCommand(CanExecute = nameof(KannAuswahlNutzen))]
    private async Task LoeschenAsync()
    {
        var zeile = Auswahl!;

        bool sicher = await _rueckfrage.BestaetigenAsync(
            $"{zeile.Anzeigename} löschen?",
            $"Geboren am {zeile.GeburtsdatumKurz}, Versichertennummer {zeile.Vnr}. "
                + "Der Datensatz wird endgültig entfernt und lässt sich nicht wiederherstellen.",
            "Endgültig löschen",
            "Behalten");

        if (!sicher)
        {
            return;
        }

        await AusfuehrenAsync("Der Patient konnte nicht gelöscht werden.", async () =>
        {
            await _patsvc.LoeschenAsync(zeile.Patient);

            await NeuLadenAsync(null);

            Meldung = $"{zeile.Anzeigename} wurde gelöscht.";
        });
    }


    // ---------- Liste ----------

    [RelayCommand]
    private void SucheLeeren()
    {
        Suchtext = string.Empty;
    }

    partial void OnSuchtextChanged(string value) => ListeAufbauen(Auswahl?.Id);

    partial void OnSortierungChanged(Sortierung value) => ListeAufbauen(Auswahl?.Id);

    private async Task NeuLadenAsync(int? auszuwaehlen)
    {
        var heute = DateOnly.FromDateTime(DateTime.Today);

        _alle = (await _patsvc.LadeAsync()).Select(p => new PatientZeile(p, heute)).ToList();

        IstGeladen = true;

        ListeAufbauen(auszuwaehlen);
    }

    private void ListeAufbauen(int? auszuwaehlen)
    {
        var treffer = _alle.Where(z => z.PasstZu(Suchtext));

        // SQLite sortiert nach Bytewert: „Ärztin“ stünde hinter „Z“ und „van“ hinter „Zimmer“.
        // Deshalb hier nach deutscher Reihenfolge, gruppiert nach Registerbuchstabe.
        var sortiert = Sortierung == Sortierung.Name
            ? treffer.OrderBy(z => z.Buchstabe == "#")
                     .ThenBy(z => z.Buchstabe, StringComparer.Ordinal)
                     .ThenBy(z => z.Patient.Nn, Namensvergleich)
                     .ThenBy(z => z.Patient.Vn, Namensvergleich)
                     .ToList()
            : treffer.OrderByDescending(z => z.Id).ToList();

        string? vorige = null;

        foreach (var zeile in sortiert)
        {
            zeile.MarkeSetzen(Sortierung == Sortierung.Name && zeile.Buchstabe != vorige);
            vorige = zeile.Buchstabe;
        }

        Patientenliste = sortiert;

        var belegt = sortiert.Select(z => z.Buchstabe).ToHashSet();

        Register = Enumerable.Range('A', 26)
            .Select(i => ((char)i).ToString())
            .Select(b => new Registerbuchstabe(b, belegt.Contains(b)))
            .ToList();

        // Bleibt bei der Suche genau ein Treffer übrig, ist es der gesuchte.
        Auswahl = sortiert.FirstOrDefault(z => z.Id == auszuwaehlen)
            ?? (sortiert.Count == 1 && Suchtext.Length > 0 ? sortiert[0] : null);

        OnPropertyChanged(nameof(Anzahltext));
        OnPropertyChanged(nameof(BestandIstLeer));
        OnPropertyChanged(nameof(SucheOhneTreffer));
    }


    /// <summary>
    /// Führt eine Datenbankaktion aus und zeigt Fehler in der Oberfläche an,
    /// statt die Anwendung abstürzen zu lassen.
    /// </summary>
    private async Task AusfuehrenAsync(string fehlertext, Func<Task> aktion)
    {
        try
        {
            Fehler = null;

            await aktion();
        }
        catch (Exception ex) when (ex is DbException or DbUpdateException or InvalidOperationException)
        {
            Fehler = $"{fehlertext} {(ex.InnerException ?? ex).Message}";
        }
    }
}
