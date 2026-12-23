using MedFlow.Repositories;
using MedFlow.Services;
using MedFlow.ViewModels;

namespace MedFlow.Tests;

public sealed class PatientvmTests : IDisposable
{
    private readonly TestDatenbank _db = new();
    private readonly FakeRueckfrage _rueckfrage = new();
    private readonly PatientSvc _svc;
    private readonly Patientvm _vm;

    public PatientvmTests()
    {
        _svc = new PatientSvc(new PatientRepo(_db));
        _vm = new Patientvm(_svc, _rueckfrage);
    }

    public void Dispose() => _db.Dispose();


    private sealed class FakeRueckfrage : IRueckfrage
    {
        public bool Antwort { get; set; } = true;

        public int Anzahl { get; private set; }

        public Task<bool> BestaetigenAsync(string titel, string text, string jaText, string neinText)
        {
            Anzahl++;
            return Task.FromResult(Antwort);
        }
    }

    private async Task Bestand(params string[] nachnamen)
    {
        for (int i = 0; i < nachnamen.Length; i++)
        {
            await _svc.AnlegenAsync("Max", nachnamen[i], new DateOnly(1980 + i, 3, 14), $"A{100 + i}");
        }

        await _vm.PatientenLadenAsync();
    }

    private void Ausfuellen(string vn, string nn, string geb, string vnr)
    {
        var f = _vm.Formular!;
        (f.Vorname, f.Nachname, f.Geburtsdatum, f.Versichertennummer) = (vn, nn, geb, vnr);
    }

    private string[] Namen() => _vm.Patientenliste.Select(z => z.Patient.Nn).ToArray();


    // ---------- Liste und Suche ----------

    [Fact]
    public async Task Liste_Sortiert_Deutsch_Und_Setzt_Registermarken()
    {
        await Bestand("Zimmer", "van der Berg", "Ärztin", "Adam", "Özil", "Otto");

        Assert.Equal(["Adam", "Ärztin", "Otto", "Özil", "van der Berg", "Zimmer"], Namen());
        Assert.Equal(["A", null, "O", null, "V", "Z"], _vm.Patientenliste.Select(z => z.Marke));
        Assert.Equal("AOVZ", string.Concat(_vm.Register.Where(r => r.HatPatienten).Select(r => r.Buchstabe)));
    }

    [Theory]
    [InlineData("mueller", "Müller")]
    [InlineData("muller", "Müller")]
    [InlineData("MÜLL", "Müller")]
    [InlineData("jose", "José")]
    [InlineData("strasse", "Straße")]
    [InlineData("a101", "José")]
    [InlineData("14.03.1982", "Straße")]
    [InlineData("müller max", "Müller")]
    public async Task Suche_Findet_Genau_Den_Einen_Und_Waehlt_Ihn_Aus(string suche, string erwartet)
    {
        await Bestand("Müller", "José", "Straße");

        _vm.Suchtext = suche;

        Assert.Equal([erwartet], Namen());
        Assert.Equal(erwartet, _vm.Auswahl?.Patient.Nn);
    }

    [Fact]
    public async Task Suche_Ohne_Treffer_Meldet_Sich_Und_Hebt_Auswahl_Auf()
    {
        await Bestand("Müller", "Adam");
        _vm.Auswahl = _vm.Patientenliste[0];

        _vm.Suchtext = "xyz";

        Assert.True(_vm.SucheOhneTreffer);
        Assert.False(_vm.BestandIstLeer);
        Assert.Null(_vm.Auswahl);
        Assert.Equal("0 von 2 Patienten", _vm.Anzahltext);
    }

    [Fact]
    public async Task Sortierung_ZuletztAngelegt_Zeigt_Neueste_Zuerst_Und_Behaelt_Auswahl()
    {
        await Bestand("Zimmer", "Adam", "Müller");
        _vm.Auswahl = _vm.Patientenliste.Single(z => z.Patient.Nn == "Zimmer");

        _vm.Sortierung = Sortierung.ZuletztAngelegt;

        Assert.Equal(["Müller", "Adam", "Zimmer"], Namen());
        Assert.All(_vm.Patientenliste, z => Assert.Null(z.Marke));
        Assert.Equal("Zimmer", _vm.Auswahl?.Patient.Nn);
    }


    // ---------- Anlegen und Bearbeiten ----------

    [Fact]
    public async Task Speichern_Legt_Patient_An_Waehlt_Ihn_Aus_Und_Leert_Die_Suche()
    {
        await Bestand("Adam", "Müller");
        _vm.Suchtext = "adam";
        _vm.NeuCommand.Execute(null);
        Ausfuellen("Anna-Lena", "O'Brien", "14.3.1985", "B1");

        await _vm.SpeichernCommand.ExecuteAsync(null);

        Assert.Null(_vm.Formular);
        Assert.Equal("O'Brien", _vm.Auswahl?.Patient.Nn);
        Assert.Equal(3, _vm.Patientenliste.Count);
        Assert.Equal("Anna-Lena O'Brien wurde angelegt.", _vm.Meldung);
    }

    [Fact]
    public async Task Speichern_Mit_Fehlern_Laesst_Formular_Offen_Und_Nennt_Alle_Fehler()
    {
        await Bestand();
        _vm.NeuCommand.Execute(null);
        Ausfuellen("M4x", "", "31.02.2000", " ");

        await _vm.SpeichernCommand.ExecuteAsync(null);

        var f = _vm.Formular!;
        Assert.All(
            [nameof(f.Vorname), nameof(f.Nachname), nameof(f.Geburtsdatum), nameof(f.Versichertennummer)],
            feld => Assert.Single(f.GetErrors(feld).Cast<string>()));
        Assert.Equal(nameof(f.Vorname), f.ErstesFehlerfeld);
        Assert.Empty(await _svc.LadeAsync());
    }

    [Fact]
    public async Task Speichern_Mit_Vergebener_Vnr_Nennt_Den_Inhaber_Am_Feld()
    {
        await Bestand("Müller");
        _vm.NeuCommand.Execute(null);
        Ausfuellen("Eva", "Beispiel", "14.03.1985", "a100");

        await _vm.SpeichernCommand.ExecuteAsync(null);

        var f = _vm.Formular!;
        Assert.Equal(["Bereits vergeben an Max Müller."], f.GetErrors(nameof(f.Versichertennummer)).Cast<string>());
        Assert.Null(_vm.Fehler);

        // Der Hinweis bleibt beim Verlassen des Feldes stehen und verschwindet mit einer anderen Nummer.
        f.FeldVerlassen(nameof(f.Versichertennummer));
        Assert.Equal(nameof(f.Versichertennummer), f.ErstesFehlerfeld);

        f.Versichertennummer = "B200";
        Assert.False(f.HasErrors);
    }

    [Fact]
    public async Task Bearbeiten_Speichert_Am_Bestehenden_Patienten()
    {
        await Bestand("Müller", "Adam");
        _vm.Auswahl = _vm.Patientenliste.Single(z => z.Patient.Nn == "Müller");
        int id = _vm.Auswahl.Id;
        _vm.BearbeitenCommand.Execute(null);
        Assert.Equal("14.03.1980", _vm.Formular!.Geburtsdatum);

        _vm.Formular.Nachname = "Meier";
        await _vm.SpeichernCommand.ExecuteAsync(null);

        Assert.Equal(["Adam", "Meier"], Namen());
        Assert.Equal(id, _vm.Auswahl?.Id);
    }

    [Fact]
    public async Task Abbrechen_Fragt_Nur_Bei_Geaenderten_Eingaben()
    {
        await Bestand();
        _vm.NeuCommand.Execute(null);
        await _vm.AbbrechenCommand.ExecuteAsync(null);
        Assert.Equal(0, _rueckfrage.Anzahl);
        Assert.Null(_vm.Formular);

        _vm.NeuCommand.Execute(null);
        _vm.Formular!.Vorname = "Max";
        _rueckfrage.Antwort = false;
        await _vm.AbbrechenCommand.ExecuteAsync(null);

        Assert.Equal(1, _rueckfrage.Anzahl);
        Assert.Equal("Max", _vm.Formular?.Vorname);
    }


    // ---------- Löschen ----------

    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 2)]
    public async Task Loeschen_Nur_Nach_Bestaetigung(bool antwort, int uebrig)
    {
        await Bestand("Müller", "Adam");
        _vm.Auswahl = _vm.Patientenliste[0];
        _rueckfrage.Antwort = antwort;

        await _vm.LoeschenCommand.ExecuteAsync(null);

        Assert.Equal(uebrig, (await _svc.LadeAsync()).Count);
        Assert.Equal(1, _rueckfrage.Anzahl);
    }

    [Fact]
    public async Task Befehle_Sind_Passend_Zum_Zustand_Gesperrt()
    {
        await Bestand("Müller");
        Assert.False(_vm.BearbeitenCommand.CanExecute(null));
        Assert.False(_vm.LoeschenCommand.CanExecute(null));

        _vm.Auswahl = _vm.Patientenliste[0];
        Assert.True(_vm.BearbeitenCommand.CanExecute(null));

        _vm.NeuCommand.Execute(null);
        Assert.False(_vm.NeuCommand.CanExecute(null));
        Assert.False(_vm.LoeschenCommand.CanExecute(null));
        Assert.True(_vm.SpeichernCommand.CanExecute(null));
    }

    [Fact]
    public async Task Datenbankfehler_Erscheint_Als_Meldung_Statt_Als_Absturz()
    {
        await Bestand("Müller");
        using (var cxt = _db.CreateDbContext())
        {
            cxt.Database.EnsureDeleted();
            Microsoft.EntityFrameworkCore.RelationalDatabaseFacadeExtensions
                .ExecuteSqlRaw(cxt.Database, "DROP TABLE IF EXISTS Patienten");
        }

        await _vm.PatientenLadenAsync();

        Assert.StartsWith("Die Patienten konnten nicht geladen werden.", _vm.Fehler);
    }


    // ---------- Formular ----------

    [Theory]
    [InlineData("14.03.1985", null)]
    [InlineData("14.3.1985", null)]
    [InlineData("14/03/1985", null)]
    [InlineData("14031985", null)]
    [InlineData("14.03.85", "Bitte als TT.MM.JJJJ eingeben, z. B. 14.03.1985.")]
    [InlineData("29.02.2023", "Bitte als TT.MM.JJJJ eingeben, z. B. 14.03.1985.")]
    [InlineData("14.03.1085", "Bitte das Jahr prüfen: 1085.")]
    [InlineData("14.03.9985", "Das Geburtsdatum liegt in der Zukunft.")]
    [InlineData("", "Bitte Geburtsdatum eingeben.")]
    public void Geburtsdatumseingabe_Prueft_Format_Und_Plausibilitaet(string eingabe, string? erwartet)
    {
        Assert.Equal(erwartet, Geburtsdatumseingabe.Pruefen(eingabe));
    }

    [Fact]
    public void Fehler_Erscheint_Erst_Beim_Verlassen_Und_Verschwindet_Bei_Korrektur()
    {
        var f = new PatientFormularVm();

        f.Vorname = "M4";
        Assert.False(f.HasErrors);

        f.FeldVerlassen(nameof(f.Vorname));
        Assert.True(f.HasErrors);

        f.Vorname = "Max";
        Assert.False(f.HasErrors);

        f.FeldVerlassen(nameof(f.Nachname));
        Assert.False(f.HasErrors);
    }
}
