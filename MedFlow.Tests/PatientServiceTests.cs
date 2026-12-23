using MedFlow.Models;
using MedFlow.Repositories;
using MedFlow.Services;

namespace MedFlow.Tests;

public sealed class PatientServiceTests : IDisposable
{
    private static readonly DateOnly Geburt = new(1985, 3, 14);

    private readonly TestDatenbank _db = new();
    private readonly PatientRepo _repo;
    private readonly PatientSvc _svc;

    public PatientServiceTests()
    {
        _repo = new PatientRepo(_db);
        _svc = new PatientSvc(_repo);
    }

    public void Dispose() => _db.Dispose();


    [Fact]
    public async Task AnlegenAsync_Speichert_Patient_Dauerhaft()
    {
        var angelegt = await _svc.AnlegenAsync("Max", "Muster", Geburt, "A123");

        var geladen = Assert.Single(await _svc.LadeAsync());
        Assert.True(angelegt.Id > 0);
        Assert.Equal(angelegt.Id, geladen.Id);
        Assert.Equal(("Max", "Muster", Geburt, "A123"), (geladen.Vn, geladen.Nn, geladen.Gebdat, geladen.Vnr));
    }

    [Theory]
    [InlineData("A123")]
    [InlineData("a123")]
    [InlineData("  A123 ")]
    public async Task AnlegenAsync_Mit_Vergebener_Vnr_Wirft_Und_Speichert_Nichts(string vnr)
    {
        await _svc.AnlegenAsync("Max", "Muster", Geburt, "A123");

        await Assert.ThrowsAsync<VnrVergebenException>(
            () => _svc.AnlegenAsync("Eva", "Beispiel", Geburt, vnr));

        Assert.Single(await _svc.LadeAsync());
    }

    [Fact]
    public async Task Repo_Uebersetzt_Verletzten_Index_In_VnrVergebenException()
    {
        // Umgeht die Vorprüfung im Service: Der Index muss allein standhalten.
        await _repo.AnlegenAsync(new Patient("Max", "Muster", Geburt, "A123"));

        await Assert.ThrowsAsync<VnrVergebenException>(
            () => _repo.AnlegenAsync(new Patient("Eva", "Beispiel", Geburt, "a123")));
    }

    [Fact]
    public async Task AendernAsync_Aendert_Den_Datensatz_Statt_Einen_Neuen_Anzulegen()
    {
        var p = await _svc.AnlegenAsync("Max", "Muster", Geburt, "A123");

        await _svc.AendernAsync(p.Id, "Max", "Neumann", new DateOnly(1986, 1, 2), "B456");

        var geladen = Assert.Single(await _svc.LadeAsync());
        Assert.Equal(p.Id, geladen.Id);
        Assert.Equal(("Neumann", "B456"), (geladen.Nn, geladen.Vnr));
        Assert.Equal(new DateOnly(1986, 1, 2), geladen.Gebdat);
    }

    [Fact]
    public async Task AendernAsync_Darf_Die_Eigene_Vnr_Behalten()
    {
        var p = await _svc.AnlegenAsync("Max", "Muster", Geburt, "A123");

        await _svc.AendernAsync(p.Id, "Moritz", "Muster", Geburt, "a123");

        Assert.Equal("Moritz", Assert.Single(await _svc.LadeAsync()).Vn);
    }

    [Fact]
    public async Task AendernAsync_Auf_Fremde_Vnr_Wirft_Und_Aendert_Nichts()
    {
        await _svc.AnlegenAsync("Max", "Muster", Geburt, "A123");
        var eva = await _svc.AnlegenAsync("Eva", "Beispiel", Geburt, "B456");

        await Assert.ThrowsAsync<VnrVergebenException>(
            () => _svc.AendernAsync(eva.Id, "Eva", "Beispiel", Geburt, "A123"));

        Assert.Equal("B456", (await _repo.LadeIdAsync(eva.Id))!.Vnr);
    }

    [Fact]
    public async Task AendernAsync_Mit_Unbekannter_Id_Wirft_InvalidOperationException()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _svc.AendernAsync(99, "Max", "Muster", Geburt, "A123"));
    }

    [Fact]
    public async Task LoeschenAsync_Entfernt_Nur_Den_Einen_Patienten_Und_Ist_Wiederholbar()
    {
        var max = await _svc.AnlegenAsync("Max", "Muster", Geburt, "A123");
        await _svc.AnlegenAsync("Eva", "Beispiel", Geburt, "B456");

        await _svc.LoeschenAsync(max);
        await _svc.LoeschenAsync(max);

        Assert.Equal("Eva", Assert.Single(await _svc.LadeAsync()).Vn);
    }


    [Theory]
    [InlineData("1985-03-14", "2026-03-13", 40)]
    [InlineData("1985-03-14", "2026-03-14", 41)]
    [InlineData("2004-02-29", "2025-02-28", 20)]
    [InlineData("2004-02-29", "2025-03-01", 21)]
    [InlineData("2026-12-23", "2026-12-23", 0)]
    public void AlterAm_Zaehlt_Vollendete_Lebensjahre(string geburt, string stichtag, int erwartet)
    {
        var p = new Patient("Max", "Muster", DateOnly.Parse(geburt), "A123");

        Assert.Equal(erwartet, p.AlterAm(DateOnly.Parse(stichtag)));
    }

    [Fact]
    public void Aendern_Mit_Ungueltigem_Wert_Laesst_Patient_Unveraendert()
    {
        var p = new Patient("Max", "Muster", Geburt, "A123");

        Assert.Throws<ArgumentException>(() => p.Aendern("Eva", "Be1spiel", Geburt, "B456"));

        Assert.Equal(("Max", "Muster", "A123"), (p.Vn, p.Nn, p.Vnr));
    }
}
