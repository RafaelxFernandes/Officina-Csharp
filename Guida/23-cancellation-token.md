# Passo 23 — Annullare le operazioni async: `CancellationToken`

[← Passo 22](22-estensioni-e-yield.md) · [Indice](README.md) · [Passo 24 →](24-sequenze-asincrone.md)

**File dell'Officina:** [Ricarica/Batteria.cs](../Ricarica/Batteria.cs), [Ricarica/IRicaricabile.cs](../Ricarica/IRicaricabile.cs), [Veicoli/AutoElettrica.cs](../Veicoli/AutoElettrica.cs), [Program.cs](../Program.cs) (sezione `MostraAnnullamento`)

## In breve

- Un'operazione async lunga a volte va **fermata**: timeout, utente che annulla, programma che si chiude.
- **`CancellationTokenSource`** è il "telecomando" che decide di annullare; **`CancellationToken`** è il "ricevitore" che si passa ai metodi.
- L'annullamento è **collaborativo**: funziona solo se il metodo **ascolta** il token (passandolo a `Task.Delay` o controllandolo).
- Il token va passato **lungo tutta la catena** di chiamate; quando scatta, esce un'**`OperationCanceledException`**.

## Il concetto

### Telecomando e ricevitore

```csharp
public async Task StampaAsync(int pagine, CancellationToken token = default)
{
    for (int i = 1; i <= pagine; i++)
    {
        await Task.Delay(300, token);   // se il token viene annullato durante l'attesa -> eccezione
        Console.WriteLine($"Pagina {i} stampata");
    }
}
```

```csharp
using var telecomando = new CancellationTokenSource();
telecomando.CancelAfter(1000);                  // annulla da solo dopo 1 secondo (timeout)

try
{
    await stampante.StampaAsync(10, telecomando.Token);
}
catch (OperationCanceledException)
{
    Console.WriteLine("Stampa annullata");      // dopo circa 3 pagine
}
```

- `telecomando.Cancel()` annulla subito; `CancelAfter(ms)` dopo un tempo; `new CancellationTokenSource(ms)` crea un telecomando con il timeout già impostato.
- `telecomando.Token` è il token da passare ai metodi.

### `= default`: token facoltativo

Con `CancellationToken token = default` il parametro è **opzionale**. `default` è un token che non viene mai annullato. Chi non vuole annullare non passa niente, e il codice scritto prima continua a compilare.

Attenzione con le **interfacce**: il valore di default che conta è quello del **tipo della variabile**. Se la variabile è di tipo interfaccia, anche nell'interfaccia il parametro deve avere `= default`, altrimenti chi chiama attraverso l'interfaccia è obbligato a passarlo.

### L'eccezione

Quando il token scatta, `Task.Delay` (e tutti i metodi .NET che accettano un token) lancia **`TaskCanceledException`**, che è una figlia di **`OperationCanceledException`**. Si cattura la madre, così si prendono entrambe ([Passo 14](14-eccezioni-personalizzate.md)).

Di solito il metodo che lavora **non** cattura l'eccezione: la lascia uscire, perché a decidere cosa fare dopo un annullamento è chi ha annullato.

### Collaborativo: il token va ascoltato

Il token non "uccide" niente. Se un metodo riceve il token ma non lo passa a `Task.Delay` (o non controlla `token.ThrowIfCancellationRequested()`), annullare non ha alcun effetto.

Lo stesso vale per la catena: se `A` chiama `B` che chiama `C`, ogni anello deve passare il token al successivo. Se un anello lo dimentica, o passa un altro token, la catena si spezza lì.

### Regole pratiche

- **Un telecomando per ogni operazione** da annullare separatamente: un token annullato resta annullato per sempre, non si può "riarmare".
- **Un solo token può fermare più operazioni insieme**, per esempio tutte quelle dentro un `Task.WhenAll`.
- **Ogni `await` che può essere annullato** va dentro un `try/catch`, altrimenti l'eccezione fa terminare il programma.
- **`using`**: `CancellationTokenSource` usa al suo interno un timer, che va rilasciato. `using var x = ...;` chiama `Dispose()` alla fine del metodo; `using (var x = ...) { ... }` alla chiusura della graffa.
- **Mai `async void`** ([Passo 15](15-async-await.md)): un metodo che non restituisce un `Task` non può essere atteso.

## Nell'Officina

La catena della ricarica ha tre anelli, e ognuno passa il token al successivo.

1. L'interfaccia [Ricarica/IRicaricabile.cs](../Ricarica/IRicaricabile.cs), con `= default` perché chi chiama attraverso l'interfaccia possa non passarlo:

```csharp
Task<string> RicaricaAsync(CancellationToken token = default);
```

2. Il veicolo ([Veicoli/AutoElettrica.cs](../Veicoli/AutoElettrica.cs), uguale in `MotoElettrica`) passa il **parametro** alla batteria:

```csharp
public Task<string> RicaricaAsync(CancellationToken token = default) => _batteria.RicaricaAsync(token);
```

3. La batteria ([Ricarica/Batteria.cs](../Ricarica/Batteria.cs)) passa il token a `Task.Delay`. Il ciclo di ricarica, che carica "a scatti" di 10% ogni 200 ms, è nel metodo `RicaricaProgressivaAsync` ([Passo 24](24-sequenze-asincrone.md)):

```csharp
while (Livello < 100)
{
    await Task.Delay(200, token);              // qui il token viene ascoltato
    Livello = Math.Min(Livello + 10, 100);     // mai oltre 100
    yield return Livello;
}
```

Caricare a scatti ha un effetto importante: se la ricarica viene annullata, **il livello resta dove è arrivato** (una ricarica parziale), invece di tornare al valore iniziale o saltare a 100.

Sezione `MostraAnnullamento` in [Program.cs](../Program.cs):

```csharp
// a) Timeout: il telecomando annulla da solo dopo 500 ms
var autoTimeout = new AutoElettrica("AE10", "Tesla", 2020, 4, 10);

using (var telecomando = new CancellationTokenSource())
{
    telecomando.CancelAfter(500);   // PRIMA di far partire l'operazione

    try
    {
        await autoTimeout.RicaricaAsync(telecomando.Token);
    }
    catch (OperationCanceledException ex)   // la madre: prende anche TaskCanceledException
    {
        Console.WriteLine($"  Annullata: {ex.GetType().Name}");    // TaskCanceledException
        Console.WriteLine($"  da 10% a {autoTimeout.LivelloBatteria}%");   // circa 30%
    }
}

// b) Un solo token ferma più operazioni insieme.
// Telecomando NUOVO: quello di a) è già scattato, e un token annullato resta annullato per sempre
using (var telecomando = new CancellationTokenSource())
{
    telecomando.CancelAfter(700);

    try
    {
        // UN solo WhenAll con entrambe le operazioni: partono insieme e si fermano insieme
        await Task.WhenAll(
            auto.RicaricaAsync(telecomando.Token),
            moto.RicaricaAsync(telecomando.Token));
    }
    catch (OperationCanceledException)
    {
        Console.WriteLine("  Annullate entrambe");   // auto da 25% a 55%, moto da 35% a 65%
    }
}

// c) Senza token: "= default" -> nessuno annulla, il codice vecchio funziona come prima
Console.WriteLine(await autoSenzaToken.RicaricaAsync());
```

Cosa notare:

- Il timer (`CancelAfter`) si imposta **prima** di avviare l'operazione.
- Ogni parte ha il **suo** telecomando, in un blocco `using (...) { }`. Con le graffe, ogni telecomando viene rilasciato alla chiusura del blocco, e i due possono avere lo stesso nome.
- Nella parte b) i due veicoli partono insieme e si fermano insieme: tre scatti ciascuno in 700 ms.

## Da ricordare

- `CancellationTokenSource` = telecomando (`Cancel`, `CancelAfter`); `.Token` = ricevitore da passare ai metodi.
- Parametro `CancellationToken token = default`, anche nelle interfacce.
- Collaborativo: il token va passato a ogni anello, fino a `Task.Delay` o a un controllo esplicito.
- Si cattura `OperationCanceledException`; un token annullato non torna indietro: un telecomando per operazione.
- `using` per rilasciare il telecomando; mai `async void`.

---

[← Passo 22](22-estensioni-e-yield.md) · [Indice](README.md) · [Passo 24 →](24-sequenze-asincrone.md)
