using Microsoft.EntityFrameworkCore;
using Officina.Veicoli;

namespace Officina.Database;

// La "sessione" con il database: dice a EF Core quali classi diventano tabelle e come
public class OfficinaDbContext : DbContext
{
    // Le opzioni (quale database, dove si trova) arrivano dalla registrazione nel contenitore
    public OfficinaDbContext(DbContextOptions<OfficinaDbContext> opzioni) : base(opzioni)
    {
    }

    // La tabella dei veicoli: si interroga con LINQ, e la query diventa SQL
    public DbSet<Veicolo> Veicoli => Set<Veicolo>();

    // Qui si descrive tutto ciò che EF Core non può indovinare dalle convenzioni
    protected override void OnModelCreating(ModelBuilder modello)
    {
        var veicolo = modello.Entity<Veicolo>();

        // La targa identifica ogni riga (chiave primaria): è immutabile, perfetta come chiave
        veicolo.HasKey(v => v.Targa);

        // Enum salvato come testo ("Diesel") invece che come numero (1): leggibile nel database
        veicolo.Property(v => v.Alimentazione).HasConversion<string>();

        // Una sola tabella per tutta la famiglia: la colonna "Tipo" dice quale classe creare
        veicolo.HasDiscriminator<string>("Tipo")
            .HasValue<Auto>("auto")
            .HasValue<Moto>("moto")
            .HasValue<AutoElettrica>("autoelettrica")
            .HasValue<MotoElettrica>("motoelettrica");

        // Il proprietario non ha una tabella sua: le sue proprietà diventano colonne
        // del veicolo (Proprietario_Nome, Proprietario_Cognome, ...), vuote se non c'è
        veicolo.ComplexProperty(v => v.Proprietario);

        // LivelloBatteria non ha set: va dichiarata esplicitamente. In lettura EF Core la passa
        // al costruttore (parametro livelloBatteria). HasColumnName: le due classi usano la STESSA colonna
        modello.Entity<AutoElettrica>().Property(a => a.LivelloBatteria).HasColumnName("LivelloBatteria");
        modello.Entity<MotoElettrica>().Property(m => m.LivelloBatteria).HasColumnName("LivelloBatteria");
    }
}
