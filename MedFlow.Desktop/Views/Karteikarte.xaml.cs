using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using MedFlow.ViewModels;

namespace MedFlow.Desktop.Views;

/// <summary>Zeigt den ausgewählten Patienten; ohne Auswahl ist sie unsichtbar.</summary>
public partial class Karteikarte : UserControl
{
    private bool _istVerdeckt;

    public Karteikarte()
    {
        InitializeComponent();

        DataContextChanged += (_, _) => SichtbarkeitAnpassen();
        SichtbarkeitAnpassen();
    }

    /// <summary>Während das Formular offen ist, nimmt es den Platz der Karte ein.</summary>
    public bool IstVerdeckt
    {
        get => _istVerdeckt;
        set
        {
            _istVerdeckt = value;
            SichtbarkeitAnpassen();
        }
    }

    private void SichtbarkeitAnpassen()
    {
        Visibility = DataContext is PatientZeile && !_istVerdeckt ? Visibility.Visible : Visibility.Collapsed;
    }

    private void Kopieren_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is not PatientZeile zeile || Window.GetWindow(this)?.DataContext is not Patientvm vm)
        {
            return;
        }

        try
        {
            Clipboard.SetText(zeile.Vnr);
            vm.Meldung = "Versichertennummer kopiert.";
        }
        catch (COMException)
        {
            // Ein anderes Programm hält die Zwischenablage gerade fest.
            vm.Meldung = "Die Zwischenablage ist belegt. Bitte noch einmal versuchen.";
        }
    }
}
