using MedFlow.Daten;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MedFlow.Models;
using static Xunit.Assert;

namespace MedFlow.Tests;

public class PatientenverwaltungTests
{

    [Fact]

    public async Task TryAnlegen_Mit_Neuem_Patienten_Gibt_True_Zurueck()
    {
        using var conn = new SqliteConnection("Data Source=:memory:");

        conn.Open();

        var opt = new DbContextOptionsBuilder<MedFlowDbCxt>().UseSqlite(conn).Options;
        
        using var cxt = new MedFlowDbCxt(opt);

        cxt.Database.EnsureCreated();


        var vwt = new Patientenverwaltung(cxt);

        var p = new Patient("Tim", "Tom", new DateOnly(1986, 12, 02), "A123456789");

        bool ergebnis = await vwt.TryAnlegen(p);

        var patienten = await vwt.AlleAbrufen();

        True(ergebnis);

        Single(patienten);

        Equal("Tim", patienten[0].Vn);

        Equal("Tom", patienten[0].Nn);

       Equal(new DateOnly(1986, 12, 2), patienten[0].Gebdat);

        Equal("A123456789", patienten[0].Vnr);
    }


    [Fact]

    public async Task TryAnlegen_Mit_Bereits_Vorhandener_Versichertennummer_Gibt_False_Zurueck()
    {
        using var conn = new SqliteConnection("Data Source=:memory:");

        conn.Open();

        var options = new DbContextOptionsBuilder<MedFlowDbCxt>().UseSqlite(conn).Options;

        using var cxt = new MedFlowDbCxt(options);

        cxt.Database.EnsureCreated();

        // 1.Arrange
        var vwt = new Patientenverwaltung(cxt);

        var ep = new Patient("Max", "Min", new DateOnly(1986, 12, 02), "A123456789");

        var zp = new Patient("Max", "Min", new DateOnly(1986, 12, 02), "A123456789");

       await vwt.TryAnlegen(ep);

        // 2.Act
        bool ergebnis = await vwt.TryAnlegen(zp);

        // 3.Asssert
        False(ergebnis);

        Single(await vwt.AlleAbrufen());
    }

    [Fact]
    public async Task TryAnlegen_Mit_Null_Wirft_ArgumentNullException()
    {
        using var conn = new SqliteConnection("Data Source=:memory:");

        conn.Open();

        var opt = new DbContextOptionsBuilder<MedFlowDbCxt>().UseSqlite(conn).Options;

        using var cxt = new MedFlowDbCxt(opt);


        cxt.Database.EnsureCreated();
        // Arrange

        var vwt = new Patientenverwaltung(cxt);

        // Act & Assert

        await ThrowsAsync<ArgumentNullException>(

            async () => await vwt.TryAnlegen(null!)
         );
    }


    [Fact]

    public async Task 
    TryAnlegen_Mit_Gleicher_Versichertennummer_Aber_Anderer_Grossschreibung_Gibt_False_Zurueck()
    {
        using var conn = new SqliteConnection("Data Source=:memory:");

        conn.Open();

        var options = new DbContextOptionsBuilder<MedFlowDbCxt>().UseSqlite(conn).Options;

        using var cxt = new MedFlowDbCxt(options);

        cxt.Database.EnsureCreated();
        // Arrange
        var vwt = new Patientenverwaltung(cxt);

        var ep = new Patient("Max", "Mustermann", new DateOnly(1985, 3, 14), "A12345678");

        var zp = new Patient("Peter", "Muster", new DateOnly(1990, 5, 20), "a12345678");

        await vwt.TryAnlegen(ep);
        // Act

        bool erg = await vwt.TryAnlegen(zp);

        // Assert

        False(erg);

        Single(await vwt.AlleAbrufen());
    }
}
