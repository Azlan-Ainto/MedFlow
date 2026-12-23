using MedFlow.Daten;
using MedFlow.Models;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace MedFlow.Repositories;

/// <remarks>
/// Jede Operation öffnet einen eigenen, kurzlebigen DbContext. Eine
/// Desktop-Anwendung läuft stundenlang; ein einzelner Kontext würde in dieser
/// Zeit alle Objekte festhalten und veraltete Stände liefern.
/// </remarks>
public class PatientRepo : IPatientRepo
{
    private const int SqliteConstraintUnique = 2067;

    private readonly IDbContextFactory<MedFlowDbCxt> _fabrik;



    public PatientRepo(IDbContextFactory<MedFlowDbCxt> fabrik)
    {
        _fabrik = fabrik;
    }


    public async Task AktualisierenAsync(Patient p)
    {
        await using var cxt = await _fabrik.CreateDbContextAsync();

        cxt.Patienten.Update(p);

        await SpeichernAsync(cxt, p.Vnr);
    }


    public async Task<Patient> AnlegenAsync(Patient p)
    {
        await using var cxt = await _fabrik.CreateDbContextAsync();

        cxt.Patienten.Add(p);

        await SpeichernAsync(cxt, p.Vnr);

        return p;
    }


    /// <summary>
    /// Speichert und übersetzt eine Verletzung des eindeutigen Index in eine
    /// fachliche Ausnahme. Der Index ist die letzte Instanz, falls zwischen
    /// Vorprüfung und Speichern jemand dieselbe Nummer vergeben hat.
    /// </summary>
    private static async Task SpeichernAsync(MedFlowDbCxt cxt, str vnr)
    {
        try
        {
            await cxt.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is SqliteException { SqliteExtendedErrorCode: SqliteConstraintUnique })
        {
            throw new VnrVergebenException(vnr, ex);
        }
    }


    /// <summary>
    /// Gibt an, ob die angegebene Versichertennummer in der Datenbank vorhanden ist.
    /// </summary>
    /// <remarks>
    /// Groß- und Kleinschreibung spielt keine Rolle: Die Spalte ist in
    /// MedFlowDbCxt mit der Kollation NOCASE angelegt.
    /// </remarks>
    /// <param name="vnr">
    /// Versichertennummer, die geprüft wird. Führende und 
    /// nachfolgende Leerzeichen werden vor der Prüfung entfernt.
    /// </param>
    /// <param name="ausserId">Id, die bei der Prüfung nicht mitzählt.</param>
    /// <returns>
    /// true, wenn die bereinigte VNR in der Datenbank gefunden wurde; 
    /// andernfalls false.</returns>

    public async Task<bool> IstExistentVnrAsync(str vnr, int? ausserId = null)
    {
        // versichertennummer bereinigen

        str v = vnr.Trim();

        // prüft, ob die bereinigte VNR in der DB vorhanden ist

        await using var cxt = await _fabrik.CreateDbContextAsync();

        return await cxt.Patienten.AnyAsync(p => p.Vnr == v && p.Id != ausserId);
    }

    /// <summary>
    /// Lädt asynchron alle Patienten aus dem DbContext, 
    /// geordnet nach Nachname (Nn) und Vorname (Vn).
    /// </summary>
    /// <remarks>
    /// Die Abfrage wird ohne Tracking ausgeführt (AsNoTracking) und 
    /// gegen die Datenbank des DbContext ausgeführt.
    /// </remarks>
    /// <returns>
    /// Eine Task, deren Ergebnis eine schreibgeschützte Auflistung von 
    /// Patient-Objekten ist, geordnet nach Nachname
    /// und Vorname.</returns>

    public async Task<IReadOnlyList<Patient>> LadeAsync()
    {
        await using var cxt = await _fabrik.CreateDbContextAsync();

        return await
            cxt.Patienten
            .AsNoTracking()
            .OrderBy(p => p.Nn)
            .ThenBy(p => p.Vn)
            .ToListAsync();
    }

    /// <summary>
    /// Ruft asynchron einen Patienten anhand der angegebenen Id ab.
    /// </summary>
    /// <param name="id">
    /// Die Id des gesuchten Patienten.
    /// </param>
    /// <returns>
    /// Das Patient-Objekt oder null, 
    /// wenn kein Patient mit der angegebenen Id gefunden wurde.
    /// </returns>

    public async Task<Patient?> LadeIdAsync(int id)
    {
        await using var cxt = await _fabrik.CreateDbContextAsync();

        return await 
            cxt.Patienten
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id);

    }


    /// <summary>
    /// Löscht den angegebenen Patienten asynchron aus der Datenbank.
    /// </summary>
    /// <remarks>
    /// Ist der Datensatz schon weg, ist das gewünschte Ergebnis erreicht
    /// und es gibt keinen Fehler.
    /// </remarks>
    /// <param name="p">
    /// Der zu entfernende Patient.
    /// </param>
    /// <returns>
    /// Ein Task, der den asynchronen Vorgang repräsentiert.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// Wird ausgelöst, wenn der übergebene Patient null ist.
    /// </exception>

    public async Task LoeschenAsync(Patient p)
    {
        ArgumentNullException.ThrowIfNull(p);

        await using var cxt = await _fabrik.CreateDbContextAsync();

        await cxt.Patienten.Where(x => x.Id == p.Id).ExecuteDeleteAsync();
    }
}
