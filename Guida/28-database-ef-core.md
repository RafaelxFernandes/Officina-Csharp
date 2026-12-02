# Passo 28 — Database con EF Core e SQLite

[← Passo 27](27-generic-host.md) · [Indice](README.md) · [Passo 29 →](29-concorrenza.md)

**File dell'Officina:** [Database/OfficinaDbContext.cs](../Database/OfficinaDbContext.cs), [Database/ArchivioDatabase.cs](../Database/ArchivioDatabase.cs), [Program.cs](../Program.cs) (sezione 2 "Contenitore" e `MostraDatabase`), [appsettings.json](../appsettings.json)

## In breve

- Un **database** conserva i dati in modo organizzato: si può leggere **solo quello che serve**, filtrare e ordinare senza caricare tutto in memoria.
- **SQLite** è un database contenuto in un solo file (`officina.db`): non va installato niente.
- **EF Core** (Entity Framework Core) è un **ORM**: traduce tra **oggetti** C# e **tabelle** del database. Tu scrivi classi e LINQ, lui scrive l'SQL.
- Grazie all'interfaccia `IArchivioVeicoli` ([Passo 20](20-dependency-injection.md)) e al contenitore ([Passo 27](27-generic-host.md)), passare dal file JSON al database ha richiesto di cambiare **una sola riga** delle registrazioni.

## Il concetto

### Perché un database

Con un file JSON ([Passo 19](19-json.md)):

- per trovare **un** veicolo bisogna leggere e deserializzare **tutto** il file;
- per una domanda come "le moto dopo il 2020" bisogna caricare tutto e filtrare in memoria;
- due programmi che scrivono nello stesso momento si sovrascrivono a vicenda.

Un database risolve questi problemi: i dati sono in **tabelle**, e le domande si fanno con il linguaggio **SQL**, eseguito dal database stesso.

### Oggetti e tabelle

| Mondo C# | Mondo database |
|---|---|
| classe (`Libro`) | tabella (`Libri`) |
| oggetto (`new Libro(...)`) | riga |
| proprietà (`Titolo`) | colonna |
| proprietà che identifica l'oggetto (`Isbn`) | **chiave primaria** |
| query LINQ (`Where`, `OrderBy`) | query SQL (`WHERE`, `ORDER BY`) |

### Il `DbContext`: la "sessione" con il database

```csharp
using Microsoft.EntityFrameworkCore;

public class BibliotecaDbContext : DbContext
{
    // Le opzioni (quale database, dove si trova) arrivano dall'esterno
    public BibliotecaDbContext(DbContextOptions<BibliotecaDbContext> opzioni) : base(opzioni)
    {
    }

    // Una "tabella": si interroga con LINQ
    public DbSet<Libro> Libri => Set<Libro>();

    // Come le classi diventano tabelle, quando le convenzioni non bastano
    protected override void OnModelCreating(ModelBuilder modello)
    {
        modello.Entity<Libro>().HasKey(l => l.Isbn);   // la chiave primaria
    }
}
```

- `DbContext` è la classe madre fornita da EF Core: la tua classe eredita da lei ([Passo 2](02-ereditarieta.md)).
- `DbSet<Libro>` si legge "insieme **di** Libro": rappresenta la tabella.
- `OnModelCreating` è un metodo `virtual` di `DbContext` che si ridefinisce con `override`: è il posto dove si descrive la struttura del database (questa descrizione si chiama **modello**).

Per molte cose EF Core segue delle **convenzioni**: una proprietà `int` diventa una colonna `INTEGER`, una `string` una colonna `TEXT`, una proprietà che si chiama `Id` diventa la chiave. In `OnModelCreating` si scrive solo ciò che non si può indovinare.

### Leggere: LINQ che diventa SQL

```csharp
await using var db = await fabbrica.CreateDbContextAsync();   // apro una sessione

List<Libro> recenti = await db.Libri
    .Where(l => l.Anno > 2000)
    .OrderBy(l => l.Titolo)
    .ToListAsync();          // QUI la query parte, ed è il database a eseguirla
```

Sembra il LINQ del [Passo 11](11-linq.md), e infatti si scrive allo stesso modo. La differenza è **chi esegue la query**:

- su una `List<T>`, C# scorre gli elementi in memoria;
- su un `DbSet<T>`, EF Core **traduce** la catena in SQL e la manda al database, che restituisce solo le righe che servono.

È ancora **esecuzione differita**: finché non chiami `ToListAsync()` (o `FirstOrDefaultAsync()`, `CountAsync()`...), non parte niente. Per vedere l'SQL che verrà generato, senza eseguirlo, si usa `.ToQueryString()`.

**`await using`** è il `using` del [Passo 23](23-cancellation-token.md) per gli oggetti che si chiudono in modo asincrono: alla fine del blocco la sessione viene chiusa.

### Scrivere: `Add` e `SaveChangesAsync`

```csharp
db.Libri.Add(new Libro(...));    // la modifica è solo in memoria
await db.SaveChangesAsync();     // ora EF Core scrive nel database
```

Il `DbContext` **tiene traccia** degli oggetti che gli passi e di quelli che legge (*change tracking*): al `SaveChangesAsync` scrive tutte le modifiche insieme. Per le letture che non modificherai, `.AsNoTracking()` dice di non tenerne traccia: è più leggero.

### Come vengono ricreati gli oggetti

Come per il JSON ([Passo 19](19-json.md)): se una proprietà non ha `set`, EF Core passa dal **costruttore**, abbinando i parametri alle proprietà per nome (`targa` ↔ `Targa`). Quindi la validazione nel costruttore viene eseguita anche quando un oggetto viene letto dal database.

### Gerarchie di classi: una tabella sola

Per una classe astratta con figlie, EF Core usa **una sola tabella** per tutta la famiglia, con una colonna **discriminatore** che indica la classe di ogni riga (lo stesso ruolo di `"$tipo"` nel JSON). Le proprietà che esistono solo in alcune figlie diventano colonne che restano **vuote** (`NULL`) per le altre.

### Il `DbContext` vive poco: la fabbrica

Un `DbContext` va **aperto, usato e chiuso**, e non va usato da due operazioni nello stesso momento. Un servizio **singleton** non deve quindi tenerne uno per sempre: è la regola del [Passo 27](27-generic-host.md), *un singleton non dipende da servizi più brevi*.

La soluzione è ricevere una **fabbrica**, `IDbContextFactory<T>`, che crea un `DbContext` nuovo ogni volta che serve:

```csharp
await using var db = await _fabbrica.CreateDbContextAsync();   // nuovo, solo per questa operazione
// ... lavoro ...
// alla fine del metodo, "await using" lo chiude
```

### Transazioni: tutto o niente

```csharp
await using var transazione = await db.Database.BeginTransactionAsync();
// ... più operazioni ...
await transazione.CommitAsync();   // conferma tutte le operazioni insieme
```

Se qualcosa va storto prima del `CommitAsync` (un'eccezione, un'interruzione), **nessuna** delle operazioni resta nel database.

### L'ordine non è garantito

Come per il dizionario ([Passo 18](18-dictionary.md)): un database restituisce le righe nell'ordine che gli è più comodo (spesso quello della chiave), non quello di inserimento. Se serve un ordine, si chiede con `OrderBy`.

### Creare il database

`db.Database.EnsureCreatedAsync()` crea il file e le tabelle se non esistono. È il modo più semplice, adatto a un progetto di studio. Nei progetti reali, dove la struttura del database cambia nel tempo, si usano le **migrazioni** (`dotnet ef migrations add ...`), che aggiornano il database senza perdere i dati.

## Nell'Officina

### Pacchetti e configurazione

In [Officina.csproj](../Officina.csproj):

```xml
<PackageReference Include="Microsoft.EntityFrameworkCore.Sqlite" Version="10.0.15" />
<PackageReference Include="Microsoft.Extensions.Hosting" Version="10.0.15" />
```

**Attenzione alle versioni:** EF Core 11 funziona solo con .NET 11, mentre il progetto è su .NET 10. Si usano quindi i pacchetti 10.x, ed è buona abitudine tenere tutti i pacchetti Microsoft sulla stessa versione del runtime.

In [appsettings.json](../appsettings.json), la **stringa di connessione** (l'"indirizzo" del database):

```json
"ConnectionStrings":
{
    "Officina": "Data Source=officina.db"
}
```

### Il `DbContext`

[Database/OfficinaDbContext.cs](../Database/OfficinaDbContext.cs):

```csharp
public class OfficinaDbContext : DbContext
{
    public OfficinaDbContext(DbContextOptions<OfficinaDbContext> opzioni) : base(opzioni)
    {
    }

    public DbSet<Veicolo> Veicoli => Set<Veicolo>();

    protected override void OnModelCreating(ModelBuilder modello)
    {
        var veicolo = modello.Entity<Veicolo>();

        // La targa identifica ogni riga (chiave primaria): è immutabile, perfetta come chiave
        veicolo.HasKey(v => v.Targa);

        // Enum salvato come testo ("Diesel") invece che come numero (1)
        veicolo.Property(v => v.Alimentazione).HasConversion<string>();

        // Una sola tabella per tutta la famiglia: la colonna "Tipo" dice quale classe creare
        veicolo.HasDiscriminator<string>("Tipo")
            .HasValue<Auto>("auto")
            .HasValue<Moto>("moto")
            .HasValue<AutoElettrica>("autoelettrica")
            .HasValue<MotoElettrica>("motoelettrica");

        // Il proprietario non ha una tabella sua: le sue proprietà diventano colonne del veicolo
        veicolo.ComplexProperty(v => v.Proprietario);

        // LivelloBatteria non ha set: va dichiarata. HasColumnName: le due classi usano la STESSA colonna
        modello.Entity<AutoElettrica>().Property(a => a.LivelloBatteria).HasColumnName("LivelloBatteria");
        modello.Entity<MotoElettrica>().Property(m => m.LivelloBatteria).HasColumnName("LivelloBatteria");
    }
}
```

`var veicolo = modello.Entity<Veicolo>();` salva in una variabile la "configurazione della classe `Veicolo`", per non ripetere `modello.Entity<Veicolo>()` a ogni riga. Le righe che seguono la configurano un pezzo alla volta.

La tabella che ne risulta (output di `GenerateCreateScript()`):

```sql
CREATE TABLE "Veicoli" (
    "Targa" TEXT NOT NULL CONSTRAINT "PK_Veicoli" PRIMARY KEY,
    "Marca" TEXT NOT NULL,
    "Anno" INTEGER NOT NULL,
    "Alimentazione" TEXT NOT NULL,
    "Tipo" TEXT NOT NULL,
    "Proprietario_CodiceFiscale" TEXT NULL,
    "Proprietario_Cognome" TEXT NULL,
    "Proprietario_Nome" TEXT NULL,
    "Proprietario_Telefono" TEXT NULL,
    "NumeroPorte" INTEGER NULL,
    "LivelloBatteria" INTEGER NULL,
    "Cilindrata" INTEGER NULL
);
```

Cosa notare:

- Le colonne comuni (`Targa`, `Marca`, `Anno`...) sono `NOT NULL`; quelle delle figlie (`NumeroPorte`, `Cilindrata`, `LivelloBatteria`) possono essere vuote: un'auto non ha cilindrata.
- `NumeroRuote` non è una colonna: è calcolata (`=> 4`), non c'è niente da salvare.
- `TotaleCreati` non è una colonna: è `static`, appartiene alla classe e non al singolo veicolo.
- **Nessuna classe del progetto è stata modificata** per il database: tutta la configurazione sta nel `DbContext`.

### L'archivio su database

[Database/ArchivioDatabase.cs](../Database/ArchivioDatabase.cs) implementa la stessa interfaccia dell'archivio su file:

```csharp
public class ArchivioDatabase : IArchivioVeicoli
{
    // Non un DbContext, ma la FABBRICA: l'archivio è un singleton, un DbContext deve vivere poco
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
        await using var transazione = await db.Database.BeginTransactionAsync();

        await db.Veicoli.ExecuteDeleteAsync();   // DELETE direttamente nel database, senza caricare le righe
        db.Veicoli.AddRange(veicoli);            // per ora solo in memoria...
        await db.SaveChangesAsync();             // ...ora gli INSERT

        await transazione.CommitAsync();
    }
}
```

`ExecuteDeleteAsync()` cancella le righe con un'unica istruzione SQL, senza prima caricarle come oggetti.

### Le registrazioni: cambia una riga

Nella sezione 2 di [Program.cs](../Program.cs):

```csharp
// Passo 27: archivio su file JSON (sostituito dal database nel Passo 28)
// builder.Services.AddSingleton<IArchivioVeicoli>(sp => new ArchivioVeicoli(
//     sp.GetRequiredService<IOptions<OpzioniOfficina>>().Value.PercorsoArchivio));

// Passo 28: archivio su database SQLite. Accettazione non cambia: chiede sempre un IArchivioVeicoli
builder.Services.AddDbContextFactory<OfficinaDbContext>(opzioni =>
    opzioni.UseSqlite(builder.Configuration.GetConnectionString("Officina")));
builder.Services.AddSingleton<IArchivioVeicoli, ArchivioDatabase>();
```

La registrazione della fabbrica, smontata come nel [Passo 27](27-generic-host.md):

```csharp
string? stringa = builder.Configuration.GetConnectionString("Officina");   // "Data Source=officina.db"

builder.Services.AddDbContextFactory<OfficinaDbContext>(   // registra la fabbrica di OfficinaDbContext...
    opzioni => opzioni.UseSqlite(stringa));                // ...e le dice: usa SQLite, con questa stringa
```

La lambda `opzioni => ...` riceve un oggetto di configurazione e gli dice **quale database** usare. È lo stesso schema delle factory del Passo 27: una funzione che il sistema chiama quando serve.

`GetConnectionString` è un **metodo di estensione** ([Passo 22](22-estensioni-e-yield.md)) che sta nel namespace `Microsoft.Extensions.Configuration`, non incluso tra i `using` automatici: senza `using Microsoft.Extensions.Configuration;` il compilatore dà l'errore *CS1501*.

Subito dopo `Build()` il database viene creato, se non esiste:

```csharp
var fabbricaDb = servizi.GetRequiredService<IDbContextFactory<OfficinaDbContext>>();
await using (var db = await fabbricaDb.CreateDbContextAsync())
{
    await db.Database.EnsureCreatedAsync();
}
```

`Accettazione` non è stata toccata. Lanciando il programma due volte, alla seconda tutti i veicoli risultano "già presente": i dati ora stanno in `officina.db` (escluso dal repository nel `.gitignore`).

### LINQ sul database

Sezione `MostraDatabase` di [Program.cs](../Program.cs):

```csharp
var motoRecenti = db.Veicoli
    .OfType<Moto>()                 // solo le Moto (e figlie)
    .Where(m => m.Anno > 2000)
    .OrderBy(m => m.Targa);         // il database non garantisce l'ordine: se serve, lo chiedo

Console.WriteLine(motoRecenti.ToQueryString());   // l'SQL, senza eseguirlo

List<Moto> risultato = await motoRecenti.AsNoTracking().ToListAsync();   // QUI la query parte
```

L'SQL generato:

```sql
SELECT "v"."Targa", "v"."Alimentazione", "v"."Anno", "v"."Marca", "v"."Tipo", "v"."Cilindrata", ...
FROM "Veicoli" AS "v"
WHERE "v"."Tipo" IN ('moto', 'motoelettrica') AND "v"."Anno" > 2000
ORDER BY "v"."Targa"
```

`OfType<Moto>()` diventa una condizione sulla colonna `Tipo`, e comprende anche `'motoelettrica'`: una `MotoElettrica` **è** una `Moto` ([Passo 3](03-polimorfismo.md)), ed EF Core conosce la gerarchia.

### Un dettaglio sui log

Nell'output di `MostraAccettazione` a volte una riga `info:` compare **dopo** la riga `registrato` a cui si riferisce. Il logger della console scrive da un thread separato per non rallentare il programma: l'ordine rispetto ai `Console.WriteLine` non è garantito.

## Da ricordare

- ORM: classe ↔ tabella, oggetto ↔ riga, proprietà ↔ colonna. EF Core scrive l'SQL al posto tuo.
- `DbContext` = sessione; `DbSet<T>` = tabella; `OnModelCreating` = ciò che le convenzioni non indovinano.
- LINQ su un `DbSet` diventa SQL eseguito dal database; parte con `ToListAsync()`; `ToQueryString()` mostra l'SQL.
- `Add` + `SaveChangesAsync` per scrivere; `AsNoTracking` per le sole letture.
- Un `DbContext` vive poco: nei singleton si usa `IDbContextFactory<T>` e `await using`.
- Gerarchie in una tabella con discriminatore; transazioni per il "tutto o niente"; l'ordine si chiede con `OrderBy`.
- Versioni dei pacchetti allineate al runtime (.NET 10 → pacchetti 10.x).

---

[← Passo 27](27-generic-host.md) · [Indice](README.md) · [Passo 29 →](29-concorrenza.md)
