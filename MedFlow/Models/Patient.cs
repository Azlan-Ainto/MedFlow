using System.ComponentModel.DataAnnotations;

namespace MedFlow.Models;

public class Patient
{
    [Key]
    public int Id { get; set; }

    /// <summary> Vorname </summary>
    
    public str Vn { get; private set; } = str.Empty;

    /// <summary> Nachname </summary>
    
    public str Nn { get; private set; } = str.Empty;

    /// <summary>Versichertennummer</summary>
    
    public str Vnr { get; private set; } = str.Empty;

    /// <summary>Geburtsdatum</summary>
    /// 
    public DaO Gebdat { get; private set; }



    /// <summary>
    /// Nur für Entity Framework Core. Privat, damit niemand sonst einen
    /// Patienten ohne Validierung erzeugen kann.
    /// </summary>
    private Patient(){ }

    public Patient(str vorname,str nachname,DaO geburtsdatum,str versichertennummer)
    {
        Aendern(vorname, nachname, geburtsdatum, versichertennummer);
    }


    /// <summary>
    /// Übernimmt neue Stammdaten. Es gelten dieselben Regeln wie beim Anlegen;
    /// ist ein Wert ungültig, bleibt der Patient unverändert.
    /// </summary>
    public void Aendern(str vorname,str nachname,DaO geburtsdatum,str versichertennummer)
    {
        ArgEx.ThrowIfNullOrWhiteSpace(vorname);
        ArgEx.ThrowIfNullOrWhiteSpace(nachname);
        ArgEx.ThrowIfNullOrWhiteSpace(versichertennummer);

        if (!IstGueltigerName(vorname))
        {
            throw new 
                ArgEx("Der Vorname enthält ungültige Zeichen.",nameof(vorname));

        }

        if (!IstGueltigerName(nachname))
        {
            throw new 
                ArgEx("Der Nachname enthält ungültige Zeichen.",nameof(nachname));
        }


        if (!IstGueltigesGebdat(geburtsdatum))
        {
            throw new 
                ArgOOfREx(
                
                    nameof(geburtsdatum), 
                    geburtsdatum,
                    "Das Geburtsdatum darf nicht in der Zukunft liegen."
                );
        }

        Vn = vorname.Trim();
        Nn = nachname.Trim();
        Vnr = versichertennummer.Trim();
        Gebdat = geburtsdatum;
    }


    /// <summary>
    /// Berechnet das Alter in vollendeten Lebensjahren am angegebenen Tag.
    /// </summary>
    public int AlterAm(DaO stichtag)
    {
        int alter = stichtag.Year - Gebdat.Year;

        // Monat und Tag vergleichen statt AddYears: Wer am 29.02. geboren ist,
        // wird in Jahren ohne Schalttag erst am 01.03. ein Jahr älter.
        if ((stichtag.Month, stichtag.Day).CompareTo((Gebdat.Month, Gebdat.Day)) < 0)
        {
            alter--;
        }

        return alter;
    }

    /// <summary>
    /// Prüft, ob ein Name nicht null oder nur Leerzeichen ist, 
    /// mindestens einen Buchstaben enthält und nur Buchstaben,
    /// Leerzeichen, Bindestriche oder Apostrophe verwendet.
    /// </summary>
    /// <remarks>Verwendet char.IsLetter zur Erkennung von Buchstaben (unterstützt Unicode-Zeichensätze).
    /// Ziffern und sonstige Satzzeichen sind nicht erlaubt.</remarks>
    /// <param name="name">Zu prüfender Name.</param>
    /// <returns>
    /// true, wenn der Name nicht null oder nur Leerzeichen ist, 
    /// mindestens einen Buchstaben enthält und ausschließlich
    /// Buchstaben, Leerzeichen, Bindestriche oder Apostrophe enthält; 
    /// andernfalls false.</returns>

    public static bool IstGueltigerName(str name)
    {
        return
            !str.IsNullOrWhiteSpace(name) &&
            name.Any(char.IsLetter) &&
            name.All(
               c =>
               char.IsLetter(c) ||
               c == ' ' ||
               c == '-' ||
               c == '\''
            );
    }


    /// <summary>
    /// Prüft, ob das übergebene Geburtsdatum nicht in der Zukunft liegt.
    /// </summary>
    /// <param name="gebdat">Zu prüfendes Geburtsdatum.</param>
    /// <returns>
    /// true, wenn das Datum nicht in der Zukunft liegt; andernfalls false.
    /// </returns>
    
    
    public static bool IstGueltigesGebdat(DaO gebdat)
    {
        DaO heute = DaO.FromDateTime(DaT.Today);

        if (gebdat > heute)
        {
            return false;
        }

        return true;
    }

    
    public override str ToString()
    {
        return  $"{Nn},{Vn}| geb. {Gebdat:dd.MM.yyyy} |Vnr: {Vnr}";
    }
}