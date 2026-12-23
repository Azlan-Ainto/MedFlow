using MedFlow.Models;

namespace MedFlow.Repositories;

public interface IPatientRepo
{
    /// <summary>
    /// Lädt asynchron alle Patienten und 
    /// gibt sie als schreibgeschützte Liste zurück.
    /// </summary>
    /// <returns>
    /// Ein Task, dessen Ergebnis eine IReadOnlyList<Patient> 
    /// mit allen geladenen Patienten ist.
    /// </returns>
    
    Task<IReadOnlyList<Patient>> LadeAsync();


    /// <summary>
    /// Lädt asynchron einen Patienten 
    /// anhand der angegebenen ID.
    /// </summary>
    /// <param name="id">
    /// Die ID des Patienten.
    /// </param>
    /// <returns>
    /// Ein Task, dessen Ergebnis den gefundenen Patienten enthält; 
    /// null, falls kein Patient mit der angegebenen ID
    /// vorhanden ist.
    /// </returns>

    Task<Patient?> LadeIdAsync(int id);


    /// <summary>
    /// Legt asynchron einen neuen Patientendatensatz an und 
    /// gibt das erstellte Patient-Objekt zurück.
    /// </summary>
    /// <remarks>
    /// Löst eine VnrVergebenException aus, wenn die Versichertennummer
    /// bereits vergeben ist.
    /// </remarks>
    /// <param name="p">
    /// Zu erstellendes Patient-Objekt.
    /// </param>
    /// <returns>
    /// Ein Task, der das erstellte Patient-Objekt enthält.
    /// </returns>

    Task<Patient> AnlegenAsync(Patient p);


    /// <summary>
    /// Aktualisiert asynchron die Daten eines Patienten 
    /// in der zugrunde liegenden Datenquelle.
    /// </summary>
    /// <param name="p">
    /// Patient mit den zu aktualisierenden Daten.
    /// </param>
    /// <returns>
    /// Ein Task, der den Abschluss der asynchronen Operation repräsentiert.
    /// </returns>


    Task AktualisierenAsync(Patient p);

    /// <summary>
    /// Löscht einen Patienten asynchron aus der Datenquelle.
    /// </summary>
    /// <remarks>
    /// Löst eine ArgumentNullException aus, wenn patient null ist.
    /// </remarks>
    /// <param name="p">
    /// Zu löschender Patient; darf nicht null sein.
    /// </param>
    /// <returns>
    /// Ein Task, der den Abschluss der asynchronen Löschoperation anzeigt.
    /// </returns>

    Task LoeschenAsync(Patient p);

    /// <summary>
    /// Prüft asynchron, ob die angegebene 
    /// Versicherungsnummer (VNR) vorhanden ist.
    /// </summary>
    /// <param name="vnr">
    /// Zu prüfende Versicherungsnummer (VNR).</param>
    /// <param name="ausserId">
    /// Id eines Patienten, der bei der Prüfung nicht mitzählt. Wird beim Ändern
    /// gebraucht, damit ein Patient seine eigene Nummer behalten darf.</param>
    /// <returns>Ein Task, der true liefert, 
    /// wenn die VNR vorhanden ist; 
    /// andernfalls false.</returns>

    Task<bool> IstExistentVnrAsync(str vnr, int? ausserId = null);


}
