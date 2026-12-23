using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using MedFlow.ViewModels;

namespace MedFlow.Desktop.Views;

/// <summary>
/// Eingabeformular. Die Textfelder heißen absichtlich genauso wie die
/// Eigenschaften im PatientFormularVm, darüber finden Fehler ihr Feld.
/// </summary>
public partial class PatientFormular : UserControl
{
    public event EventHandler? SpeichernAngefordert;

    public PatientFormular()
    {
        InitializeComponent();

        DataContextChanged += (_, _) => SichtbarkeitAnpassen();
        SichtbarkeitAnpassen();
    }

    public void ErstesFeldFokussieren() => FeldFokussieren(nameof(Vorname));

    public void FeldFokussieren(string name)
    {
        if (FindName(name) is TextBox feld)
        {
            feld.Focus();
            feld.SelectAll();
        }
    }

    private void SichtbarkeitAnpassen()
    {
        Visibility = DataContext is PatientFormularVm ? Visibility.Visible : Visibility.Collapsed;
    }

    private void Speichern_Click(object sender, RoutedEventArgs e)
    {
        SpeichernAngefordert?.Invoke(this, EventArgs.Empty);
    }

    private void Feld_LostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (e.OriginalSource is TextBox feld && DataContext is PatientFormularVm vm)
        {
            vm.FeldVerlassen(feld.Name);
        }
    }
}
