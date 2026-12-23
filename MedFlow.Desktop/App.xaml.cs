using System.Windows;
using System.Windows.Threading;
using MedFlow.Daten;
using MedFlow.Desktop.Views;
using MedFlow.Repositories;
using MedFlow.Services;
using MedFlow.ViewModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MedFlow.Desktop;

/// <summary>
/// Startpunkt: verdrahtet die Schichten, bringt die Datenbank auf den aktuellen
/// Stand und öffnet das Hauptfenster.
/// </summary>
public partial class App : Application
{
    private ServiceProvider? _dienste;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        DispatcherUnhandledException += UnerwarteterFehler;

        _dienste = DiensteAnlegen();
        _dienste.GetRequiredService<Erscheinungsbild>().Starten();

        MainWindow = _dienste.GetRequiredService<MainWindow>();
        MainWindow.Show();

        try
        {
            // Im Hintergrund, damit das Fenster beim ersten Start sofort reagiert.
            await Task.Run(DatenbankAktualisieren);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                MainWindow,
                $"Die Datenbank konnte nicht geöffnet werden:\n{Datenbank.StandardPfad()}\n\n{ex.Message}",
                "MedFlow kann nicht starten",
                MessageBoxButton.OK,
                MessageBoxImage.Error);

            Shutdown(1);
            return;
        }

        await _dienste.GetRequiredService<Patientvm>().PatientenLadenAsync();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _dienste?.Dispose();
        base.OnExit(e);
    }


    private static ServiceProvider DiensteAnlegen()
    {
        var dienste = new ServiceCollection();

        dienste.AddDbContextFactory<MedFlowDbCxt>(
            opt => Datenbank.Konfigurieren(opt, Datenbank.StandardPfad()));

        dienste.AddSingleton<IPatientRepo, PatientRepo>();
        dienste.AddSingleton<IPatientSvc, PatientSvc>();
        dienste.AddSingleton<IRueckfrage, Rueckfrage>();
        dienste.AddSingleton<Erscheinungsbild>();
        dienste.AddSingleton<Patientvm>();
        dienste.AddSingleton<MainWindow>();

        return dienste.BuildServiceProvider();
    }

    private void DatenbankAktualisieren()
    {
        using var cxt = _dienste!.GetRequiredService<IDbContextFactory<MedFlowDbCxt>>().CreateDbContext();

        cxt.Database.Migrate();
    }

    private void UnerwarteterFehler(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        MessageBox.Show(
            $"Es ist ein unerwarteter Fehler aufgetreten. Gespeicherte Patienten sind nicht betroffen.\n\n{e.Exception.Message}",
            "MedFlow",
            MessageBoxButton.OK,
            MessageBoxImage.Error);

        e.Handled = true;

        // Ohne Hauptfenster liefe der Prozess unsichtbar weiter.
        if (MainWindow is not { IsLoaded: true })
        {
            Shutdown(1);
        }
    }
}
