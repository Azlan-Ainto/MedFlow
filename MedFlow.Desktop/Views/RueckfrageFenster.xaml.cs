using System.Windows;
using MedFlow.ViewModels;

namespace MedFlow.Desktop.Views;

public partial class RueckfrageFenster : Window
{
    public RueckfrageFenster(string titel, string text, string jaText, string neinText)
    {
        InitializeComponent();

        Title = titel;
        Frage.Text = titel;
        Erklaerung.Text = text;
        Ja.Content = jaText;
        Nein.Content = neinText;

        Loaded += (_, _) => Nein.Focus();
    }

    private void Ja_Click(object sender, RoutedEventArgs e) => DialogResult = true;
}

/// <summary>Beantwortet die Rückfragen des ViewModels mit einem echten Fenster.</summary>
public sealed class Rueckfrage(Erscheinungsbild erscheinungsbild) : IRueckfrage
{
    public Task<bool> BestaetigenAsync(string titel, string text, string jaText, string neinText)
    {
        var haupt = Application.Current.MainWindow as MainWindow;

        var fenster = new RueckfrageFenster(titel, text, jaText, neinText) { Owner = haupt };
        erscheinungsbild.Vorbereiten(fenster);

        haupt?.Abdunkeln(true);

        try
        {
            return Task.FromResult(fenster.ShowDialog() == true);
        }
        finally
        {
            haupt?.Abdunkeln(false);
        }
    }
}
