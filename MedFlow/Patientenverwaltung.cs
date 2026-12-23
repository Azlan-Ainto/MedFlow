using MedFlow.Daten;
using MedFlow.Models;
using Microsoft.EntityFrameworkCore;

namespace MedFlow;

public class Patientenverwaltung
{
    private readonly MedFlowDbCxt _dbCxt;


    public Patientenverwaltung(MedFlowDbCxt dbCxt)
    {
        _dbCxt = dbCxt;
    }


    public async Task<bool> TryAnlegen(Patient pat)
    {
        ArgumentNullException.ThrowIfNull(pat);

        bool pExist = await _dbCxt.Patienten.AnyAsync(p => p.Vnr == pat.Vnr);

        if (pExist)

            return false;

        await 
            _dbCxt.Patienten.AddAsync(pat);

        await 
            _dbCxt.SaveChangesAsync();

        return true;
    }

    public async Task<List<Patient>> AlleAbrufen()
    {
        var plst = await  
            
            _dbCxt.Patienten.ToListAsync();

        return  plst;
    }
}
