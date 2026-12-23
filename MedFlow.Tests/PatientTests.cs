using MedFlow.Models;
using static Xunit.Assert;

namespace MedFlow.Tests;

public class PatientTests
{
    [Fact]

    public void Konstruktor_Mit_Gueltigen_Daten_Setzt_Eigenschaften()
    {
        var p = new Patient("Max","Min", new DateOnly(1985, 3, 14), "A12");

        Equal("Max", p.Vn);

        Equal("Min", p.Nn);

        Equal(new DateOnly(1985, 3, 14), p.Gebdat);

        Equal("A12", p.Vnr);
    }

    [Fact]

    public void Konstruktor_Mit_Leerem_Vornamen_Wirft_ArgumentException()
    {
        Throws<ArgumentException>(
            () => new Patient(
                "",
                "Min",
                new DateOnly(1985, 3, 14), "A12"));
    }

    [Fact]

    public void Konstruktor_Mit_Leerer_Versichertennummer_Wirft_ArgumentException()
    {
        Throws<ArgumentException>(
            () => new Patient(
                "Max",
                "Min",
                new DateOnly(1985, 3, 14),
                ""
             )
        );
    }


    [Fact]
    public void Konstruktor_Mit_Geburtsdatum_In_Der_Zukunft_Wirft_ArgumentOutOfRangeException()
    {
        var gdatum = DateOnly.FromDateTime(DateTime.Today).AddDays(1);

        var exception = Throws<ArgumentOutOfRangeException>(

            () => new Patient(
                "Max",
                "Min",
                gdatum,
                "A12")
            );

        Equal("geburtsdatum", exception.ParamName);
    }

    [Fact]
    public void Konstruktor_Mit_Leerem_Nachnamen_Wirft_ArgumentException()
    {
        Throws<ArgumentException>(
            () => new Patient(
                "Max",
                "",
                new DateOnly(1985, 3, 14), "A12"));
    }


    [Fact]

    public void Konstruktor_Mit_Nur_Leerzeichen_Im_Vornamen_Wirft_ArgumentException()
    {
        Throws<ArgumentException>(
            () => new Patient(
                "   ",
                "Min",
                new DateOnly(1985, 3, 14),
                "A12"));
    }

    [Theory]
    [InlineData("Anna-Lena")]
    [InlineData("O'Brien")]
    [InlineData("van der Berg")]

    public void Konstruktor_Mit_Gueltigem_Vornamen_Legt_Patient_An(string vn)
    {
        var p = new Patient(vn, "Min", new DateOnly(2001, 1, 1), "A12344");

        Equal(vn, p.Vn);
    }

    [Theory]
    [InlineData("-")]
    [InlineData("1Max")]
    [InlineData("'")]
    [InlineData("____")]
    [InlineData("---")]
    [InlineData("M*ax")]
    [InlineData("M_ax")]
    public void Konstruktor_Mit_Ungueltigem_Vornamen_Wirft_ArgumentException(string vn)
    {

        var ex = Throws<ArgumentException>(

            () => new Patient(
                vn,
                "Min",
                new DateOnly(2001, 1, 1),
                "A12344")
         );

        Equal("vorname", ex.ParamName);

    }


    [Theory]
    [InlineData("-")]
    [InlineData("1Fax")]
    [InlineData("'")]
    [InlineData("____")]
    [InlineData("---")]
    [InlineData("F*ax")]
    [InlineData("F_ax")]

    public void Konstruktor_Mit_Ungueltigem_Nachnamen_Wirft_ArgumentException(string nn)
    {
        var exception = Assert.Throws<ArgumentException>(
            () => new Patient(
               "Max",
               nn,
                new DateOnly(2005, 5, 5),
               "A12344"));
        Equal("nachname", exception.ParamName);
    }


    [Theory]
    [InlineData("Müller")]
    [InlineData("José")]
    [InlineData("Max Müller")]
    [InlineData("José-Maria")]

    public void Ist_Gueltiger_Name_Mit_Sonderzeichen_Liefert_True(string n)
    {
        bool erge = Patient.IstGueltigerName(n);

        True(erge);
    }



    [Fact]
    public void Konstruktor_Mit_Fuehrenden_Und_Nachfolgenden_Leerzeichen_Speichert_Getrimmte_Werte()
    {
        // Arrange
        string vn = "  Adam  ";

        string nn = "  Anton  ";

        string vnr = "  A12345678   ";

        DateOnly gdat = new(2001, 1, 1);

        // Act
        var patient = new Patient(vn,nn,gdat,vnr);

        // Assert
        Equal("Adam", patient.Vn);

        Equal("Anton", patient.Nn);

        Equal("A12345678", patient.Vnr);

        Equal(new DateOnly(2001, 1, 1), patient.Gebdat);
    }
}

