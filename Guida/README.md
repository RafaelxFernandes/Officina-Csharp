# Guida al C# con il progetto Officina

Questa guida raccoglie, **un passo per file**, tutto quello che è stato studiato costruendo il progetto **Officina**: un programma console che gestisce veicoli, garage, ricariche elettriche, bollo e archivio (su file e poi su database), e che alla fine diventa anche un'API web.

Ogni passo introduce **un concetto del linguaggio C#**, lo spiega da zero con un esempio generico (fuori dall'Officina) e poi mostra **dove e come è usato nel progetto**, con il codice copiato nel testo e il link al file vero.

## Come usare questa guida

- **Leggi i passi in ordine.** Ogni passo usa i concetti dei precedenti. Quando un passo richiama qualcosa di già visto, lo indica con *(Passo N)*.
- **Tieni il progetto aperto accanto.** In VS Code apri un file `.md` e premi `Ctrl+Shift+V` per vederlo formattato. I link ai file `.cs` aprono il codice vero.
- **Il codice copiato nei documenti** è quello del progetto **al momento in cui il passo è stato scritto** (dal Passo 1 al 26: alla fine del Passo 26). Se in futuro il codice cambierà, il documento resta comunque valido come spiegazione del concetto.
- **Prova le cose.** Il modo migliore per ricordare è modificare il codice, lanciare `dotnet run` e guardare cosa succede.

## Comandi principali

Da eseguire nella cartella `Officina/` (quella con `Officina.csproj`):

| Comando | Cosa fa |
|---|---|
| `dotnet build` | Compila il progetto e mostra errori e avvisi |
| `dotnet run` | Compila ed esegue `Program.cs` |
| `dotnet test Officina.Tests` | Compila ed esegue tutti i test automatici (Passo 16) |
| `dotnet run --project Officina.Api` | Avvia l'API web su `http://localhost:5088` (Passo 30); `Ctrl+C` per fermarla |

In cima a [Program.cs](../Program.cs) c'è un **indice delle sezioni**: ogni riga chiama la funzione che mostra un passo (`MostraLinq(veicoli);`, `await MostraArchivio(veicoli);`, ...). Commenta le righe che non ti interessano per vedere solo l'output che ti serve.

## Struttura del progetto

```
Officina/
├── Program.cs               punto di ingresso: crea i veicoli, prepara il contenitore, chiama le sezioni "Mostra..."
├── Officina.csproj          configurazione del progetto e pacchetti NuGet
├── appsettings.json         impostazioni lette all'avvio (Passo 27)
├── Veicoli/                 namespace Officina.Veicoli
│   ├── Veicolo.cs           classe astratta base
│   ├── Auto.cs, Moto.cs     classi figlie
│   ├── AutoElettrica.cs     Auto + IRicaricabile
│   ├── MotoElettrica.cs     Moto + IRicaricabile
│   ├── Alimentazione.cs     enum
│   └── Proprietario.cs      record
├── Ricarica/                namespace Officina.Ricarica
│   ├── IRicaricabile.cs     interfaccia
│   ├── Batteria.cs          composizione, async, IAsyncEnumerable
│   ├── StazioneRicarica.cs  ricariche in parallelo (Task.WhenEach)
│   └── CodaRicarica.cs      coda produttori/consumatori (Channel<T>)
├── Parcheggio/              namespace Officina.Parcheggio
│   ├── Garage.cs            classe generica Garage<T>
│   └── *Exception.cs        eccezioni personalizzate
├── Bollo/                   namespace Officina.Bollo
│   └── CalcolatoreBollo.cs  switch con pattern matching
├── Archivio/                namespace Officina.Archivio
│   ├── IArchivioVeicoli.cs  interfaccia per salvare/caricare
│   └── ArchivioVeicoli.cs   implementazione su file JSON
├── Servizi/                 namespace Officina.Servizi
│   └── Accettazione.cs      dependency injection
├── Estensioni/              namespace Officina.Estensioni
│   └── VeicoloEstensioni.cs metodi di estensione
├── Configurazione/          namespace Officina.Configurazione
│   ├── OpzioniOfficina.cs   opzioni lette da appsettings.json
│   └── ServiziOfficina.cs   AddOfficina: le registrazioni condivise da console e API
├── Database/                namespace Officina.Database
│   ├── OfficinaDbContext.cs come le classi diventano tabelle (EF Core)
│   └── ArchivioDatabase.cs  IArchivioVeicoli su database SQLite
├── Officina.Api/            progetto separato: l'API web (Passo 30)
│   ├── Program.cs           gli endpoint
│   ├── NuovoVeicolo.cs      il record della richiesta POST /veicoli
│   └── Officina.Api.http    richieste di prova
├── Officina.Tests/          progetto separato con i test xUnit
└── Guida/                   questa guida
```

## Indice dei passi

### Fondamenti della programmazione a oggetti

| Passo | Argomento | Parole chiave |
|---|---|---|
| [1](01-classi-e-proprieta.md) | Classi, proprietà, costruttori | `class`, `{ get; set; }`, `new`, `$"..."`, `var` |
| [2](02-ereditarieta.md) | Ereditarietà | `: Base`, `base(...)`, `virtual`, `override` |
| [3](03-polimorfismo.md) | Polimorfismo | `Veicolo v = new Moto(...)`, `is` |
| [4](04-classi-astratte.md) | Classi astratte | `abstract` |
| [5](05-interfacce.md) | Interfacce | `interface`, `: Base, IInterfaccia`, `is IX x` |
| [6](06-composizione.md) | Composizione | campo `private readonly`, delega |
| [7](07-tostring-e-object.md) | `ToString()` e la classe `object` | `object`, `override ToString`, `sealed` |
| [8](08-static.md) | Membri statici | `static` |
| [9](09-validazione-ed-eccezioni.md) | Validazione e proprietà complete | `value`, guard clause, `throw`, `try/catch` |

### Strumenti del linguaggio

| Passo | Argomento | Parole chiave |
|---|---|---|
| [10](10-generics.md) | Generics | `Garage<T>`, `where T : Veicolo`, `T?` |
| [11](11-linq.md) | LINQ | `Where`, `Select`, `OrderBy`, esecuzione differita |
| [12](12-uguaglianza-record-struct.md) | Uguaglianza, `record`, `struct` | `Equals`, `GetHashCode`, `==`, `HashSet` |
| [13](13-enum-e-pattern-matching.md) | Enum e pattern matching | `enum`, `switch` espressione, pattern |
| [14](14-eccezioni-personalizzate.md) | Eccezioni personalizzate | classi eccezione, ordine dei `catch`, metodo `Try...` |
| [15](15-async-await.md) | Programmazione asincrona | `async`, `await`, `Task`, `Task.WhenAll` |
| [16](16-test-xunit.md) | Test automatici | xUnit, `[Fact]`, `[Theory]`, `Assert` |
| [17](17-namespace.md) | Namespace e organizzazione | `namespace`, `using`, `global using` |

### Collezioni, file e architettura

| Passo | Argomento | Parole chiave |
|---|---|---|
| [18](18-dictionary.md) | Dizionari | `Dictionary<K,V>`, `TryGetValue`, `ToDictionary` |
| [19](19-json.md) | Salvare e caricare in JSON | `JsonSerializer`, `File.*Async`, attributi |
| [20](20-dependency-injection.md) | Dependency injection | interfacce come dipendenze, oggetti finti |
| [21](21-delegati-ed-eventi.md) | Delegati ed eventi | `Func`, `Action`, lambda, `event`, closure |
| [22](22-estensioni-e-yield.md) | Metodi di estensione e `yield return` | `this` nel parametro, sequenze pigre |

### Async avanzato e tipi avanzati

| Passo | Argomento | Parole chiave |
|---|---|---|
| [23](23-cancellation-token.md) | Annullare le operazioni async | `CancellationToken`, `CancellationTokenSource` |
| [24](24-sequenze-asincrone.md) | Sequenze asincrone | `IAsyncEnumerable`, `await foreach`, `Task.WhenEach` |
| [25](25-record-avanzati.md) | Record avanzati, uguaglianza e ordinamento | `required`, `init`, `IEquatable<T>`, `IComparable<T>` |
| [26](26-covarianza.md) | Covarianza e controvarianza (teoria) | `out T`, `in T` |

### Dal programma all'applicazione

| Passo | Argomento | Parole chiave |
|---|---|---|
| [27](27-generic-host.md) | Generic Host: dependency injection automatica, configurazione e log | `AddSingleton`, `AddTransient`, `IOptions<T>`, `ILogger<T>`, `appsettings.json` |
| [28](28-database-ef-core.md) | Database con EF Core e SQLite | `DbContext`, `DbSet<T>`, LINQ → SQL, `IDbContextFactory<T>`, transazioni |
| [29](29-concorrenza.md) | Concorrenza: thread-safety e code | `Task.Run`, race condition, `lock`, `Interlocked`, `Channel<T>` |
| [30](30-api-minimal.md) | API web con ASP.NET Core Minimal API | `MapGet`/`MapPost`/`MapDelete`, `Results`, codici HTTP, file `.http` |

## Le regole che tornano sempre

Alcune idee ricorrono in tutta la guida. Vale la pena tenerle a mente fin dall'inizio:

1. **Una regola, un posto solo.** Se la stessa logica è scritta in due punti, prima o poi i due punti diventano diversi. Esempi: la validazione della targa (Passo 9), `Verifica` nel garage (Passo 14), il ciclo di ricarica (Passo 24).
2. **Leggi gli avvisi del compilatore.** Molti errori a runtime erano già stati annunciati da un avviso (un campo mai assegnato, un valore che può essere `null`, una funzione mai usata).
3. **Sempre le graffe `{ }`** dopo `if`, `for`, `foreach`, anche per una sola riga: l'indentazione non conta per il compilatore.
4. **`=>` calcola, `{ get; set; }` memorizza.** Una proprietà con `=>` viene ricalcolata a ogni lettura.
5. **Chiedi il tipo più piccolo che ti basta.** Un parametro `IEnumerable<Veicolo>` accetta molte più cose di un `List<Veicolo>` (Passi 11 e 26).
