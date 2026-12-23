using MedFlow.Models;

namespace MedFlow.Services;


public interface IPatientSvc
{

    /// <summary>
    /// Legt asynchron einen neuen Patienten an.
    /// </summary>
    /// <param name="vn">Vorname des Patienten.</param>
    /// <param name="nn">Nachname des Patienten.</param>
    /// <param name="gebdat">Geburtsdatum des Patienten.</param>
    /// <param name="vnr">
    /// Versicherungs- oder Identifikationsnummer des Patienten.
    /// </param>
    /// <returns>
    /// Ein Task, der den angelegten Patienten zurückgibt.
    /// </returns>

    Task<Patient> AnlegenAsync(str vn,str nn,DaO gebdat,str vnr);


    /// <summary>
    /// Gibt asynchron alle Patienten als schreibgeschützte Liste zurück.
    /// </summary>
    /// <returns>
    /// Ein Task, dessen Ergebnis eine IReadOnlyList<Patient> 
    /// mit allen gefundenen Patienten ist.
    /// </returns>

    Task<IReadOnlyList<Patient>> LadeAsync();


    /// <summary>
    /// Aktualisiert asynchron die Daten eines vorhandenen Patienten.
    /// </summary>
    /// <param name="id">Eindeutige Kennung des Patienten.</param>
    /// <param name="vn">Vorname des Patienten.</param>
    /// <param name="nn">Nachname des Patienten.</param>
    /// <param name="gebdat">Geburtsdatum des Patienten.</param>
    /// <param name="vnr">Versicherungsnummer des Patienten.</param>
    /// <returns>Ein Task, dessen Ergebnis der geänderte Patient ist.</returns>

    Task<Patient> AendernAsync(int id,str vn,str nn,DaO gebdat,str vnr);


    /// <summary>
    /// Löscht einen Patienten endgültig.
    /// </summary>
    /// <param name="p">Zu löschender Patient.</param>

    Task LoeschenAsync(Patient p);

}
