# Passo 29 — Concorrenza: `lock`, thread-safety e `Channel<T>`

[← Passo 28](28-database-ef-core.md) · [Indice](README.md) · [Passo 30 →](30-api-minimal.md)

**File dell'Officina:** [Parcheggio/Garage.cs](../Parcheggio/Garage.cs), [Ricarica/CodaRicarica.cs](../Ricarica/CodaRicarica.cs), [Program.cs](../Program.cs) (registrazione della coda e sezione `MostraConcorrenza`)

## In breve

- Con **`Task.Run`** il lavoro gira su un altro **thread**: più thread lavorano **davvero nello stesso istante**.
- Se due thread modificano **gli stessi dati** insieme, il risultato può essere sbagliato e cambiare a ogni esecuzione: è una **race condition**.
- **`lock`** fa entrare un thread alla volta in un blocco di codice. **Controllo e azione** devono stare nello **stesso** `lock`.
- **`Channel<T>`** è una coda thread-safe tra chi **produce** lavoro e chi lo **consuma**; se è limitata, chi produce aspetta quando è piena.

## Il concetto

### Async e thread non sono la stessa cosa

Con `async`/`await` ([Passo 15](15-async-await.md)) il programma **aspetta** senza bloccarsi (un timer, un file), ma il codice viene eseguito un pezzo alla volta.

Con `Task.Run` il lavoro viene affidato a un **thread** del sistema, cioè un "esecutore" separato, che lavora **in parallelo** agli altri, su un altro processore:

```csharp
Task lavoro = Task.Run(() => CalcoloPesante());   // parte su un altro thread
```

Finché ogni thread lavora sui **suoi** dati non ci sono problemi. I problemi nascono quando due thread toccano **gli stessi dati** nello stesso momento.

### La race condition

Un conto in banca con 8 sportelli che fanno versamenti insieme:

```csharp
int saldo = 0;

// 8 thread, ognuno fa 100.000 versamenti da 1 €
await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => Task.Run(() =>
{
    for (int i = 0; i < 100_000; i++)
    {
        saldo++;
    }
})));

Console.WriteLine(saldo);   // per esempio 387019, non 800000
```

La riga con `Task.WhenAll`, smontata:

- `Enumerable.Range(0, 8)` produce i numeri da 0 a 7;
- `.Select(_ => Task.Run(...))` trasforma ogni numero in un thread che lavora (il numero non serve, per questo si chiama `_`);
- `Task.WhenAll(...)` aspetta che finiscano tutti e 8.

Perché mancano dei versamenti? Perché `saldo++` **non è un'operazione sola**, sono tre:

1. leggi il valore di `saldo`;
2. aggiungi 1;
3. scrivi il nuovo valore.

```
Thread A: legge 100
Thread B: legge 100          <- legge PRIMA che A abbia scritto
Thread A: scrive 101
Thread B: scrive 101         <- il versamento di A è perso
```

Il risultato dipende da "chi arriva prima", e cambia a ogni esecuzione: per questo si chiama **race condition** (condizione di gara). È uno degli errori più difficili da trovare, perché spesso il programma funziona "quasi sempre".

### Soluzione 1: `lock`

```csharp
private readonly Lock _blocco = new();   // il "lucchetto"

lock (_blocco)
{
    saldo++;   // dentro entra UN thread alla volta: gli altri aspettano fuori
}
```

- `Lock` è un tipo di .NET 9 e successivi. Nel codice più vecchio si usa `private readonly object _blocco = new();`, che funziona allo stesso modo.
- Tutto il codice che legge o modifica gli stessi dati deve usare **lo stesso** lucchetto.
- Uscire dal blocco con `return` o con un'eccezione rilascia comunque il `lock`.

### Check-then-act: controllo e azione nello stesso `lock`

```csharp
if (posti > 0)    // 1. controllo
{
    posti--;      // 2. azione
}
```

Se due thread arrivano insieme con `posti == 1`, passano **entrambi** il controllo, poi entrambi fanno `posti--`: il risultato è -1. Proteggere solo `posti--` non basta: il `lock` deve contenere **l'`if` e l'azione insieme**, perché tra i due nessun altro deve poter entrare.

### Cosa non mettere dentro un `lock`

- **`await`**: il compilatore lo vieta (errore *CS1996*). Per proteggere codice asincrono si usa `SemaphoreSlim`:

  ```csharp
  private readonly SemaphoreSlim _semaforo = new(1, 1);   // 1 = un solo "permesso"

  await _semaforo.WaitAsync();
  try
  {
      // ... codice con await ...
  }
  finally
  {
      _semaforo.Release();   // finally: rilascia anche in caso di eccezione
  }
  ```

- **Codice che non controlli**, come gli iscritti di un evento ([Passo 21](21-delegati-ed-eventi.md)). Se un iscritto è lento o aspetta qualcosa, tiene bloccato l'oggetto per tutti. Se poi l'iscritto chiede qualcosa allo stesso oggetto da un altro thread, i due si aspettano a vicenda per sempre: è un **deadlock**. Gli eventi si lanciano **dopo** essere usciti dal `lock`.

### Soluzione 2: operazioni già sicure

- **`Interlocked`** esegue le tre operazioni di `++` in un colpo solo, senza `lock`:

  ```csharp
  Interlocked.Increment(ref saldo);
  ```

  `ref` passa **la variabile stessa**, non una copia del suo valore: così il metodo può modificarla.
- **Collezioni concorrenti** (`ConcurrentQueue<T>`, `ConcurrentDictionary<K,V>`...) sono sicure per **una singola operazione** alla volta. Due operazioni di fila (controllo + aggiunta) restano una race condition: in quel caso serve comunque un `lock`.

### `Channel<T>`: produttori e consumatori

In una pizzeria i camerieri **producono** ordini e i forni li **consumano**, a velocità diverse. In mezzo serve una **coda** sicura:

```csharp
using System.Threading.Channels;

var ordini = Channel.CreateBounded<string>(3);   // al massimo 3 ordini in attesa

// Consumatori: 2 forni che prendono ordini finché la coda non viene chiusa
async Task Forno(string nome)
{
    await foreach (var pizza in ordini.Reader.ReadAllAsync())   // IAsyncEnumerable (Passo 24)
    {
        await Task.Delay(1000);                                 // cottura
        Console.WriteLine($"{nome}: {pizza} pronta");
    }
}
Task[] forni = [Forno("Forno 1"), Forno("Forno 2")];

// Produttore: il cameriere
foreach (var pizza in new[] { "Margherita", "Diavola", "Capricciosa", "Marinara" })
{
    await ordini.Writer.WriteAsync(pizza);   // se la coda è PIENA, il cameriere aspetta qui
}
ordini.Writer.Complete();                    // "non arrivano più ordini"

await Task.WhenAll(forni);                   // i forni finiscono gli ordini in coda ed escono
```

| Parte | Cosa fa |
|---|---|
| `Channel.CreateBounded<T>(n)` | crea una coda **limitata** a `n` elementi in attesa |
| `Writer.WriteAsync(x)` | mette in coda; se è piena **aspetta** che si liberi un posto |
| `Reader.ReadAllAsync()` | sequenza asincrona degli elementi: ogni consumatore riceve elementi **diversi** |
| `Writer.Complete()` | chiude la coda: quando è anche vuota, gli `await foreach` dei consumatori terminano |

Il limite della coda è importante: un produttore veloce non può sommergere consumatori lenti, perché viene **rallentato** automaticamente. Una coda chiusa non si riapre (come un token annullato, [Passo 23](23-cancellation-token.md)).

## Nell'Officina

### Il garage thread-safe

[Parcheggio/Garage.cs](../Parcheggio/Garage.cs) ha un lucchetto, e il dizionario si tocca **solo** dentro un `lock`:

```csharp
private readonly Dictionary<string, T> _veicoli = [];
private readonly Lock _blocco = new();
```

**Controllo e inserimento nello stesso `lock`** (check-then-act):

```csharp
// Restituisce l'eccezione che descrive il problema, oppure null se il veicolo è entrato
private Exception? VerificaEInserisci(T veicolo)
{
    lock (_blocco)
    {
        var errore = Verifica(veicolo);    // c'è ancora posto? la targa è nuova?
        if (errore is null)
        {
            _veicoli.Add(veicolo.Targa, veicolo);   // ...allora entro, SENZA uscire dal lock
        }

        return errore;
    }
}
```

**Gli eventi fuori dal `lock`.** `Aggiungi` e `TryAggiungi` chiamano `VerificaEInserisci` (che usa il lock al suo interno) e solo **dopo**, quando il lock è già rilasciato, avvisano gli iscritti:

```csharp
public bool TryAggiungi(T veicolo)
{
    var errore = VerificaEInserisci(veicolo);

    if (errore is not null)
    {
        VeicoloRifiutato?.Invoke(veicolo, errore.Message);
        return false;
    }

    VeicoloEntrato?.Invoke(veicolo);
    return true;
}
```

In `Rimuovi` il veicolo rimosso viene salvato in una variabile dentro il `lock`, e l'evento parte fuori:

```csharp
public bool Rimuovi(string targa)
{
    T rimosso;

    lock (_blocco)
    {
        if (!_veicoli.Remove(targa, out var veicolo))
        {
            return false;   // uscire con return da un lock lo rilascia comunque
        }

        rimosso = veicolo;
    }

    VeicoloUscito?.Invoke(rimosso);   // fuori dal lock
    return true;
}
```

**`Veicoli` restituisce una copia**, fatta dentro il lock. Se restituisse direttamente `_veicoli.Values`, chi la scorre con un `foreach` potrebbe trovarsela modificata a metà da un altro thread (e .NET lancerebbe un'eccezione):

```csharp
public IEnumerable<T> Veicoli
{
    get
    {
        lock (_blocco)
        {
            return [.. _veicoli.Values];
        }
    }
}
```

`Verifica` usa `_veicoli.Count` e non la proprietà `Numero`, perché viene chiamata quando il lock è già preso: `Numero` lo prenderebbe una seconda volta, inutilmente.

### Il risultato

Sezione `MostraConcorrenza` di [Program.cs](../Program.cs): 2000 thread provano a far entrare un'auto in un garage da 500 posti.

```csharp
var garage = new Garage<Veicolo>(500);
int accettati = 0;

await Task.WhenAll(Enumerable.Range(0, 2000).Select(i => Task.Run(() =>
{
    if (garage.TryAggiungi(new Auto($"T{i}", "Prova", 2020, 5, Alimentazione.Benzina)))
    {
        Interlocked.Increment(ref accettati);   // anche i contatori del test devono essere sicuri!
    }
})));
```

| | Prima del lock | Con il lock |
|---|---|---|
| Veicoli nel garage | 500 | 500 |
| `TryAggiungi` = `true` | fino a **801** (veicoli "accettati" e poi persi) | **500** |
| Eccezioni dal dizionario | alcune | **0** |

Prima del lock, più thread superavano insieme il controllo "c'è ancora posto", e il `Dictionary` (che non è pensato per più thread) si rovinava internamente.

Nella stessa sezione, il contatore con 8 thread: `++` senza protezione dà valori come 387.019, mentre `Interlocked.Increment` e `lock` danno sempre 800.000.

### La coda di ricarica

[Ricarica/CodaRicarica.cs](../Ricarica/CodaRicarica.cs):

```csharp
public class CodaRicarica
{
    private readonly Channel<IRicaricabile> _canale;
    private readonly ILogger<CodaRicarica> _log;

    public int Capienza { get; }

    public CodaRicarica(int capienza, ILogger<CodaRicarica> log)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(capienza, 1);

        Capienza = capienza;
        _log = log;
        _canale = Channel.CreateBounded<IRicaricabile>(capienza);
    }

    // Se la coda è piena, l'await aspetta che una colonnina liberi un posto
    public async Task AccodaAsync(IRicaricabile veicolo, CancellationToken token = default)
    {
        await _canale.Writer.WriteAsync(veicolo, token);
    }

    public void Chiudi() => _canale.Writer.Complete();

    public async Task<List<string>> AvviaColonnineAsync(int numero, CancellationToken token = default)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(numero, 1);

        // Più colonnine scrivono INSIEME: serve una collezione thread-safe
        var messaggi = new ConcurrentQueue<string>();
        var cronometro = Stopwatch.StartNew();

        // ToArray: le colonnine partono SUBITO, tutte insieme
        Task[] colonnine = Enumerable.Range(1, numero)
            .Select(n => ColonninaAsync($"C{n}", messaggi, cronometro, token))
            .ToArray();

        await Task.WhenAll(colonnine);
        return [.. messaggi];
    }

    private async Task ColonninaAsync(string nome, ConcurrentQueue<string> messaggi, Stopwatch cronometro, CancellationToken token)
    {
        await foreach (var veicolo in _canale.Reader.ReadAllAsync(token))
        {
            int partenza = veicolo.LivelloBatteria;
            await veicolo.RicaricaAsync(token);

            _log.LogInformation("Colonnina {Colonnina}: ricaricato da {Partenza}% a {Millisecondi} ms",
                nome, partenza, cronometro.ElapsedMilliseconds);

            messaggi.Enqueue($"{nome}: da {partenza}% a {veicolo.LivelloBatteria}%");
        }
    }
}
```

Cosa notare:

- `ArgumentOutOfRangeException.ThrowIfLessThan(valore, minimo)` è una forma breve della guard clause del [Passo 14](14-eccezioni-personalizzate.md): lancia l'eccezione, con il nome del parametro, se il valore è sotto il minimo.
- I messaggi vanno in una **`ConcurrentQueue`**: più colonnine li aggiungono nello stesso momento, e una `List` normale non lo sopporterebbe. Alla fine `[.. messaggi]` li copia in una lista.
- La capienza arriva dalla configurazione (`CapienzaCodaRicarica` in [appsettings.json](../appsettings.json)), con una factory come per il garage ([Passo 27](27-generic-host.md)):

  ```csharp
  builder.Services.AddSingleton(sp => new CodaRicarica(
      sp.GetRequiredService<IOptions<OpzioniOfficina>>().Value.CapienzaCodaRicarica,
      sp.GetRequiredService<ILogger<CodaRicarica>>()));
  ```

**L'ordine delle operazioni** per usarla, in `MostraConcorrenza`:

```csharp
var coda = servizi.GetRequiredService<CodaRicarica>();

Task<List<string>> colonnine = coda.AvviaColonnineAsync(2);   // 1. SENZA await: devono lavorare mentre accodo

foreach (var livello in new[] { 80, 60, 90, 40, 70, 90 })
{
    await coda.AccodaAsync(new AutoElettrica($"C{livello}", "Tesla", 2030, 5, livello));   // 2. aspetta se piena
}

coda.Chiudi();                                // 3. non arriva più nessuno
List<string> messaggi = await colonnine;      // 4. aspetto che le colonnine svuotino la coda
```

Se ci fosse `await` già al punto 1, il programma aspetterebbe colonnine che non riceveranno mai niente, perché nessuno sta ancora accodando.

L'output, con capienza 2:

```
      3 ms  accodata un'auto al 80%
      3 ms  accodata un'auto al 60%
      4 ms  accodata un'auto al 90%
      4 ms  accodata un'auto al 40%      <- 2 prese dalle colonnine + 2 in coda: ora è piena
      Colonnina C1: ricaricato da 80% a 416 ms
    417 ms  accodata un'auto al 70%      <- il produttore ha ASPETTATO che si liberasse un posto
      Colonnina C1: ricaricato da 90% a 619 ms
    620 ms  accodata un'auto al 90%
    ...
   1853 ms  coda svuotata
```

Con una capienza più grande (per esempio 10 in `appsettings.json`) tutte e sei le auto vengono accodate subito; con più colonnine la coda si svuota prima.

## Da ricordare

- `Task.Run` = lavoro su un altro thread, davvero in parallelo. `async` da solo = attesa senza blocco.
- Race condition: più thread modificano gli stessi dati → risultati sbagliati e diversi a ogni esecuzione. `x++` sono tre operazioni.
- `lock (_blocco) { ... }`: un thread alla volta. Controllo e azione nello **stesso** lock.
- Dentro un lock: niente `await` (usa `SemaphoreSlim`) e niente eventi o codice esterno.
- `Interlocked` per i contatori; collezioni `Concurrent...` per le singole operazioni.
- Restituisci **copie** dei dati protetti, non la collezione interna.
- `Channel<T>` limitato: il produttore aspetta quando è piena; `ReadAllAsync` per i consumatori; `Complete` per chiudere.

---

[← Passo 28](28-database-ef-core.md) · [Indice](README.md) · [Passo 30 →](30-api-minimal.md)
