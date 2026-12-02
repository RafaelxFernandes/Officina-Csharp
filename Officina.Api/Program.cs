using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Officina.Api;
using Officina.Configurazione;
using Officina.Database;
using Officina.Parcheggio;
using Officina.Servizi;
using Officina.Veicoli;

// =====================================================================
// 1. Preparazione (come nella console, Passo 27)
// =====================================================================
// WebApplication.CreateBuilder = Host.CreateApplicationBuilder + un server web (Kestrel)
var builder = WebApplication.CreateBuilder(args);

// Gli STESSI servizi della console: un posto solo (Configurazione/ServiziOfficina.cs)
builder.Services.AddOfficina(builder.Configuration);

// Le risposte JSON scrivono gli enum come testo ("Diesel") invece che come numero (1),
// e le richieste li accettano scritti così
builder.Services.ConfigureHttpJsonOptions(opzioni =>
    opzioni.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// Gli errori che ASP.NET Core produce da solo (JSON rotto, enum sconosciuto, eccezione non gestita)
// diventano un JSON standard ("problem details") invece di una pagina di testo con lo stack
builder.Services.AddProblemDetails();

var app = builder.Build();

// Le risposte di errore SENZA corpo (per esempio il 400 per un JSON illeggibile, in produzione)
// ricevono il corpo "problem details". Quelle che hanno già un corpo (i nostri { errore }) non vengono toccate
app.UseStatusCodePages();

// Crea il database (file e tabella) se non esiste ancora, come nella console
var fabbricaDb = app.Services.GetRequiredService<IDbContextFactory<OfficinaDbContext>>();
await using (var db = await fabbricaDb.CreateDbContextAsync())
{
    await db.Database.EnsureCreatedAsync();
}


// =====================================================================
// 2. Endpoint: un indirizzo + un metodo HTTP -> una funzione
// =====================================================================
// I parametri delle lambda arrivano da tre posti diversi:
//   string targa              -> dall'indirizzo ({targa})
//   NuovoVeicolo richiesta    -> dal corpo della richiesta (JSON)
//   Accettazione, Garage<...> -> dal contenitore (servizi registrati)

// --- Veicoli registrati (database) ---

app.MapGet("/veicoli", async (Accettazione accettazione) =>
{
    List<Veicolo> veicoli = await accettazione.ElencoAsync();
    return Results.Ok(veicoli);
});

app.MapGet("/veicoli/{targa}", async (string targa, Accettazione accettazione) =>
{
    Veicolo? veicolo = await accettazione.TrovaAsync(targa);

    return veicolo is null
        ? Results.NotFound(new { Errore = $"Targa {targa} non registrata." })
        : Results.Ok(veicolo);
});

app.MapPost("/veicoli", async (NuovoVeicolo richiesta, Accettazione accettazione) =>
{
    Veicolo veicolo;
    try
    {
        veicolo = richiesta.Crea();
    }
    catch (ArgumentException ex)   // tipo sconosciuto, targa non valida, alimentazione mancante...
    {
        return Results.BadRequest(new { Errore = ex.Message });   // 400: è sbagliata la richiesta
    }

    bool registrato = await accettazione.RegistraAsync(veicolo);

    return registrato
        ? Results.Created($"/veicoli/{veicolo.Targa}", veicolo)   // 201 + dove trovarlo
        : Results.Conflict(new { Errore = $"Targa {veicolo.Targa} già registrata." });   // 409
});

app.MapDelete("/veicoli/{targa}", async (string targa, Accettazione accettazione, Garage<Veicolo> garage) =>
{
    if (!await accettazione.RimuoviAsync(targa))
    {
        return Results.NotFound(new { Errore = $"Targa {targa} non registrata." });
    }

    garage.Rimuovi(targa);   // un veicolo cancellato non può restare parcheggiato

    return Results.NoContent();   // 204: fatto, niente da restituire
});

// --- Bollo ---

app.MapGet("/bollo", async (Accettazione accettazione) =>
{
    decimal totale = await accettazione.TotaleBolloAsync();
    return Results.Ok(new { Totale = totale });   // oggetto anonimo -> { "totale": 200 }
});

// --- Garage (in memoria: si svuota a ogni riavvio) ---

app.MapGet("/garage", (Garage<Veicolo> garage) =>
{
    return Results.Ok(garage.Veicoli);
});

app.MapPost("/garage/{targa}", async (string targa, Accettazione accettazione, Garage<Veicolo> garage) =>
{
    Veicolo? veicolo = await accettazione.TrovaAsync(targa);
    if (veicolo is null)
    {
        return Results.NotFound(new { Errore = $"Targa {targa} non registrata." });
    }

    try
    {
        garage.Aggiungi(veicolo);
    }
    catch (InvalidOperationException ex)   // GaragePienoException o VeicoloGiaPresenteException (Passo 14)
    {
        return Results.Conflict(new { Errore = ex.Message });
    }

    return Results.Ok(veicolo);
});

app.MapDelete("/garage/{targa}", (string targa, Garage<Veicolo> garage) =>
{
    return garage.Rimuovi(targa)
        ? Results.NoContent()
        : Results.NotFound(new { Errore = $"Il veicolo {targa} non è nel garage." });
});


// =====================================================================
// 3. Avvio: da qui il programma resta in ascolto finché non lo fermi (Ctrl+C)
// =====================================================================
app.Run();

// Rende visibile la classe Program (generata dalle istruzioni qui sopra) al progetto di test:
// WebApplicationFactory<Program> avvia l'API in memoria
public partial class Program { }
