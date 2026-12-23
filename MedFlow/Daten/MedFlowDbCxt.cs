
using Microsoft.EntityFrameworkCore;
using MedFlow.Models;

namespace MedFlow.Daten;

public class MedFlowDbCxt: DbContext
{
    public DbSet<Patient> Patienten => Set<Patient>();



    public MedFlowDbCxt(DbContextOptions<MedFlowDbCxt> opt): base(opt)
    {
    }


    protected override void OnModelCreating(ModelBuilder mb)
    {
        mb.Entity<Patient>(
             p => {
                 p.HasKey(p => p.Id);
                 p.Property(p => p.Vn).HasColumnName("Vorname").IsRequired();
                 p.Property(p => p.Nn).HasColumnName("Nachname").IsRequired();
                 p.Property(p => p.Gebdat).HasColumnName("Geburtsdatum").IsRequired();

                 // NOCASE: 'A123' und 'a123' gelten beim Vergleich und im
                 // eindeutigen Index als dieselbe Versichertennummer.
                 p.Property(p => p.Vnr).HasColumnName("Versichertennummer")
                                       .UseCollation("NOCASE")
                                       .IsRequired();
                 p.HasIndex(p => p.Vnr).IsUnique();
             }             
        );       
         
    }   
}


