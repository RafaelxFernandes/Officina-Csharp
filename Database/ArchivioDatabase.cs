using Microsoft.EntityFrameworkCore;
using Officina.Archivio;
using Officina.Veicoli;

namespace Officina.Database;

// Stessa interfaccia di ArchivioVeicoli (file JSON): chi la usa, come Accettazione, non vede differenze
public class ArchivioDatabase : IArchivioVeicoli
{
    // Non un DbContext, ma la FABBRICA: l'archivio è un singleton, mentre un DbContext deve vivere poco.
    // Ogni operazione apre il suo contesto e lo chiude alla fine
    private readonly IDbContextFactory<OfficinaDbContext> _fabbrica;

    public ArchivioDatabase(IDbContextFactory<OfficinaDbContext> fabbrica)
    {
        _fabbrica = fabbrica;
    }

    public async Task<List<Veicolo>> CaricaAsync()
    {
        await using var db = await _fabbrica.CreateDbContextAsync();

        // AsNoTracking: sola lettura, EF Core non deve tenere traccia delle modifiche
        return await db.Veicoli.AsNoTracking().ToListAsync();
    }

    // L'interfaccia salva "tutta la lista": cancello tutto e riscrivo, in una transazione
    public async Task SalvaAsync(IEnumerable<Veicolo> veicoli)
    {
        await using var db = await _fabbrica.CreateDbContextAsync();

        // Tutto o niente: se qualcosa fallisce prima del Commit, la cancellazione viene annullata
        await using var transazione = await db.Database.BeginTransactionAsync();

        await db.Veicoli.ExecuteDeleteAsync();   // DELETE direttamente nel database, senza caricare le righe
        db.Veicoli.AddRange(veicoli);            // per ora solo in memoria...
        await db.SaveChangesAsync();             // ...ora gli INSERT

        await transazione.CommitAsync();
    }
}
