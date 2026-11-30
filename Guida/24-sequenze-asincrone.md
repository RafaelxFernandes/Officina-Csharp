# Passo 24 — Sequenze asincrone: `IAsyncEnumerable` e `await foreach`

[← Passo 23](23-cancellation-token.md) · [Indice](README.md) · [Passo 25 →](25-record-avanzati.md)

**File dell'Officina:** [Ricarica/Batteria.cs](../Ricarica/Batteria.cs), [Ricarica/StazioneRicarica.cs](../Ricarica/StazioneRicarica.cs), [Ricarica/IRicaricabile.cs](../Ricarica/IRicaricabile.cs), [Program.cs](../Program.cs) (sezione `MostraRicaricaProgressiva`)

## In breve

- `yield return` ([Passo 22](22-estensioni-e-yield.md)) consegna gli elementi uno alla volta, ma senza poter aspettare. `Task<T>` ([Passo 15](15-async-await.md)) può aspettare, ma consegna tutto alla fine.
- **`IAsyncEnumerable<T>`** unisce le due cose: un metodo `async` con `yield return` che **aspetta e consegna un elemento alla volta**.
- Si scorre con **`await foreach`**: ogni giro arriva appena l'elemento è pronto.
- **`Task.WhenEach`** consegna i task di un gruppo **nell'ordine in cui finiscono**.

## Il concetto

### Async + yield

Esempio: un sensore che legge una temperatura ogni mezzo secondo.

```csharp
using System.Runtime.CompilerServices;   // per [EnumeratorCancellation]

public async IAsyncEnumerable<double> LettureAsync(
    int quante,
    [EnumeratorCancellation] CancellationToken token = default)
{
    for (int i = 0; i < quante; i++)
    {
        await Task.Delay(500, token);        // aspetta (async)...
        yield return LeggiTemperatura();     // ...e consegna UNA lettura (yield)
    }
}
```

```csharp
await foreach (var gradi in sensore.LettureAsync(10))
{
    Console.WriteLine($"{gradi} °C");   // stampa ogni mezzo secondo, non tutto alla fine
}
```

### È pigro, come `yield return`

- Finché nessuno fa `await foreach`, il metodo non parte.
- Se chi scorre esce con **`break`**, il metodo si ferma: il lavoro rimanente non viene fatto, senza bisogno di token. Il metodo era fermo sul suo `yield return`, e nessuno gli chiede il prossimo elemento.

### Annullamento: due modi di passare il token

```csharp
// 1. come argomento
await foreach (var g in sensore.LettureAsync(10, token)) { ... }

// 2. "da fuori", sulla sequenza già creata
await foreach (var g in sensore.LettureAsync(10).WithCancellation(token)) { ... }
```

Il secondo modo funziona solo se il parametro del metodo ha l'attributo **`[EnumeratorCancellation]`**: è l'attributo che collega il token di `WithCancellation` al parametro. Senza, il compilatore mostra l'avviso *CS8425* e il token passato con `WithCancellation` viene ignorato.

L'attributo va **solo** sul metodo che contiene `yield return`. Un metodo che restituisce la sequenza di un altro, senza scorrerla, non ne ha bisogno.

### LINQ asincrono

In .NET 10 i metodi LINQ funzionano anche su `IAsyncEnumerable`:

```csharp
await foreach (var g in sensore.LettureAsync(10).Where(g => g > 30)) { ... }

List<double> tutte = await sensore.LettureAsync(5).ToListAsync();   // raccoglie tutto in una lista
```

### `Task.WhenEach`: risultati nell'ordine di arrivo

`Task.WhenAll` aspetta **tutti** i task e restituisce i risultati insieme. `Task.WhenEach` è un `IAsyncEnumerable`: consegna ogni task **appena finisce**, il più veloce per primo.

```csharp
Task<string>[] download = [ScaricaAsync("a"), ScaricaAsync("b"), ScaricaAsync("c")];

await foreach (Task<string> finito in Task.WhenEach(download))
{
    Console.WriteLine(await finito);   // è già finito: l'await qui legge solo il risultato
}
```

## Nell'Officina

### Un solo ciclo di ricarica

[Ricarica/Batteria.cs](../Ricarica/Batteria.cs) contiene il ciclo di ricarica in **un solo** metodo, `RicaricaProgressivaAsync`. `RicaricaAsync` lo riusa invece di avere un ciclo suo:

```csharp
// Async + yield: aspetta uno scatto, consegna il nuovo livello, aspetta il prossimo...
// [EnumeratorCancellation] fa arrivare qui anche il token passato con .WithCancellation(...)
public async IAsyncEnumerable<int> RicaricaProgressivaAsync(
    [EnumeratorCancellation] CancellationToken token = default)
{
    // L'UNICO ciclo di ricarica del programma. Se è già a 100 non entra: sequenza vuota
    while (Livello < 100)
    {
        await Task.Delay(200, token);
        Livello = Math.Min(Livello + 10, 100);
        yield return Livello;
    }
}

// Stessa ricarica, ma chi chiama vuole solo il risultato finale: scorro tutti gli scatti senza guardarli
public async Task<string> RicaricaAsync(CancellationToken token = default)
{
    var precedente = Livello;
    if (precedente == 100) return " > Già carica!";

    await foreach (var _ in RicaricaProgressivaAsync(token))
    {
        // niente da fare: mi interessa solo arrivare in fondo
    }

    return RicaricaMessaggio(precedente);
}
```

`_` come nome di variabile vuol dire "il valore non mi interessa".

I veicoli ([Veicoli/AutoElettrica.cs](../Veicoli/AutoElettrica.cs)) restituiscono direttamente la sequenza della batteria. Non la scorrono, quindi non sono `async` e non hanno l'attributo:

```csharp
public IAsyncEnumerable<int> RicaricaProgressivaAsync(CancellationToken token = default) =>
    _batteria.RicaricaProgressivaAsync(token);
```

### La stazione di ricarica

[Ricarica/StazioneRicarica.cs](../Ricarica/StazioneRicarica.cs) ricarica tutti i veicoli insieme e consegna un messaggio per ognuno appena finisce:

```csharp
public async IAsyncEnumerable<string> RicaricaTuttiAsync(
    IEnumerable<IRicaricabile> veicoli,
    [EnumeratorCancellation] CancellationToken token = default)
{
    var cronometro = Stopwatch.StartNew();

    // ToList: le ricariche partono ADESSO, tutte insieme (Select da solo sarebbe pigro)
    List<Task<string>> ricariche = veicoli
        .Select(v => RicaricaConDescrizioneAsync(v, cronometro, token))
        .ToList();

    // WhenEach consegna i task nell'ordine in cui FINISCONO
    await foreach (Task<string> finita in Task.WhenEach(ricariche))
    {
        yield return await finita;   // già finita: l'await legge il risultato (o rilancia l'eventuale eccezione)
    }
}

private static async Task<string> RicaricaConDescrizioneAsync(
    IRicaricabile veicolo, Stopwatch cronometro, CancellationToken token)
{
    int partenza = veicolo.LivelloBatteria;
    await veicolo.RicaricaAsync(token);
    return $"da {partenza,3}% a {veicolo.LivelloBatteria}% dopo {cronometro.ElapsedMilliseconds,4} ms";
}
```

La stazione lavora con `IRicaricabile`, non con `Veicolo`: sa ricaricare qualsiasi cosa ricaricabile. Per questo la cartella `Ricarica/` non dipende da `Veicoli/` ([Passo 17](17-namespace.md)).

### La sezione `MostraRicaricaProgressiva`

In [Program.cs](../Program.cs), con l'output ottenuto:

```csharp
// a) Barra di avanzamento: ogni giro arriva appena la batteria ha fatto uno scatto
await foreach (var livello in auto.RicaricaProgressivaAsync())
{
    Console.WriteLine($"  {Barra(livello)}");
}
//   [███░░░░░░░]  30%
//   [████░░░░░░]  40%    <- una riga ogni 200 ms
//   ...

// b) break: chi consuma smette di chiedere -> chi produce si ferma
await foreach (var livello in moto.RicaricaProgressivaAsync())
{
    if (livello >= 50) { break; }
}
await Task.Delay(600);   // tre scatti di tempo: la moto è ancora al 50%

// c) Token passato "da fuori"
using (var telecomando = new CancellationTokenSource(500))
{
    try
    {
        await foreach (var livello in auto2.RicaricaProgressivaAsync().WithCancellation(telecomando.Token)) { ... }
    }
    catch (OperationCanceledException) { ... }   // fermo al 30%
}

// d) Lista nell'ordine 90% - 10% - 60%: i messaggi arrivano nell'ordine in cui FINISCONO
await foreach (var messaggio in stazione.RicaricaTuttiAsync(inCoda))
{
    Console.WriteLine($"  Finita: {messaggio}");
}
//   Finita: da  90% a 100% dopo  215 ms
//   Finita: da  60% a 100% dopo  821 ms
//   Finita: da  10% a 100% dopo 1832 ms
```

La barra la disegna una funzione di supporto: `new string('█', n)` crea una stringa con il carattere ripetuto `n` volte.

```csharp
static string Barra(int livello)
{
    int piene = livello / 10;
    return $"[{new string('█', piene)}{new string('░', 10 - piene)}] {livello,3}%";
}
```

## Da ricordare

- `async IAsyncEnumerable<T>` + `yield return` = aspetta e consegna un elemento alla volta; si scorre con `await foreach`.
- È pigro: senza `await foreach` non parte; con `break` si ferma.
- `[EnumeratorCancellation]` sul token del metodo con `yield`, per far funzionare `.WithCancellation(...)`.
- LINQ funziona anche qui (`Where`, `ToListAsync`...).
- `Task.WhenEach`: risultati nell'ordine di completamento; `ToList()` per far partire tutto subito.

---

[← Passo 23](23-cancellation-token.md) · [Indice](README.md) · [Passo 25 →](25-record-avanzati.md)
