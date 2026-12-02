# Officina — imparare C# passo per passo

Un progetto in **C# / .NET 10** costruito un passo alla volta per studiare il linguaggio: dalla prima classe fino a `async`, dependency injection, database con EF Core, concorrenza e un'API web con ASP.NET Core.

Il dominio è un'**officina di veicoli**: auto e moto (anche elettriche), un garage generico, il calcolo del bollo, la ricarica delle batterie, un archivio (su file JSON e poi su database SQLite) e i proprietari dei veicoli. Ogni concetto del linguaggio è applicato a un pezzo dell'officina.

## La guida

La cartella **[Guida/](Guida/README.md)** contiene la spiegazione di ogni passo, un file per passo, in italiano. Ogni documento spiega il concetto da zero con un esempio generico e poi mostra dove e come è usato nel codice dell'Officina.

👉 **Si parte da [Guida/README.md](Guida/README.md).**

| Blocco | Passi | Argomenti |
|---|---|---|
| Fondamenti | 1–9 | classi, ereditarietà, polimorfismo, classi astratte, interfacce, composizione, `static`, validazione ed eccezioni |
| Strumenti del linguaggio | 10–17 | generics, LINQ, uguaglianza e `record`, enum e pattern matching, eccezioni personalizzate, `async`/`await`, test con xUnit, namespace |
| Collezioni, file e architettura | 18–22 | `Dictionary`, JSON, dependency injection, delegati ed eventi, metodi di estensione e `yield return` |
| Async e tipi avanzati | 23–26 | `CancellationToken`, `IAsyncEnumerable`, record con `required`/`init`, `IComparable`, covarianza |
| Dal programma all'applicazione | 27–30 | Generic Host (contenitore di dependency injection, `appsettings.json`, `ILogger`), database con EF Core e SQLite, concorrenza (`lock`, `Channel<T>`), API web con ASP.NET Core Minimal API |

## Requisiti

- [.NET SDK 10](https://dotnet.microsoft.com/download)
- Un editor: consigliato **VS Code** con l'estensione **C# Dev Kit**

## Come si usa

Dalla cartella del progetto:

```bash
dotnet run                      # esegue il programma
dotnet test Officina.Tests      # esegue tutti i test automatici
dotnet build                    # compila e mostra errori e avvisi
dotnet run --project Officina.Api   # avvia l'API web su http://localhost:5088 (Ctrl+C per fermarla)
```

Con l'API avviata, `http://localhost:5088/veicoli` si apre direttamente nel browser. Per le altre richieste (`POST`, `DELETE`) c'è [Officina.Api/Officina.Api.http](Officina.Api/Officina.Api.http), da usare in VS Code con l'estensione **REST Client**. L'API ha il suo `appsettings.json` e il suo database (`Officina.Api/officina.db`).

[Program.cs](Program.cs) è diviso in sezioni, una per argomento. In cima al file c'è l'elenco delle chiamate (`MostraLinq(veicoli);`, `await MostraArchivio(veicoli);`, ...): commenta quelle che non ti interessano per vedere solo l'output che ti serve.

Le sezioni dei Passi 19 e 20 creano due file, `veicoli.json` e `accettazione.json`, nella cartella da cui lanci il programma. Non sono nel repository (vedi `.gitignore`). Cancellando `accettazione.json` l'accettazione riparte da zero.

## Struttura

```
Officina/
├── Program.cs            punto di ingresso: crea i veicoli, prepara il contenitore, chiama le sezioni "Mostra..."
├── appsettings.json      impostazioni (percorso dell'archivio, capienza del garage, livelli di log)
├── Configurazione/       OpzioniOfficina (letta da appsettings.json) e AddOfficina (registrazioni condivise)
├── Veicoli/              Veicolo (astratta), Auto, Moto, elettriche, Alimentazione, Proprietario
├── Ricarica/             IRicaricabile, Batteria, StazioneRicarica, CodaRicarica
├── Parcheggio/           Garage<T> ed eccezioni del garage
├── Bollo/                CalcolatoreBollo
├── Archivio/             IArchivioVeicoli e archivio su file JSON
├── Database/             OfficinaDbContext (EF Core) e archivio su database SQLite
├── Servizi/              Accettazione (dependency injection)
├── Estensioni/           metodi di estensione sui veicoli
├── Officina.Api/         API web (ASP.NET Core Minimal API) che usa le classi dell'Officina
├── Officina.Tests/       progetto di test xUnit (anche test di integrazione dell'API)
└── Guida/                la guida, un file per passo
```

Ogni cartella corrisponde a un namespace (`Officina.Veicoli`, `Officina.Ricarica`, ...).

## Stato

- ✅ Passi 1–30 completati, con guida e test: blocco "Dal programma all'applicazione" concluso.
