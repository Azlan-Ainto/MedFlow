using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using MedFlow.Daten;
using Microsoft.Win32;

namespace MedFlow.Desktop;

public enum Thema
{
    System,
    Hell,
    Dunkel
}

/// <summary>
/// Wählt das Farbthema, merkt sich die Wahl und färbt die Titelleiste passend ein.
/// </summary>
/// <remarks>
/// WPF bringt mit Application.ThemeMode etwas Ähnliches mit, die Schnittstelle ist
/// aber als experimentell markiert und kann laut Microsoft wieder entfallen.
/// </remarks>
public sealed partial class Erscheinungsbild : ObservableObject
{
    private readonly string _datei =
        Path.Combine(Path.GetDirectoryName(Datenbank.StandardPfad())!, "darstellung.txt");

    [ObservableProperty]
    public partial Thema Thema { get; set; }


    public Erscheinungsbild()
    {
        Thema = Laden();
    }

    /// <summary>Wendet das Thema an und folgt danach Änderungen in Windows.</summary>
    public void Starten()
    {
        Anwenden();

        SystemEvents.UserPreferenceChanged += (_, e) =>
        {
            if (e.Category is UserPreferenceCategory.General or UserPreferenceCategory.Color)
            {
                Application.Current?.Dispatcher.BeginInvoke(Anwenden);
            }
        };

        SystemParameters.StaticPropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(SystemParameters.HighContrast))
            {
                Application.Current?.Dispatcher.BeginInvoke(Anwenden);
            }
        };
    }

    /// <summary>Muss für jedes neue Fenster einmal aufgerufen werden.</summary>
    public void Vorbereiten(Window fenster)
    {
        fenster.SourceInitialized += (_, _) => TitelleisteFaerben(fenster);
    }


    protected override void OnPropertyChanged(PropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);

        if (e.PropertyName == nameof(Thema) && Application.Current?.MainWindow is not null)
        {
            Anwenden();
            Speichern();
        }
    }

    private void Anwenden()
    {
        string name = SystemParameters.HighContrast ? "Kontrast" : IstDunkel() ? "Dunkel" : "Hell";

        // Das Farbthema steht in App.xaml immer an erster Stelle.
        Application.Current.Resources.MergedDictionaries[0] = new ResourceDictionary
        {
            Source = new Uri($"pack://application:,,,/Themen/{name}.xaml")
        };

        foreach (Window fenster in Application.Current.Windows)
        {
            TitelleisteFaerben(fenster);
        }
    }

    private bool IstDunkel()
    {
        if (Thema != Thema.System)
        {
            return Thema == Thema.Dunkel;
        }

        return Registry.GetValue(
            @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize",
            "AppsUseLightTheme",
            1) is 0;
    }


    private Thema Laden()
    {
        try
        {
            return Enum.TryParse(File.ReadAllText(_datei), out Thema gespeichert) ? gespeichert : Thema.System;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return Thema.System;
        }
    }

    private void Speichern()
    {
        try
        {
            File.WriteAllText(_datei, Thema.ToString());
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Die Wahl gilt dann nur für diese Sitzung. Das ist keine Meldung wert.
        }
    }


    // ---------- Titelleiste (Desktop Window Manager) ----------

    private const int DunklerRahmen = 20;
    private const int RundeEcken = 33;
    private const int Titelfarbe = 35;
    private const int Titeltextfarbe = 36;
    private const int Standardfarbe = unchecked((int)0xFFFFFFFF);

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(nint fenster, int attribut, ref int wert, int groesse);

    private void TitelleisteFaerben(Window fenster)
    {
        nint handle = new WindowInteropHelper(fenster).Handle;

        if (handle == 0)
        {
            return;
        }

        bool kontrast = SystemParameters.HighContrast;

        // Ältere Windows-Versionen kennen einzelne Attribute nicht und liefern dann
        // nur einen Fehlercode. Die Titelleiste behält in dem Fall ihr Standardaussehen.
        Setzen(DunklerRahmen, !kontrast && IstDunkel() ? 1 : 0);
        Setzen(Titelfarbe, kontrast ? Standardfarbe : Farbe("Flaeche"));
        Setzen(Titeltextfarbe, kontrast ? Standardfarbe : Farbe("Text"));
        Setzen(RundeEcken, 2);

        void Setzen(int attribut, int wert) => _ = DwmSetWindowAttribute(handle, attribut, ref wert, sizeof(int));

        static int Farbe(string schluessel)
        {
            Color c = ((SolidColorBrush)Application.Current.FindResource(schluessel)).Color;
            return c.R | (c.G << 8) | (c.B << 16);
        }
    }
}
