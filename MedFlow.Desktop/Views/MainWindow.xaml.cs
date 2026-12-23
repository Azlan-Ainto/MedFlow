using System.ComponentModel;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using MedFlow.ViewModels;

namespace MedFlow.Desktop.Views;

/// <summary>
/// Das Hauptfenster. Hier steht nur, was reine Oberfläche ist: Tastatur, Fokus,
/// Scrollen und Einblendungen. Alle Entscheidungen trifft das ViewModel.
/// </summary>
public partial class MainWindow : Window
{
    private readonly Patientvm _vm;

    private readonly DispatcherTimer _meldungsuhr = new() { Interval = TimeSpan.FromSeconds(4) };

    private bool _darfSchliessen;


    public MainWindow(Patientvm vm, Erscheinungsbild erscheinungsbild)
    {
        InitializeComponent();

        _vm = vm;
        DataContext = vm;
        Themenwahl.DataContext = erscheinungsbild;
        erscheinungsbild.Vorbereiten(this);

        vm.PropertyChanged += Vm_PropertyChanged;
        Formular.SpeichernAngefordert += async (_, _) => await SpeichernAsync();
        _meldungsuhr.Tick += (_, _) => _vm.Meldung = null;

        Loaded += (_, _) => Suche.Focus();
    }


    private void Vm_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(Patientvm.Formular):
                FormularGewechselt();
                break;

            case nameof(Patientvm.Auswahl) when _vm.Auswahl is not null:
                Liste.ScrollIntoView(_vm.Auswahl);
                break;

            case nameof(Patientvm.Meldung):
                MeldungZeigen(_vm.Meldung);
                break;

            case nameof(Patientvm.Fehler) when _vm.Fehler is not null:
                Vorlesen(Fehlertext);
                break;
        }
    }

    private void FormularGewechselt()
    {
        bool offen = _vm.FormularIstOffen;

        Karte.IstVerdeckt = offen;
        Einblenden(offen ? Formular : Karte);

        // Erst nach dem Layout, sonst ist das Ziel noch unsichtbar und nimmt keinen Fokus an.
        Dispatcher.BeginInvoke(DispatcherPriority.Input, () =>
        {
            if (_vm.FormularIstOffen)
            {
                Formular.ErstesFeldFokussieren();
            }
            else
            {
                ListeFokussieren();
            }
        });
    }


    // ---------- Tastatur ----------

    protected override async void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);

        switch (e.Key, Keyboard.Modifiers)
        {
            case (Key.N, ModifierKeys.Control) when _vm.NeuCommand.CanExecute(null):
                e.Handled = true;
                _vm.NeuCommand.Execute(null);
                break;

            case (Key.F, ModifierKeys.Control) when !_vm.FormularIstOffen:
                e.Handled = true;
                Suche.Focus();
                Suche.SelectAll();
                break;

            case (Key.F2, ModifierKeys.None) when _vm.BearbeitenCommand.CanExecute(null):
                e.Handled = true;
                _vm.BearbeitenCommand.Execute(null);
                break;

            case (Key.S, ModifierKeys.Control) when _vm.FormularIstOffen:
                e.Handled = true;
                await SpeichernAsync();
                break;

            case (Key.Escape, ModifierKeys.None) when _vm.FormularIstOffen:
                e.Handled = true;
                await _vm.AbbrechenCommand.ExecuteAsync(null);
                break;

            case (Key.Escape, ModifierKeys.None) when _vm.Suchtext.Length > 0:
                e.Handled = true;
                _vm.Suchtext = string.Empty;
                break;
        }
    }

    private void Suche_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key is Key.Down or Key.Enter && _vm.Patientenliste.Count > 0)
        {
            e.Handled = true;
            _vm.Auswahl ??= _vm.Patientenliste[0];
            ListeFokussieren();
        }
    }

    private async void Liste_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Delete && _vm.LoeschenCommand.CanExecute(null))
        {
            e.Handled = true;
            await _vm.LoeschenCommand.ExecuteAsync(null);
            ListeFokussieren();
        }
    }

    private void ListeFokussieren()
    {
        if (_vm.Auswahl is null)
        {
            Suche.Focus();
            return;
        }

        Liste.ScrollIntoView(_vm.Auswahl);
        Liste.UpdateLayout();

        (Liste.ItemContainerGenerator.ContainerFromItem(_vm.Auswahl) as ListBoxItem)?.Focus();
    }


    // ---------- Aktionen ----------

    private async Task SpeichernAsync()
    {
        if (!_vm.SpeichernCommand.CanExecute(null))
        {
            return;
        }

        await _vm.SpeichernCommand.ExecuteAsync(null);

        if (_vm.Formular?.ErstesFehlerfeld is { } feld)
        {
            Formular.FeldFokussieren(feld);
        }
    }

    private void Register_Click(object sender, RoutedEventArgs e)
    {
        string buchstabe = ((Registerbuchstabe)((FrameworkElement)sender).DataContext).Buchstabe;

        var ziel = _vm.Patientenliste.First(z => z.Buchstabe == buchstabe);

        // Von unten kommend landet das Ziel am oberen Rand statt irgendwo im Bild.
        Liste.ScrollIntoView(_vm.Patientenliste[^1]);
        Liste.UpdateLayout();
        Liste.ScrollIntoView(ziel);
    }

    protected override async void OnClosing(CancelEventArgs e)
    {
        base.OnClosing(e);

        if (_darfSchliessen || _vm.Formular is not { IstGeaendert: true })
        {
            return;
        }

        e.Cancel = true;

        // Close() ist erst wieder erlaubt, wenn dieses Schließen abgebrochen ist.
        await Dispatcher.Yield();

        if (await _vm.DarfFormularSchliessenAsync())
        {
            _darfSchliessen = true;
            Close();
        }
    }


    // ---------- Einblendungen ----------

    public void Abdunkeln(bool an)
    {
        Schleier.Visibility = an ? Visibility.Visible : Visibility.Collapsed;
    }

    private void MeldungZeigen(string? text)
    {
        _meldungsuhr.Stop();

        if (text is null)
        {
            Meldungsleiste.Visibility = Visibility.Collapsed;
            return;
        }

        Meldungstext.Text = text;
        Meldungsleiste.Visibility = Visibility.Visible;
        Einblenden(Meldungsleiste);
        Vorlesen(Meldungstext);

        _meldungsuhr.Start();
    }

    /// <summary>Kurzes Einblenden, sofern Animationen in Windows eingeschaltet sind.</summary>
    private static void Einblenden(UIElement element)
    {
        if (!SystemParameters.ClientAreaAnimation)
        {
            return;
        }

        var dauer = TimeSpan.FromMilliseconds(160);
        var verlauf = new CubicEase { EasingMode = EasingMode.EaseOut };
        var versatz = new TranslateTransform();

        element.RenderTransform = versatz;
        element.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, dauer) { EasingFunction = verlauf });
        versatz.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(8, 0, dauer) { EasingFunction = verlauf });
    }

    /// <summary>Lässt den Screenreader eine geänderte Meldung vorlesen.</summary>
    private static void Vorlesen(TextBlock text)
    {
        text.Dispatcher.BeginInvoke(DispatcherPriority.Background, () =>
            UIElementAutomationPeer.CreatePeerForElement(text)
                ?.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged));
    }
}
