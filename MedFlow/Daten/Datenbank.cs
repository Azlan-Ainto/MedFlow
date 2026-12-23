using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace MedFlow.Daten;

/// <summary>
/// Kennt den Speicherort der Datenbank und baut daraus die EF-Core-Optionen.
/// </summary>
public static class Datenbank
{
    public const string UmgebungsvariableDatei = "MEDFLOW_DB";

    /// <summary>
    /// Datei im lokalen Benutzerprofil. Ein relativer Pfad würde je nach
    /// Startordner jedes Mal eine andere, leere Datenbank anlegen.
    /// Mit der Umgebungsvariable MEDFLOW_DB lässt sich eine andere Datei wählen.
    /// </summary>
    public static string StandardPfad()
    {
        string? gewaehlt = Environment.GetEnvironmentVariable(UmgebungsvariableDatei);

        if (!string.IsNullOrWhiteSpace(gewaehlt))
        {
            return Path.GetFullPath(gewaehlt);
        }

        return Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "MedFlow",
            "medflow.db");
    }

    public static DbContextOptions<MedFlowDbCxt> Optionen(string pfad)
    {
        var bauer = new DbContextOptionsBuilder<MedFlowDbCxt>();
        Konfigurieren(bauer, pfad);
        return bauer.Options;
    }

    public static void Konfigurieren(DbContextOptionsBuilder bauer, string pfad)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(pfad)!);

        bauer.UseSqlite(new SqliteConnectionStringBuilder { DataSource = pfad }.ToString());
    }
}

/// <summary>
/// Wird nur vom Werkzeug „dotnet ef“ verwendet, um Migrationen zu erzeugen.
/// </summary>
public class MedFlowDbCxtFabrik : IDesignTimeDbContextFactory<MedFlowDbCxt>
{
    public MedFlowDbCxt CreateDbContext(string[] args)
    {
        return new MedFlowDbCxt(
            new DbContextOptionsBuilder<MedFlowDbCxt>().UseSqlite("Data Source=:memory:").Options);
    }
}
