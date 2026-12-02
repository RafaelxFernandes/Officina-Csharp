# Passo 30 — API web con ASP.NET Core Minimal API

[← Passo 29](29-concorrenza.md) · [Indice](README.md)

**File dell'Officina:** [Officina.Api/Program.cs](../Officina.Api/Program.cs), [Officina.Api/NuovoVeicolo.cs](../Officina.Api/NuovoVeicolo.cs), [Officina.Api/Officina.Api.http](../Officina.Api/Officina.Api.http), [Configurazione/ServiziOfficina.cs](../Configurazione/ServiziOfficina.cs), [Servizi/Accettazione.cs](../Servizi/Accettazione.cs)

## In breve

- Un'**API web** è un programma che resta acceso e **risponde a richieste HTTP** che arrivano dalla rete: da un browser, da un'app, da un altro programma.
- Ogni richiesta ha un **metodo** (`GET` leggi, `POST` crea, `DELETE` elimina) e un **indirizzo** (`/veicoli/A1`). Ogni risposta ha un **codice di stato** (200, 201, 404...) e spesso un corpo **JSON**.
- Con le **Minimal API** un **endpoint** si scrive in una riga: `app.MapGet("/veicoli", funzione)`. Il framework sceglie quale funzione eseguire in base al metodo e all'indirizzo.
- I parametri della funzione arrivano **dall'indirizzo**, **dal corpo JSON** o **dal contenitore** di dependency injection ([Passo 27](27-generic-host.md)).
- `WebApplication.CreateBuilder` è lo stesso builder del Passo 27, con in più un server web: registrazioni, `appsettings.json` e log funzionano come prima.

## Il concetto

### Da programma a servizio

Finora l'Officina era un programma che **tu** lanci: esegue le sezioni, stampa in console e finisce.

Un'API invece **non finisce**. Si mette in ascolto su un indirizzo (per esempio `http://localhost:5088`) e aspetta. Quando arriva una richiesta esegue il codice corrispondente e manda indietro una risposta. Chi la usa non vede il codice C#: vede solo **indirizzi** e **JSON**. Per esempio, il sito di un gestionale potrebbe chiedere all'API la lista dei veicoli e mostrarla in una tabella.

### HTTP: richiesta e risposta

Il **client** (chi chiede) manda una **richiesta**, il **server** (l'API) restituisce una **risposta**.

La **richiesta** contiene un **metodo**, che dice *cosa* vuoi fare, e un **indirizzo**, che dice *su cosa*. A volte contiene anche un **corpo** con dei dati in JSON:

| Metodo | Significato | Esempio |
|---|---|---|
| `GET` | leggi | `GET /libri/123`: dammi il libro 123 |
| `POST` | crea (o "esegui un'azione") | `POST /libri` + JSON nel corpo: aggiungi questo libro |
| `DELETE` | elimina | `DELETE /libri/123`: togli il libro 123 |
| `PUT` | sostituisci | `PUT /libri/123` + JSON: ecco la nuova versione del libro |

La **risposta** contiene un **codice di stato** e, spesso, un corpo JSON. La prima cifra dice già molto: **2xx** = riuscito, **4xx** = errore di chi chiede, **5xx** = errore del server.

| Codice | Nome | Quando si usa |
|---|---|---|
| **200** | OK | lettura o azione riuscita |
| **201** | Created | qualcosa è stato creato; l'intestazione `Location` dice dove trovarlo |
| **204** | No Content | fatto, e non c'è niente da restituire (tipico di `DELETE`) |
| **400** | Bad Request | la richiesta è sbagliata: dati non validi, JSON rotto |
| **404** | Not Found | la cosa cercata non esiste |
| **409** | Conflict | la richiesta è corretta, ma è in conflitto con lo stato attuale (esiste già, è pieno) |
| **500** | Internal Server Error | un'eccezione non gestita nel server: è sempre un bug da correggere |

Scegliere il codice giusto è importante: chi usa l'API decide cosa fare in base al **codice**, senza leggere il messaggio. Un 400 dice "correggi i dati e riprova", un 409 dice "i dati vanno bene, ma ora non si può", un 500 dice "non è colpa tua".

### Un progetto web

Un'API è un progetto a sé, creato con il modello `web` (il più piccolo):

```bash
dotnet new web -n Biblioteca.Api -o Biblioteca.Api
```

Rispetto a un progetto console cambia la prima riga del `.csproj`: `Sdk="Microsoft.NET.Sdk.Web"`. Con questo SDK arriva tutto ASP.NET Core, senza pacchetti NuGet da aggiungere. Il file `Properties/launchSettings.json` dice su quale indirizzo ascoltare quando lo lanci con `dotnet run`.

### Gli endpoint

Un **endpoint** è la coppia "metodo + indirizzo" collegata a una funzione. Esempio con una biblioteca:

```csharp
var builder = WebApplication.CreateBuilder(args);   // come Host.CreateApplicationBuilder (Passo 27), più un server web
builder.Services.AddSingleton<ICatalogo, CatalogoSuDatabase>();
var app = builder.Build();

// "Quando arriva GET /libri, esegui questa funzione"
app.MapGet("/libri", (ICatalogo catalogo) => catalogo.Tutti());

// {isbn} è un segnaposto: /libri/123 -> isbn = "123"
app.MapGet("/libri/{isbn}", (string isbn, ICatalogo catalogo) =>
{
    Libro? libro = catalogo.Trova(isbn);
    return libro is null ? Results.NotFound() : Results.Ok(libro);
});

app.MapPost("/libri", (NuovoLibro richiesta, ICatalogo catalogo) =>
{
    Libro libro = catalogo.Aggiungi(richiesta);
    return Results.Created($"/libri/{libro.Isbn}", libro);
});

app.MapDelete("/libri/{isbn}", (string isbn, ICatalogo catalogo) =>
    catalogo.Rimuovi(isbn) ? Results.NoContent() : Results.NotFound());

app.Run();   // da qui il programma NON finisce: resta in ascolto (Ctrl+C per fermarlo)
```

`MapGet`, `MapPost`, `MapDelete` e `MapPut` ricevono un indirizzo e una **lambda** ([Passo 21](21-delegati-ed-eventi.md)). La lambda può essere `async` ([Passo 15](15-async-await.md)): mentre aspetta il database, il server serve altre richieste.

### Da dove arrivano i parametri

Nessuno chiama la lambda a mano: la chiama ASP.NET Core, che riempie ogni parametro guardando **nome e tipo**:

| Parametro | Da dove arriva | Come lo decide |
|---|---|---|
| `string isbn` | dall'**indirizzo** | nell'indirizzo c'è `{isbn}`, con lo stesso nome |
| `NuovoLibro richiesta` | dal **corpo** della richiesta | è un tipo "complesso": lo legge dal JSON ([Passo 19](19-json.md)) |
| `ICatalogo catalogo` | dal **contenitore** | è un servizio registrato ([Passo 27](27-generic-host.md)) |

È la stessa dependency injection del Passo 27: invece di chiamare `GetRequiredService<ICatalogo>()`, lo scrivi come parametro e arriva da solo. Se un servizio è `AddTransient`, ogni richiesta ne riceve uno nuovo. Se è `AddSingleton`, tutte le richieste condividono **lo stesso**. Con `AddScoped` ogni richiesta HTTP ha il **suo**: nel web "scope" vuol dire proprio "una richiesta".

### Cosa restituire

- **Un oggetto qualunque** (una lista, un `Libro`, un oggetto anonimo): diventa JSON, con codice **200**.
- **Un `IResult`**, per scegliere il codice: lo creano i metodi della classe `Results`.

| Metodo | Codice | Corpo |
|---|---|---|
| `Results.Ok(x)` | 200 | `x` in JSON |
| `Results.Created(indirizzo, x)` | 201 | `x`, più l'intestazione `Location: indirizzo` |
| `Results.NoContent()` | 204 | nessuno |
| `Results.BadRequest(x)` | 400 | `x` (di solito un messaggio d'errore) |
| `Results.NotFound(x)` | 404 | `x` (facoltativo) |
| `Results.Conflict(x)` | 409 | `x` (facoltativo) |

Se una lambda restituisce `Results.Ok(...)` in un punto e `Results.NotFound()` in un altro, **tutti** i `return` devono restituire un `Results...`. Il compilatore deve trovare un unico tipo di ritorno, `IResult`.

Per il corpo degli errori conviene sempre la stessa forma, per esempio un **oggetto anonimo** `new { Errore = "..." }`, che diventa `{ "errore": "..." }`. Così chi usa l'API sa sempre dove trovare il messaggio.

### Il JSON del web

- I nomi delle proprietà vengono scritti in **camelCase**: `Targa` diventa `"targa"`. In lettura le maiuscole non contano: `"Targa"` e `"targa"` vanno bene tutti e due.
- Gli **enum** vengono scritti come **numeri** (`"alimentazione": 1`). Per scriverli come testo (`"Diesel"`) si aggiunge un convertitore a tutte le risposte e le richieste:

```csharp
builder.Services.ConfigureHttpJsonOptions(opzioni =>
    opzioni.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
```

- Gli attributi `[JsonPolymorphic]` e `[JsonDerivedType]` del [Passo 19](19-json.md) valgono anche qui: un `Veicolo` esce con il campo `"$tipo"`.

### Il contratto: un record apposta per la richiesta

Il corpo di `POST /libri` potrebbe essere direttamente un `Libro`. Di solito però si usa un **record dedicato**, piatto e semplice:

```csharp
public record NuovoLibro(string Isbn, string Titolo, string Autore);   // solo quello che il client deve mandare
```

I motivi sono tre:

1. **Il contratto.** Quello che l'API accetta e restituisce è un *contratto* con chi la usa. Se è separato dalle classi interne, puoi cambiare le classi senza rompere i programmi degli altri.
2. **Gli errori.** Se il costruttore di `Libro` lancia un'eccezione mentre ASP.NET Core legge il JSON, la richiesta fallisce prima ancora di arrivare al tuo codice. Con un record semplice la lettura riesce sempre, e la validazione la fai tu, dove puoi trasformarla in un 400 con un messaggio chiaro.
3. **La sicurezza.** Il client può impostare **solo** i campi del record, per esempio non un `Id` o un campo "approvato".

### Due tipi di 400

1. **Il JSON si legge, ma i dati non vanno bene** (targa troppo corta, tipo sconosciuto). Lo scopri nel **tuo** codice: catturi l'eccezione e restituisci `Results.BadRequest(...)`.
2. **Il JSON non si riesce a leggere** (manca una graffa, un enum ha un valore che non esiste). La tua lambda **non viene nemmeno eseguita**: è ASP.NET Core a rispondere 400. Di per sé questa risposta **non ha corpo**: chi chiama vede solo il codice. Per dargli un corpo standard, detto "problem details", servono due righe:

```csharp
builder.Services.AddProblemDetails();   // prima di Build: registra il servizio che scrive i "problem details"
...
app.UseStatusCodePages();               // dopo Build: le risposte di errore SENZA corpo ricevono quel corpo
```

```json
{ "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1", "title": "Bad Request", "status": 400, "traceId": "..." }
```

Le risposte che hanno **già** un corpo, come i `{ "errore": ... }` scritti da te, non vengono toccate.

In ambiente **Development** (quello di `dotnet run`) la risposta contiene anche il dettaglio dell'eccezione, utile per capire cosa non va. In produzione quel dettaglio non c'è: non si mostrano i dettagli interni a chi non li deve vedere.

### Tante richieste insieme

Un server web gestisce molte richieste **in parallelo**, ognuna su un thread. Un servizio **singleton** è quindi usato da più thread nello stesso momento. È esattamente la situazione del [Passo 29](29-concorrenza.md): se il servizio ha dati che cambiano, deve essere **thread-safe**.

### Come si prova un'API

- **Browser**: va bene solo per le richieste `GET`. Basta scrivere l'indirizzo, per esempio `http://localhost:5088/libri`.
- **File `.http`**: un file di testo con le richieste già pronte. In VS Code, con l'estensione **REST Client**, sopra ogni richiesta compare il link *Send Request* e la risposta si apre accanto. Le righe `###` separano le richieste:

```http
@base = http://localhost:5088

### Aggiungi un libro
POST {{base}}/libri
Content-Type: application/json

{ "isbn": "123", "titolo": "Il nome della rosa", "autore": "Eco" }

### Leggilo
GET {{base}}/libri/123
```

- **PowerShell**: `Invoke-RestMethod http://localhost:5088/libri`, oppure `Invoke-RestMethod -Method Post -Uri ... -Body '{...}' -ContentType 'application/json'`.

## Nell'Officina

### Il nuovo progetto

L'API è un **terzo progetto**, accanto alla console e ai test:

```
Officina/
├── Officina.csproj         la console e tutte le classi (Veicoli, Garage, Database...)
├── Officina.Tests/         i test
└── Officina.Api/           l'API web
    ├── Officina.Api.csproj    Sdk="Microsoft.NET.Sdk.Web" + riferimento a ..\Officina.csproj
    ├── Program.cs             gli endpoint
    ├── NuovoVeicolo.cs        il record della richiesta POST /veicoli
    ├── Officina.Api.http      le richieste di prova
    ├── appsettings.json       le sue impostazioni (database, capienze, log)
    └── Properties/launchSettings.json   l'indirizzo: http://localhost:5088
```

Creato con:

```bash
dotnet new web -n Officina.Api -o Officina.Api
dotnet add Officina.Api reference Officina.csproj
```

L'API **riusa** tutte le classi dell'Officina grazie al riferimento: non c'è niente di copiato.

Siccome `Officina.Api/` sta **dentro** la cartella della console, [Officina.csproj](../Officina.csproj) la deve escludere, come fa già per i test. Altrimenti il compilatore della console proverebbe a compilare anche i file dell'API:

```xml
<!-- Passo 30: anche l'API è un progetto separato. Content: i suoi .json non devono finire qui -->
<Compile Remove="Officina.Api\**" />
<None Remove="Officina.Api\**" />
<Content Remove="Officina.Api\**" />
```

`Content` serve per gli `appsettings.json` dell'API: senza, finirebbero nella cartella `bin` della console.

### Le registrazioni in un posto solo: `AddOfficina`

La console e l'API hanno bisogno degli **stessi** servizi. Ripetere le registrazioni in due `Program.cs` violerebbe la regola "una regola, un posto solo". Le registrazioni sono quindi state spostate in un **metodo di estensione** ([Passo 22](22-estensioni-e-yield.md)) su `IServiceCollection`, cioè il tipo di `builder.Services`.

[Configurazione/ServiziOfficina.cs](../Configurazione/ServiziOfficina.cs):

```csharp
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
```

Il contenuto è identico a quello che prima stava in [Program.cs](../Program.cs) della console. Ora entrambi i `Program.cs` hanno una sola riga:

```csharp
builder.Services.AddOfficina(builder.Configuration);
```

È lo stesso stile dei metodi che vengono da Microsoft, come `AddDbContextFactory` e `AddProblemDetails`: ogni libreria offre un `Add...` che registra tutto quello che le serve.

### `Accettazione`: tre metodi nuovi

Gli endpoint devono restare **corti**: ricevono la richiesta, chiamano un servizio, scelgono il codice di risposta. La logica sta nel servizio. [Servizi/Accettazione.cs](../Servizi/Accettazione.cs) ha quindi tre metodi nuovi:

```csharp
public async Task<List<Veicolo>> ElencoAsync()
{
    return await _archivioVeicoli.CaricaAsync();
}

// null se la targa non è registrata
public async Task<Veicolo?> TrovaAsync(string targa)
{
    List<Veicolo> veicoli = await _archivioVeicoli.CaricaAsync();
    return veicoli.FirstOrDefault(v => v.Targa == targa);
}

// true se il veicolo c'era ed è stato tolto, false se la targa non era registrata
public async Task<bool> RimuoviAsync(string targa)
{
    List<Veicolo> veicoli = await _archivioVeicoli.CaricaAsync();

    // RemoveAll restituisce quanti elementi ha tolto
    if (veicoli.RemoveAll(v => v.Targa == targa) == 0)
    {
        _log.LogWarning("Targa {Targa} non registrata: niente da rimuovere.", targa);
        return false;
    }

    await _archivioVeicoli.SalvaAsync(veicoli);

    _log.LogInformation("Veicolo rimosso: {Targa}.", targa);

    return true;
}
```

Restituiscono `null` o `false` invece di lanciare eccezioni, come `TryAggiungi` nel [Passo 14](14-eccezioni-personalizzate.md). Così l'endpoint decide con un semplice `if` se rispondere 200 o 404.

### Il record `NuovoVeicolo`

[Officina.Api/NuovoVeicolo.cs](../Officina.Api/NuovoVeicolo.cs) è il **contratto** di `POST /veicoli`:

```csharp
public record NuovoVeicolo(
    string Tipo,
    string Targa,
    string Marca,
    int Anno,
    Alimentazione? Alimentazione,
    int? NumeroPorte,
    int? Cilindrata,
    int? LivelloBatteria)
{
    // Crea il veicolo giusto in base a "tipo" (switch, Passo 13).
    // Lancia ArgumentException se i dati non vanno bene: l'endpoint la trasforma in 400 Bad Request
    public Veicolo Crea() => Tipo?.ToLowerInvariant() switch
    {
        "auto" => new Auto(Targa, Marca, Anno, NumeroPorte ?? 5, AlimentazioneObbligatoria()),
        "moto" => new Moto(Targa, Marca, Anno, Cilindrata ?? 125, AlimentazioneObbligatoria()),
        "autoelettrica" => new AutoElettrica(Targa, Marca, Anno, NumeroPorte ?? 5, LivelloBatteria ?? 0),
        "motoelettrica" => new MotoElettrica(Targa, Marca, Anno, Cilindrata ?? 125, LivelloBatteria ?? 0),
        _ => throw new ArgumentException(
            $"Tipo sconosciuto: '{Tipo}'. Valori ammessi: auto, moto, autoelettrica, motoelettrica.")
    };

    // Per auto e moto termiche l'alimentazione va indicata (le elettriche sono sempre Elettrica).
    // "?? throw": se il valore a sinistra è null, lancia l'eccezione
    private Alimentazione AlimentazioneObbligatoria() =>
        Alimentazione ?? throw new ArgumentException($"Per il tipo '{Tipo}' serve \"alimentazione\".");
}
```

Riga per riga:

- **Un solo record per quattro tipi.** Le proprietà che non servono a tutti sono `int?`, cioè **facoltative**: se il client non le manda valgono `null`.
- **`NumeroPorte ?? 5`**: "se è `null`, usa 5". È un valore predefinito.
- **`Tipo?.ToLowerInvariant()`**: accetta `"auto"`, `"Auto"` e `"AUTO"`. Il `?.` evita un `NullReferenceException` (cioè un 500) se il client non manda `"tipo"`: in quel caso il risultato è `null` e si finisce nel ramo `_`, che dà 400.
- **`Alimentazione?`**: anche l'enum è facoltativo, perché per le elettriche non serve. Per auto e moto termiche invece è obbligatorio, e `?? throw` lancia l'errore quando manca. Senza `?`, un'alimentazione mancante diventerebbe silenziosamente `Benzina`, il primo valore dell'enum (0).
- **Le altre validazioni non sono ripetute qui.** La targa la controlla già il costruttore di `Veicolo` ([Passo 9](09-validazione-ed-eccezioni.md)), il livello della batteria quello di `Batteria`. Lanciano `ArgumentException`, che l'endpoint trasforma in 400. Una regola, un posto solo.

### Il `Program.cs` dell'API

[Officina.Api/Program.cs](../Officina.Api/Program.cs) ha la stessa struttura della console: prima si prepara il builder, poi si costruisce l'applicazione, poi la si usa.

```csharp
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
```

Poi vengono gli endpoint. Il più semplice:

```csharp
app.MapGet("/veicoli", async (Accettazione accettazione) =>
{
    List<Veicolo> veicoli = await accettazione.ElencoAsync();
    return Results.Ok(veicoli);
});
```

`Accettazione` arriva dal contenitore. È `AddTransient`, quindi ogni richiesta ne riceve una nuova, che a sua volta riceve l'archivio singleton.

Un endpoint con un parametro nell'indirizzo:

```csharp
app.MapGet("/veicoli/{targa}", async (string targa, Accettazione accettazione) =>
{
    Veicolo? veicolo = await accettazione.TrovaAsync(targa);

    return veicolo is null
        ? Results.NotFound(new { Errore = $"Targa {targa} non registrata." })
        : Results.Ok(veicolo);
});
```

L'endpoint più ricco è `POST /veicoli`, che usa **tre** codici diversi:

```csharp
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
```

Il flusso:

1. `richiesta` arriva dal JSON del corpo. Se il JSON è illeggibile, la lambda non parte nemmeno: ASP.NET Core risponde 400 da solo.
2. `Crea()` costruisce il veicolo. Un `ArgumentException` significa dati sbagliati: **400**. Il `catch` è solo attorno a `Crea()`: un errore del database non deve diventare un 400.
3. `RegistraAsync` ([Passo 20](20-dependency-injection.md)) restituisce `false` se la targa esiste già: **409**.
4. Tutto bene: **201**, con l'indirizzo del nuovo veicolo e il veicolo stesso.

Il garage mostra come le **eccezioni personalizzate** del [Passo 14](14-eccezioni-personalizzate.md) diventano codici HTTP:

```csharp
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
```

`GaragePienoException` e `VeicoloGiaPresenteException` derivano entrambe da `InvalidOperationException`: un solo `catch` le prende tutte e due, e il loro `Message` spiega già il motivo.

Infine, in fondo al file:

```csharp
app.Run();

public partial class Program { }
```

`app.Run()` avvia il server e **blocca** il programma finché non lo fermi con `Ctrl+C`. La riga `public partial class Program { }` rende pubblica la classe `Program`, che il compilatore genera dalle istruzioni in cima al file e che altrimenti sarebbe `internal`. Serve ai test, che devono poter avviare l'API (vedi sotto).

### Tutti gli endpoint

| Endpoint | Cosa fa | Risposte |
|---|---|---|
| `GET /veicoli` | elenco dei veicoli registrati | 200 |
| `GET /veicoli/{targa}` | un veicolo | 200, 404 |
| `POST /veicoli` | registra un veicolo | 201, 400, 409 |
| `DELETE /veicoli/{targa}` | cancella un veicolo (e lo toglie dal garage) | 204, 404 |
| `GET /bollo` | totale del bollo | 200 `{ "totale": ... }` |
| `GET /garage` | veicoli parcheggiati | 200 |
| `POST /garage/{targa}` | parcheggia un veicolo registrato | 200, 404, 409 |
| `DELETE /garage/{targa}` | fa uscire un veicolo | 204, 404 |

### Un bug trovato grazie all'API

Provando l'API, una richiesta con `"livelloBatteria": 150` veniva accettata con 201. La console non l'aveva mai mostrato, perché lì i veicoli li creavamo noi con valori sensati. Un'API invece riceve dati da **chiunque**, e ogni dato sbagliato possibile prima o poi arriva.

La correzione va dove sta la regola, nel costruttore di [Ricarica/Batteria.cs](../Ricarica/Batteria.cs), e non nell'endpoint:

```csharp
if (livelloIniziale is < 0 or > 100)
{
    throw new ArgumentOutOfRangeException(
        nameof(livelloIniziale),
        livelloIniziale,
        "Il livello della batteria deve essere tra 0 e 100.");
}
```

`ArgumentOutOfRangeException` **deriva da** `ArgumentException`, quindi il `catch (ArgumentException ex)` dell'endpoint la prende già, e la risposta diventa 400 senza toccare l'API. Lo stesso controllo vale anche quando EF Core ricarica i veicoli dal database ([Passo 28](28-database-ef-core.md)), perché passa per lo stesso costruttore.

### Provarla

```bash
dotnet run --project Officina.Api
```

```
info: Microsoft.Hosting.Lifetime[14]
      Now listening on: http://localhost:5088
info: Microsoft.Hosting.Lifetime[0]
      Application started. Press Ctrl+C to shut down.
```

Apri `http://localhost:5088/veicoli` nel browser, oppure apri [Officina.Api.http](../Officina.Api/Officina.Api.http) in VS Code e clicca *Send Request* sulle richieste. Alcune risposte vere:

```
POST /veicoli { "tipo": "auto", "targa": "A1", ... }
  -> 201 {"$tipo":"auto","numeroPorte":5,"numeroRuote":4,"targa":"A1","marca":"Fiat","anno":2025,"alimentazione":"Diesel","proprietario":null}
POST /veicoli  (di nuovo A1)          -> 409 {"errore":"Targa A1 già registrata."}
POST /veicoli  "targa": "X"           -> 400 {"errore":"Targa non valida: 'X'"}
POST /veicoli  "tipo": "aereo"        -> 400 {"errore":"Tipo sconosciuto: 'aereo'. Valori ammessi: auto, moto, autoelettrica, motoelettrica."}
POST /veicoli  moto senza alimentazione -> 400 {"errore":"Per il tipo 'moto' serve \"alimentazione\"."}
POST /veicoli  "alimentazione": "Vapore" -> 400 {"type":"https://tools.ietf.org/...","status":400,"detail":"Failed to read parameter ..."}
GET  /veicoli/ZZ9                     -> 404 {"errore":"Targa ZZ9 non registrata."}
POST /garage/G6  (garage con 5 posti già pieno) -> 409 {"errore":"Garage pieno (capienza 5): G6 rifiutato"}
DELETE /garage/A1                     -> 204
```

### Due programmi, due database

`Officina.Api` ha il **suo** [appsettings.json](../Officina.Api/appsettings.json), con le stesse sezioni `Officina` e `ConnectionStrings` della console. In più alza a `Information` il livello di `Microsoft.Hosting.Lifetime`, per vedere il messaggio "Now listening on".

`dotnet run --project Officina.Api` lancia il programma **dalla cartella dell'API**. `Data Source=officina.db` è un percorso relativo, quindi il file diventa `Officina.Api/officina.db`, diverso dall'`officina.db` della console. I veicoli registrati dall'API non compaiono nella console, e viceversa.

### Riavvio: i veicoli restano, il garage no

Registra e parcheggia qualche veicolo, ferma l'API con `Ctrl+C` e riavviala:

- `GET /veicoli` li mostra ancora: sono nel **database**, su disco.
- `GET /garage` è vuoto: il `Garage<Veicolo>` è un singleton **in memoria**, che nasce vuoto a ogni avvio.

Per far sopravvivere anche il garage servirebbe salvarlo nel database, come i veicoli.

### Concorrenza: il garage sì, l'archivio no

Il garage è un singleton usato da tutte le richieste. Grazie al `lock` del [Passo 29](29-concorrenza.md), dieci richieste `POST /garage/...` simultanee su un garage da 2 posti danno esattamente **2 risposte 200 e 8 risposte 409**: i test lo verificano.

L'archivio invece ha un **limite noto**. `RegistraAsync` carica **tutti** i veicoli, ne aggiunge uno e li salva **tutti**, perché così funziona `IArchivioVeicoli` dal [Passo 20](20-dependency-injection.md). Se due richieste `POST /veicoli` arrivano nello stesso istante, entrambe caricano la stessa lista e l'ultimo salvataggio cancella il veicolo dell'altra. Per un esercizio va bene. In un'applicazione vera si aggiunge **una riga alla volta** (`db.Veicoli.Add(veicolo)` + `SaveChangesAsync`), e il database stesso rifiuta una targa doppia grazie alla chiave primaria.

### I test

[Officina.Tests/test/ApiTests.cs](../Officina.Tests/test/ApiTests.cs) contiene **test di integrazione**: con `WebApplicationFactory<Program>` (pacchetto `Microsoft.AspNetCore.Mvc.Testing`) avviano l'API vera in memoria, senza porta di rete, e le mandano richieste HTTP vere. Ogni test usa un database temporaneo e un garage da 2 posti, impostati con `UseSetting`, che sostituisce i valori di `appsettings.json`.

## Da ricordare

- **API web** = programma che resta in ascolto (`app.Run()`) e risponde a richieste HTTP con JSON.
- **Metodi**: `GET` leggi, `POST` crea, `DELETE` elimina. **Codici**: 2xx riuscito, 4xx errore di chi chiede, 5xx errore del server (un 500 è sempre un bug).
- 400 = dati sbagliati, 404 = non esiste, 409 = dati giusti ma in conflitto (esiste già, è pieno).
- `app.MapGet("/indirizzo/{parametro}", lambda)`: i parametri arrivano dall'**indirizzo**, dal **corpo JSON** o dal **contenitore**.
- `Results.Ok / Created / NoContent / BadRequest / NotFound / Conflict` per scegliere il codice.
- Gli errori che produce ASP.NET Core da solo (JSON illeggibile) hanno un corpo solo con `AddProblemDetails()` + `app.UseStatusCodePages()`.
- Un **record dedicato** per le richieste: è il contratto dell'API, separato dalle classi interne.
- Endpoint corti: ricevono, chiamano un servizio, scelgono il codice. La logica e la validazione stanno nelle classi.
- Le registrazioni condivise vanno in un metodo `AddQualcosa(this IServiceCollection ...)`.
- I singleton sono condivisi da richieste **parallele**: devono essere thread-safe.
- Un'API riceve dati da chiunque: ogni dato sbagliato possibile prima o poi arriva, e ogni regola mancante viene a galla.

---

[← Passo 29](29-concorrenza.md) · [Indice](README.md)
