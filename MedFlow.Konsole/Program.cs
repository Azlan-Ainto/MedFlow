using MedFlow.Daten;
using MedFlow.Models;
using Microsoft.EntityFrameworkCore;
using static System.Console;
using static System.Globalization.CultureInfo;
using System.Globalization;

namespace MedFlow.Konsole;

public class Program
{
   

    private const str Hinweis =

        "Erlaubt sind " +
        "Buchstaben, " +
        "Leerzeichen, " +
        "Bindestrich und " +
        "Apostroph.";


    static async Task Main(string[] args)
    {
        await using var db = new MedFlowDbCxt(Datenbank.Optionen(Datenbank.StandardPfad()));

        await db.Database.MigrateAsync();

        await MenueStarten(db);
    }


    private static async Task MenueStarten(MedFlowDbCxt dbContext)
    {
        Patientenverwaltung pvw = new(dbContext);

        bool weiter = true;

        while (weiter)
        {
            WriteLine("\n================================================================");
            WriteLine("*** MedFlow - Ihr CRM Profi für die Verwaltung von Patienten ***");
            WriteLine("=================================================================");
            WriteLine();

            WriteLine("1) Patient anlegen");
            WriteLine("2) Alle Patienten anzeigen");
            WriteLine("0) Beenden");
            WriteLine();
            Write("Auswahl: ");

            str? aw = ReadLine();

            switch (aw)
            {
                case "1":

                    await Anlegen(pvw);

                    break;

                case "2":

                    await Laden(pvw);

                    break;

                case "0":

                    WriteLine("Programm wird beendet.");

                    weiter = false;

                    break;

                default:

                    WriteLine("Ungültige Auswahl.");

                    break;
            }
        }
    }

    
    private static str Eingabe(str fn)
    {
        str? eg;

        do
        {
            Write($"Geben Sie {fn} ein:");

            eg = ReadLine();

            if (str.IsNullOrWhiteSpace(eg))
            {
                WriteLine("Die Eingabe darf nicht leer sein.");
            }
         

        } while (str.IsNullOrWhiteSpace(eg));

        return eg;
    }


    private static str Vn()
    {
        while (true)
        {
            str vn = Eingabe("Vorname");

            if (Patient.IstGueltigerName(vn))
            {
                return vn;
            }

            WriteLine(Hinweis);
        }
    }

    
    private static str Nn()
    {
        while (true)
        {
            str nn = Eingabe("Nachname");

            if (Patient.IstGueltigerName(nn))
                return nn;
            WriteLine(Hinweis);

        }
    }

   
    private static DaO Gebdat()
    {
        string[] f = { "dd.MM.yyyy", "dd/MM/yyyy" };

        while (true)
        {
            str gebdat = Eingabe("Geburtsdatum");


            bool istCorrect= DaO.TryParseExact(

                gebdat,
                f,
                InvariantCulture,
                DateTimeStyles.None,
                out DateOnly gdatum
             );


            if (istCorrect && Patient.IstGueltigesGebdat(gdatum))

                return gdatum;

            WriteLine($"Erlaubte Formate:{f[0]},{f[1]}");
        }
    }
    
    /// <summary>
    /// Legt einen neuen Patienten an: 
    /// liest Vorname, Nachname, Geburtsdatum und Versichertennummer ein, erstellt ein
    /// Patient-Objekt und versucht, es über die gegebene Patientenverwaltung zu speichern.
    /// </summary>
    /// <remarks>Führt Konsolenein- und
    /// -ausgaben durch und fängt ArgEx-Ausnahmen ab; 
    /// Erfolg bzw. Fehler werden auf der Konsole ausgegeben.</remarks>
    /// <param name="pvw">Die Patientenverwaltung, über die das neue Patient-Objekt angelegt wird.</param>

    
    private static async Task Anlegen(Patientenverwaltung pvw)
    {

        WriteLine("*** Patient anlegen ****");

        WriteLine();

        str vn = Vn();
        str nn = Nn();

        str vnr = Eingabe("VNR");

        DaO gebdat = Gebdat();

        try
        {
            Patient np = new(vn, nn, gebdat, vnr);


            var istrichtig = await pvw.TryAnlegen(np);

            if (istrichtig)
            {
                WriteLine("Patient wurde erfolgreich angelegt.");
            }
            else
            {
                WriteLine("... Der Patient wurde nicht angelegt! ...");
            }
        }
        catch (ArgEx ex)
        {
            WriteLine($"Fehler: {ex.Message}");
        }
    }


    /// <summary>
    /// Lädt die Patienten aus der angegebenen Patientenverwaltung asynchron und gibt sie in der Konsole aus.
    /// </summary>
    /// <remarks>Bei leerer Liste erfolgt keine
    /// Ausgabe; Ausnahmen werden nicht behandelt.</remarks>
    /// <param name="pvw">Die Patientenverwaltung, aus der die Patientendaten abgerufen werden.</param>
    
    private static async Task Laden(Patientenverwaltung pvw)
    {
        WriteLine("*** In der Liste existieren folgende Patienten: ***");

        var pliste = await pvw.AlleAbrufen();

        if (pliste.Count == 0)

            return;

        foreach (var p in pliste)
        {
            WriteLine("\n" + p);
        }

    }
}
