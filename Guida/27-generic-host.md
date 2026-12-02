# Passo 27 — Generic Host: dependency injection automatica, configurazione e log

[← Passo 26](26-covarianza.md) · [Indice](README.md) · [Passo 28 →](28-database-ef-core.md)

**File dell'Officina:** [Program.cs](../Program.cs) (sezione 2 "Contenitore" e `MostraHost`), [appsettings.json](../appsettings.json), [Configurazione/OpzioniOfficina.cs](../Configurazione/OpzioniOfficina.cs), [Servizi/Accettazione.cs](../Servizi/Accettazione.cs), [Officina.csproj](../Officina.csproj)

## In breve

- Il **Generic Host** è un pacchetto di .NET (`Microsoft.Extensions.Hosting`) che dà tre strumenti insieme: un **contenitore** di dependency injection, la **configurazione** da file e i **log**.
- Il **contenitore** crea gli oggetti al posto tuo: tu **registri** come si crea ogni servizio, lui li costruisce (con tutte le loro dipendenze) quando qualcuno li **chiede**.
- La **configurazione** sposta fuori dal codice i valori che possono cambiare (percorsi, limiti) in `appsettings.json`.
- I **log** (`ILogger<T>`) sostituiscono i `Console.WriteLine` "di servizio": hanno un livello di gravità e si possono filtrare senza toccare il codice.

## Prima di tutto: leggere i tipi "uno dentro l'altro"

In questo passo compaiono righe come questa:

```csharp
sp.GetRequiredService<IOptions<OpzioniOfficina>>().Value.PercorsoArchivio
```

Sembra complicata, ma è fatta solo di pezzi già visti. La chiave è leggere le parentesi angolari `< >` come **"di che cosa"** ([Passo 10](10-generics.md)).

### Un tipo generico alla volta

| Tipo | Si legge | Cosa contiene |
|---|---|---|
| `List<Veicolo>` | "lista **di** Veicolo" | tanti `Veicolo` |
| `Garage<Veicolo>` | "garage **di** Veicolo" | veicoli parcheggiati |
| `IOptions<OpzioniOfficina>` | "scatola di opzioni **con dentro** un `OpzioniOfficina`" | un solo oggetto, che si tira fuori con `.Value` |
| `ILogger<Accettazione>` | "logger **per** Accettazione" | niente: qui `<Accettazione>` è solo un'**etichetta** che dice chi scrive il messaggio |

`IOptions<T>` è come una **scatola**: il contenitore ti dà la scatola, e il contenuto (le opzioni vere) lo prendi con `.Value`.

### Smontare la riga lunga

Le parentesi angolari si leggono **dall'esterno verso l'interno**:

```
GetRequiredService< IOptions< OpzioniOfficina > >()
                   └─────────────────────────────┘   cosa chiedo al contenitore: una IOptions<OpzioniOfficina>
                             └───────────────┘       cosa c'è dentro la scatola: un OpzioniOfficina
```

- Le `< >` **esterne** appartengono al **metodo** `GetRequiredService`: dicono **quale servizio** voglio.
- Le `< >` **interne** appartengono al **tipo** `IOptions`: dicono **cosa c'è nella scatola**.
- I due `>>` di fila alla fine chiudono, in ordine, prima `IOptions<...>` e poi `GetRequiredService<...>`.

La riga lunga fa **tre passaggi**. Scritti uno per riga:

```csharp
IOptions<OpzioniOfficina> scatola = sp.GetRequiredService<IOptions<OpzioniOfficina>>();  // 1. chiedo la scatola
OpzioniOfficina opzioni = scatola.Value;                                                  // 2. la apro
string percorso = opzioni.PercorsoArchivio;                                               // 3. leggo il valore
```

Le due forme sono **identiche**: la versione su una riga concatena i tre passaggi con il punto, come una catena LINQ ([Passo 11](11-linq.md)). Se una riga ti confonde, riscrivila così, un passaggio alla volta, con il tipo esplicito a sinistra.

### Le lambda `sp => ...`

Nelle registrazioni compare anche una lambda ([Passo 21](21-delegati-ed-eventi.md)):

```csharp
builder.Services.AddSingleton<IArchivioVeicoli>(sp => new ArchivioVeicoli(...));
```

Si legge: "quando qualcuno chiede un `IArchivioVeicoli`, **esegui questa funzione**". Il parametro `sp` (da *service provider*) è **il contenitore stesso**: dentro la funzione lo usi per chiedere altri servizi che ti servono per costruire l'oggetto. La funzione non viene eseguita subito, ma solo quando qualcuno chiede il servizio (e, per un singleton, una volta sola).

## Il problema

Nel [Passo 20](20-dependency-injection.md) la dependency injection era fatta **a mano**:

```csharp
IArchivioVeicoli archivio = new ArchivioVeicoli("accettazione.json");
var accettazione = new Accettazione(archivio);
```

Con due classi va bene. Ma in un'applicazione vera le classi sono decine, ognuna con le sue dipendenze, che a loro volta hanno le loro: scrivere tutti i `new` nell'ordine giusto diventa un lavoro a sé. In più:

- `"accettazione.json"` è **scritto nel codice**: per cambiarlo bisogna ricompilare;
- `Console.WriteLine` non distingue un'informazione da un problema e non si può "spegnere".

## Le tre fasi del contenitore

```
 FASE 1 - REGISTRARE            FASE 2 - COSTRUIRE          FASE 3 - CHIEDERE
 builder.Services.Add...(...)   builder.Build()             servizi.GetRequiredService<X>()

 "X si crea così"          -->  il contenitore è pronto -->  "dammi un X": lui lo crea
 "Y si crea così"               (niente più registrazioni)    con tutte le sue dipendenze
```

### Fase 1: registrare

```csharp
var builder = Host.CreateApplicationBuilder(args);   // legge appsettings.json e prepara i log

builder.Services.AddTransient<ServizioPrestiti>();             // la classe, così com'è
builder.Services.AddSingleton<ICatalogo, CatalogoSuFile>();    // "chi chiede ICatalogo riceve un CatalogoSuFile"
builder.Services.AddSingleton<ICatalogo>(sp => new CatalogoSuFile("catalogo.json"));   // con una funzione (factory)
```

| Forma | Quando usarla |
|---|---|
| `Add...<Classe>()` | la classe si può costruire solo con servizi registrati |
| `Add...<IInterfaccia, Classe>()` | chi chiede l'interfaccia deve ricevere quella classe |
| `Add...<IInterfaccia>(sp => new Classe(...))` | il costruttore chiede anche valori che il contenitore non conosce (una stringa, un numero) |

### Fase 2: costruire

```csharp
using var host = builder.Build();
```

Da qui le registrazioni sono chiuse. `using` fa sì che, alla fine del programma, il contenitore rilasci i servizi che ha creato.

### Fase 3: chiedere

```csharp
var prestiti = host.Services.GetRequiredService<ServizioPrestiti>();
```

`host.Services` è di tipo `IServiceProvider`: il "distributore" dei servizi. `GetRequiredService<T>()` lancia `InvalidOperationException` (*"No service for type ... has been registered"*) se `T` non è registrato, così una registrazione dimenticata si scopre subito.

### Cosa succede quando chiedi un servizio

Il contenitore guarda il **costruttore** della classe richiesta, e per ogni parametro chiede a sé stesso un servizio di quel tipo. Lo fa in modo ricorsivo, finché non ha tutto. Per l'Officina, chiedere un'`Accettazione` produce questa catena:

```
GetRequiredService<Accettazione>()
│
└─ new Accettazione(IArchivioVeicoli archivio, ILogger<Accettazione> log)
   │
   ├─ IArchivioVeicoli?  registrato con una factory  ──>  esegue  sp => new ArchivioVeicoli(...)
   │                                                      │
   │                                                      └─ IOptions<OpzioniOfficina>?  registrato con Configure
   │                                                         └─ legge la sezione "Officina" di appsettings.json
   │
   └─ ILogger<Accettazione>?  registrato automaticamente dal Host
```

Tu scrivi solo `GetRequiredService<Accettazione>()`: tutto il resto lo fa il contenitore.

Se un parametro del costruttore **non** è un servizio registrato (per esempio un `int`), il contenitore non sa cosa passare e lancia un'eccezione: in quel caso serve una factory.

### Quanto vive un servizio

| Registrazione | Quante istanze | Uso tipico |
|---|---|---|
| `AddSingleton` | **una sola** per tutto il programma | oggetti con stato condiviso o costosi da creare: un archivio, una cache, un garage |
| `AddTransient` | **una nuova** ogni volta che viene chiesta | oggetti leggeri senza stato proprio: un servizio che coordina altri servizi |
| `AddScoped` | una per "ambito" | nelle applicazioni web: una per ogni richiesta HTTP |

**Regola:** un singleton non deve dipendere da un servizio transient o scoped. Lo terrebbe vivo per sempre, cambiandone di fatto la durata.

## La configurazione: `appsettings.json`

I valori che possono cambiare vanno in un file JSON accanto al programma:

```json
{
  "Biblioteca": {
    "PercorsoCatalogo": "catalogo.json",
    "MaxPrestiti": 3
  }
}
```

Si legge in una **classe di opzioni**. Le proprietà devono avere `set`: il sistema crea l'oggetto vuoto, poi assegna i valori trovati nel file. Quelli che mancano restano al valore di default.

```csharp
public class OpzioniBiblioteca
{
    public string PercorsoCatalogo { get; set; } = "catalogo.json";
    public int MaxPrestiti { get; set; } = 3;
}

// collega la sezione "Biblioteca" del file alla classe
builder.Services.Configure<OpzioniBiblioteca>(builder.Configuration.GetSection("Biblioteca"));
```

Chi ne ha bisogno chiede `IOptions<OpzioniBiblioteca>` (la scatola) e legge `.Value` (il contenuto).

### I livelli della configurazione

Lo stesso valore si può sovrascrivere senza toccare il file. In ordine di priorità, dal più debole al più forte:

1. `appsettings.json`
2. **variabili d'ambiente**: `__` (due trattini bassi) separa le sezioni
3. argomenti della riga di comando

```powershell
$env:Biblioteca__MaxPrestiti = "10"; dotnet run     # MaxPrestiti vale 10
Remove-Item Env:\Biblioteca__MaxPrestiti            # toglie la variabile
```

È così che la stessa applicazione usa impostazioni diverse sul tuo PC e su un server.

## I log: `ILogger<T>`

Ogni classe riceve il suo logger dal costruttore, come qualsiasi altra dipendenza:

```csharp
public class ServizioPrestiti
{
    private readonly ILogger<ServizioPrestiti> _log;

    public ServizioPrestiti(ILogger<ServizioPrestiti> log)
    {
        _log = log;
    }

    public void Presta(string titolo, string utente)
    {
        _log.LogInformation("Prestito di {Titolo} a {Utente}", titolo, utente);
    }
}
```

```
info: Biblioteca.ServizioPrestiti[0]
      Prestito di Il Gattopardo a Anna
```

- La prima riga indica il **livello** (`info`) e la **categoria**, cioè il nome completo della classe, che viene dal `T` di `ILogger<T>`.
- **Livelli**, dal meno al più grave: `LogTrace`, `LogDebug`, `LogInformation`, `LogWarning`, `LogError`, `LogCritical`.
- **Quali livelli si vedono** lo decide la configurazione, non il codice:

  ```json
  "Logging": { "LogLevel": { "Default": "Information", "Microsoft": "Warning" } }
  ```

  Si vedono i messaggi da `Information` in su; per le categorie che iniziano con `Microsoft` (i messaggi interni di .NET) solo da `Warning` in su.
- **Niente `$"..."` nei log.** Si scrive un **modello** con i segnaposto (`{Titolo}`) e i valori a parte. Il sistema conserva `Titolo` come **dato separato**: strumenti di log più avanzati permettono poi di cercare "tutti i messaggi dove `Utente` è Anna".
- **Nei test** si passa `NullLogger<T>.Instance`, un logger che scarta tutto.

## Nell'Officina

### Il pacchetto

In [Officina.csproj](../Officina.csproj), aggiunto con `dotnet add package Microsoft.Extensions.Hosting`:

```xml
<ItemGroup>
  <PackageReference Include="Microsoft.Extensions.Hosting" Version="11.0.0" />
</ItemGroup>
```

### La configurazione

[appsettings.json](../appsettings.json):

```json
{
    "Logging": { "LogLevel": { "Default": "Information", "Microsoft": "Warning" } },
    "Officina": {
        "PercorsoArchivio": "accettazione.json",
        "CapienzaGarage": 5
    }
}
```

[Configurazione/OpzioniOfficina.cs](../Configurazione/OpzioniOfficina.cs):

```csharp
namespace Officina.Configurazione;

public class OpzioniOfficina
{
    public string PercorsoArchivio { get; set; } = "accettazione.json";
    public int CapienzaGarage { get; set; } = 5;
}
```

Il namespace è `Officina.Configurazione` (cartella = namespace, [Passo 17](17-namespace.md)), e **non** `Officina.OpzioniOfficina`: un namespace con lo stesso nome di una classe crea ambiguità (errore *CS0118*, "è uno spazio dei nomi ma è usato come un tipo").

### Il contenitore

La sezione 2 di [Program.cs](../Program.cs):

```csharp
var builder = Host.CreateApplicationBuilder(args);   // legge anche appsettings.json e prepara i log

// Fase 1 - REGISTRARE: "quando qualcuno chiede X, ecco come crearlo"
builder.Services.Configure<OpzioniOfficina>(builder.Configuration.GetSection("Officina"));

builder.Services.AddSingleton<IArchivioVeicoli>(sp => new ArchivioVeicoli(
    sp.GetRequiredService<IOptions<OpzioniOfficina>>().Value.PercorsoArchivio));
builder.Services.AddSingleton(sp => new Garage<Veicolo>(
    sp.GetRequiredService<IOptions<OpzioniOfficina>>().Value.CapienzaGarage));
builder.Services.AddTransient<Accettazione>();

// Fase 2 - COSTRUIRE: da qui le registrazioni sono chiuse
using var host = builder.Build();

// Fase 3 - CHIEDERE: le sezioni ricevono "servizi" e chiedono quello che serve con GetRequiredService<X>()
IServiceProvider servizi = host.Services;
```

Le tre registrazioni, una per una:

- **`IArchivioVeicoli`**, singleton con factory. Il costruttore di `ArchivioVeicoli` chiede una `string` (il percorso), che il contenitore non conosce. La factory apre la scatola delle opzioni e passa `PercorsoArchivio`.
- **`Garage<Veicolo>`**, singleton con factory. Stesso motivo: il costruttore chiede un `int` (la capienza). Senza factory (`AddSingleton<Garage<Veicolo>>()`) il programma compila, ma va in crash la prima volta che qualcuno chiede il garage. Qui `AddSingleton` non ha `<...>`: il tipo lo deduce il compilatore da ciò che la lambda restituisce.
- **`Accettazione`**, transient senza factory. Il suo costruttore chiede solo servizi registrati (`IArchivioVeicoli` e `ILogger<Accettazione>`), quindi il contenitore sa costruirla da solo.

### Il logger in `Accettazione`

[Servizi/Accettazione.cs](../Servizi/Accettazione.cs):

```csharp
public class Accettazione
{
    private readonly IArchivioVeicoli _archivioVeicoli;
    private readonly ILogger<Accettazione> _log;

    public Accettazione(IArchivioVeicoli archivioVeicoli, ILogger<Accettazione> log)
    {
        _archivioVeicoli = archivioVeicoli;
        _log = log;
    }

    public async Task<bool> RegistraAsync(Veicolo veicolo)
    {
        List<Veicolo> veicoli = await _archivioVeicoli.CaricaAsync();

        if (veicoli.Contains(veicolo))
        {
            _log.LogWarning("Targa {Targa} già presente.", veicolo.Targa);
            return false;
        }

        veicoli.Add(veicolo);
        await _archivioVeicoli.SalvaAsync(veicoli);

        _log.LogInformation("Veicolo registrato: {Targa}.", veicolo.Targa);
        return true;
    }
}
```

Nelle sezioni di `Program.cs` non ci sono più `new` per questi servizi:

```csharp
static async Task MostraAccettazione(List<Veicolo> veicoli, IServiceProvider servizi)
{
    var accettazione = servizi.GetRequiredService<Accettazione>();   // archivio e logger li mette il contenitore
    // ...
}
```

Output (con `accettazione.json` già esistente da un'esecuzione precedente):

```
warn: Officina.Servizi.Accettazione[0]
      Targa A1 già presente.
  A1    già presente
```

### Verificare la durata dei servizi

Sezione `MostraHost` di [Program.cs](../Program.cs):

```csharp
var opzioni = servizi.GetRequiredService<IOptions<OpzioniOfficina>>().Value;
Console.WriteLine($"  PercorsoArchivio: {opzioni.PercorsoArchivio}");
Console.WriteLine($"  CapienzaGarage:   {opzioni.CapienzaGarage}");

var garage1 = servizi.GetRequiredService<Garage<Veicolo>>();
var garage2 = servizi.GetRequiredService<Garage<Veicolo>>();
Console.WriteLine($"  Garage (singleton), stesso oggetto? {ReferenceEquals(garage1, garage2)}");          // True

var accettazione1 = servizi.GetRequiredService<Accettazione>();
var accettazione2 = servizi.GetRequiredService<Accettazione>();
Console.WriteLine($"  Accettazione (transient), stesso oggetto? {ReferenceEquals(accettazione1, accettazione2)}");   // False
```

### Tre prove da fare

1. In `appsettings.json` metti `"Default": "Warning"` e rilancia **senza ricompilare**: spariscono le righe `info:`.
2. `$env:Officina__CapienzaGarage = "2"; dotnet run`: la capienza diventa 2 senza toccare il file. Poi `Remove-Item Env:\Officina__CapienzaGarage`.
3. Commenta `AddTransient<Accettazione>()`: compare *"No service for type 'Officina.Servizi.Accettazione' has been registered."*

## Da ricordare

- Tipi annidati: leggi le `< >` dall'esterno verso l'interno; se una riga confonde, spezzala in passaggi con il tipo esplicito.
- `IOptions<T>` è una scatola: il contenuto si prende con `.Value`. In `ILogger<T>`, `T` è solo un'etichetta.
- Contenitore: **registrare** (`Add...`), **costruire** (`Build`), **chiedere** (`GetRequiredService<T>`).
- Factory `sp => new ...` quando il costruttore chiede valori che non sono servizi; `sp` è il contenitore.
- Singleton = uno per sempre; Transient = uno nuovo a ogni richiesta; un singleton non dipende da servizi più brevi.
- Valori variabili in `appsettings.json`, letti con una classe di opzioni (proprietà con `set`); sovrascrivibili con variabili d'ambiente (`Sezione__Chiave`).
- Log con `ILogger<T>`, livelli filtrati dalla configurazione, modelli con `{Segnaposto}` e mai `$"..."`.

---

[← Passo 26](26-covarianza.md) · [Indice](README.md) · [Passo 28 →](28-database-ef-core.md)
