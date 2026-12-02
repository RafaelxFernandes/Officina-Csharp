using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Officina.Archivio;
using Officina.Database;
using Officina.Parcheggio;
using Officina.Ricarica;
using Officina.Servizi;
using Officina.Veicoli;

namespace Officina.Configurazione;

// Passo 30: tutte le registrazioni dell'Officina in UN posto solo.
// Le usano sia la console (Program.cs) sia l'API (Officina.Api/Program.cs):
//     builder.Services.AddOfficina(builder.Configuration);
// È un metodo di estensione (Passo 22) su IServiceCollection, come AddSingleton o AddDbContextFactory
public static class ServiziOfficina
{
    public static IServiceCollection AddOfficina(this IServiceCollection servizi, IConfiguration configurazione)
    {
        // Opzioni lette dalla sezione "Officina" di appsettings.json (Passo 27)
        servizi.Configure<OpzioniOfficina>(configurazione.GetSection("Officina"));

        // Archivio su database SQLite (Passo 28)
        servizi.AddDbContextFactory<OfficinaDbContext>(opzioni =>
            opzioni.UseSqlite(configurazione.GetConnectionString("Officina")));
        servizi.AddSingleton<IArchivioVeicoli, ArchivioDatabase>();

        // Garage e coda: il costruttore chiede un int -> factory che legge le opzioni (Passi 27 e 29)
        servizi.AddSingleton(sp => new Garage<Veicolo>(
            sp.GetRequiredService<IOptions<OpzioniOfficina>>().Value.CapienzaGarage));
        servizi.AddSingleton(sp => new CodaRicarica(
            sp.GetRequiredService<IOptions<OpzioniOfficina>>().Value.CapienzaCodaRicarica,
            sp.GetRequiredService<ILogger<CodaRicarica>>()));

        servizi.AddTransient<Accettazione>();

        // Restituire la collezione permette di concatenare: servizi.AddOfficina(...).AddAltro(...)
        return servizi;
    }
}
