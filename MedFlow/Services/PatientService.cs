using MedFlow.Models;
using MedFlow.Repositories;


namespace MedFlow.Services;

public class PatientSvc : IPatientSvc
{
    private readonly IPatientRepo _pr;


    public PatientSvc(IPatientRepo r)
    {
        _pr = r;
    }

    /// <summary>Legt einen neuen Patienten an.</summary>
    /// <param name="vn">Vorname</param>
    /// <param name="nn">Nachname</param>
    /// <param name="gb">geburtsdatum</param>
    /// <param name="vnr">versichertennummer</param>
    /// <returns>Der gespeicherte Patient samt vergebener Id.</returns>
    /// <exception cref="ArgEx">Ein Wert verletzt die Regeln in Patient.</exception>
    /// <exception cref="VnrVergebenException">Die Versichertennummer ist schon vergeben.</exception>
    
    public async Task<Patient> AnlegenAsync(str vn, str nn,DaO gb,str vnr)
    {
        // Der Konstruktor validiert. Erst danach lohnt sich der Blick in die Datenbank.

        var p = new Patient(vn, nn, gb, vnr);

        await VnrMussFreiSeinAsync(p);

        return await _pr.AnlegenAsync(p);
    }

    /// <summary>
    /// Lädt asynchron alle Patienten.
    /// </summary>
    /// <remarks>
    /// Leitet den Aufruf an das zugrunde liegende Patienten-Repository weiter.
    /// </remarks>
    /// <returns>
    /// Ein Task, dessen Ergebnis eine schreibgeschützte Liste von Patient-Objekten ist.
    /// </returns>
    public async Task<IReadOnlyList<Patient>> LadeAsync()
    {
        return await _pr.LadeAsync();
    }


    /// <summary>
    /// Aktualisiert asynchron einen Patienten mit den angegebenen Daten.
    /// </summary>
    /// <param name="id">Identifikator des zu aktualisierenden Patienten.</param>
    /// <param name="vn">Vorname des Patienten.</param>
    /// <param name="nn">Nachname des Patienten.</param>
    /// <param name="gb">Geburtsdatum des Patienten.</param>
    /// <param name="vnr">Versicherungsnummer des Patienten.</param>
    /// <returns>Der geänderte Patient.</returns>
    /// <exception cref="ArgEx">Ein Wert verletzt die Regeln in Patient.</exception>
    /// <exception cref="VnrVergebenException">Die Versichertennummer gehört einem anderen Patienten.</exception>
    /// <exception cref="InvalidOpEx">Den Patienten gibt es nicht mehr.</exception>
    public async Task<Patient> AendernAsync(int id,str vn,str nn,DaO gb,str vnr)
    {
        var p = await _pr.LadeIdAsync(id)
            ?? throw new InvalidOpEx("Der Patient ist nicht mehr vorhanden.");

        p.Aendern(vn, nn, gb, vnr);

        await VnrMussFreiSeinAsync(p);

        await _pr.AktualisierenAsync(p);

        return p;
    }


    public Task LoeschenAsync(Patient p)
    {
        return _pr.LoeschenAsync(p);
    }


    private async Task VnrMussFreiSeinAsync(Patient p)
    {
        // Ein neuer Patient hat die Id 0, die in der Datenbank nie vorkommt.

        if (await _pr.IstExistentVnrAsync(p.Vnr, ausserId: p.Id))
        {
            throw new VnrVergebenException(p.Vnr);
        }
    }


}
