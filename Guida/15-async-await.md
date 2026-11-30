# Passo 15 — Programmazione asincrona: `async` e `await`

[← Passo 14](14-eccezioni-personalizzate.md) · [Indice](README.md) · [Passo 16 →](16-test-xunit.md)

**File dell'Officina:** [Ricarica/Batteria.cs](../Ricarica/Batteria.cs), [Program.cs](../Program.cs) (sezione `MostraRicaricaAsync`)

## In breve

- Molte operazioni passano quasi tutto il tempo ad **aspettare**: un file, una risposta dalla rete, un timer.
- Un metodo **`async`** può **attendere** (`await`) senza bloccare il programma, e restituisce un **`Task`** (o `Task<T>` se ha un risultato).
- `await` dice: "aspetta che questa operazione finisca, poi continua da qui".
- Più operazioni si possono far partire **insieme** e aspettare con **`Task.WhenAll`**: il tempo totale è quello della più lenta, non la somma.

## Il concetto

### `Task`: un'operazione in corso

Un `Task` rappresenta un lavoro che **finirà in futuro**. `Task<string>` è un lavoro che, quando finisce, produce una stringa.

```csharp
public async Task<string> PreparaCaffeAsync()
{
    Console.WriteLine("Metto su il caffè");
    await Task.Delay(3000);              // aspetta 3 secondi SENZA bloccare
    return "Caffè pronto";               // il valore finisce dentro il Task<string>
}
```

- `async` sulla firma permette di usare `await` dentro il metodo.
- Il tipo restituito è `Task<string>`, ma il `return` scrive una semplice `string`: ci pensa il compilatore a "impacchettarla".
- Per convenzione i metodi asincroni finiscono con `Async`.
- Un metodo `async` senza risultato restituisce `Task` (non `void`).

### `await`: aspettare il risultato

```csharp
string risultato = await PreparaCaffeAsync();   // aspetta, poi "spacchetta" la stringa
Console.WriteLine(risultato);
```

Mentre si aspetta, il thread non resta bloccato: può fare altro (in un'applicazione grafica, per esempio, la finestra resta reattiva). Quando il `Task` finisce, l'esecuzione riprende dalla riga dopo l'`await`.

### In sequenza o in parallelo

```csharp
// In sequenza: ~3 + 2 = 5 secondi
string caffe = await PreparaCaffeAsync();      // 3 s
string toast = await PreparaToastAsync();      // poi 2 s

// In parallelo: ~3 secondi (il tempo del più lento)
Task<string> t1 = PreparaCaffeAsync();         // parte, NON aspetto
Task<string> t2 = PreparaToastAsync();         // parte anche questo
string[] pronti = await Task.WhenAll(t1, t2);  // ora aspetto entrambi
```

La differenza sta in **quando** si scrive `await`. Chiamare un metodo async **avvia** l'operazione; l'`await` subito dopo la fa aspettare prima di avviare la successiva. Se le operazioni sono indipendenti, conviene avviarle tutte e poi aspettarle insieme.

`Task.WhenAll` restituisce un array con i risultati, **nello stesso ordine** dei task passati (non in ordine di completamento; per quello vedi `Task.WhenEach` nel [Passo 24](24-sequenze-asincrone.md)).

### Misurare il tempo: `Stopwatch`

```csharp
var cronometro = System.Diagnostics.Stopwatch.StartNew();
// ... lavoro ...
cronometro.Stop();
Console.WriteLine($"{cronometro.ElapsedMilliseconds} ms");
```

### `await` in `Program.cs`

Nel file principale si può usare `await` direttamente, senza dichiarare niente: il compilatore rende `async` il programma da solo.

### Mai `async void`

Un metodo `async void` non restituisce un `Task`, quindi **nessuno può aspettarlo**: il chiamante va avanti subito, e un'eccezione al suo interno fa terminare il programma. Usa sempre `async Task` (o `async Task<T>`).

## Nell'Officina

[Ricarica/Batteria.cs](../Ricarica/Batteria.cs) ha una versione asincrona della ricarica. Nella forma iniziale del Passo 15 aspettava 20 ms per ogni punto percentuale mancante:

```csharp
public async Task<string> RicaricaAsync()
{
    var precedente = Livello;
    if (precedente == 100) return " > Già carica!";

    int tempoRicaricaMs = (100 - precedente) * 20;   // da 30% -> 1400 ms
    await Task.Delay(tempoRicaricaMs);

    Livello = 100;
    return RicaricaMessaggio(precedente);
}
```

Nei Passi 23 e 24 questo metodo è stato trasformato: oggi carica "a scatti" di 10% ogni 200 ms, si può annullare e riusa un unico ciclo di ricarica. L'idea di base (aspettare con `await Task.Delay` senza bloccare) è la stessa.

Sezione `MostraRicaricaAsync` in [Program.cs](../Program.cs), che confronta sequenza e parallelo:

```csharp
// In sequenza: un veicolo alla volta
var cronometro = System.Diagnostics.Stopwatch.StartNew();

foreach (var v in elettriciSequenza)
{
    if (v is IRicaricabile r)
    {
        Console.WriteLine(await r.RicaricaAsync());   // aspetto PRIMA di passare al prossimo
    }
}
Console.WriteLine($"Tempo sequenziale: {cronometro.ElapsedMilliseconds} ms");

// In parallelo: tutte insieme
var operazioni = elettriciParallelo
    .OfType<IRicaricabile>()
    .Select(r => r.RicaricaAsync())   // avvio tutte le ricariche
    .ToList();                        // ToList: partono SUBITO (Select da solo è pigro, Passo 11)

var risultati = await Task.WhenAll(operazioni);   // aspetto che finiscano tutte
```

Con un'auto al 30% e una moto al 15%, la sequenza dura circa la somma dei due tempi, il parallelo circa il tempo della moto (la più scarica).

Il `.ToList()` è importante: senza, `Select` sarebbe pigro e le ricariche partirebbero solo quando `Task.WhenAll` legge la sequenza. Qui il risultato sarebbe lo stesso, ma rendere esplicito "partono adesso" evita sorprese.

## Da ricordare

- `async Task` / `async Task<T>`: metodo che può attendere; `await` aspetta senza bloccare.
- `return valore` in un `async Task<T>`: il compilatore lo mette nel `Task`.
- Avviare ≠ aspettare: per il parallelo, avvia tutto e poi `await Task.WhenAll(...)`.
- Nome dei metodi asincroni: `...Async`.
- Mai `async void`.

---

[← Passo 14](14-eccezioni-personalizzate.md) · [Indice](README.md) · [Passo 16 →](16-test-xunit.md)
