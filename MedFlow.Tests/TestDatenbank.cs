using MedFlow.Daten;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace MedFlow.Tests;

/// <summary>
/// SQLite im Arbeitsspeicher mit dem Schema aus den echten Migrationen.
/// Die Datenbank lebt, solange die Verbindung offen ist.
/// </summary>
public sealed class TestDatenbank : IDbContextFactory<MedFlowDbCxt>, IDisposable
{
    private readonly SqliteConnection _verbindung = new("Data Source=:memory:");

    public TestDatenbank()
    {
        _verbindung.Open();

        using var cxt = CreateDbContext();
        cxt.Database.Migrate();
    }

    public MedFlowDbCxt CreateDbContext()
    {
        return new MedFlowDbCxt(
            new DbContextOptionsBuilder<MedFlowDbCxt>().UseSqlite(_verbindung).Options);
    }

    public void Dispose() => _verbindung.Dispose();
}
