# Passo 14 — Eccezioni personalizzate

[← Passo 13](13-enum-e-pattern-matching.md) · [Indice](README.md) · [Passo 15 →](15-async-await.md)

**File dell'Officina:** [Parcheggio/GaragePienoException.cs](../Parcheggio/GaragePienoException.cs), [Parcheggio/VeicoloGiaPresenteException.cs](../Parcheggio/VeicoloGiaPresenteException.cs), [Parcheggio/Garage.cs](../Parcheggio/Garage.cs), [Program.cs](../Program.cs) (`ProvaAggiungi<T>`, `MostraGarage`)

## In breve

- Un'**eccezione personalizzata** è una classe che eredita da un'eccezione esistente. Il suo **tipo** dice *cosa* è andato storto, le sue **proprietà** portano i dettagli.
- Ereditare da un'eccezione già esistente (es. `InvalidOperationException`) permette di catturarla sia in modo specifico sia insieme a quelle "simili".
- I `catch` si controllano **in ordine**: prima i tipi specifici, poi quelli generali.
- Per i casi "normali" (non eccezionali) si offre anche un metodo **`Try...`** che restituisce `true`/`false` invece di lanciare.

## Il concetto

### Perché un tipo nuovo

Con `throw new InvalidOperationException("Conto bloccato")`, chi cattura l'eccezione può distinguere i casi solo leggendo il testo del messaggio, che può cambiare o essere tradotto. Con una classe dedicata, il **tipo** stesso è l'informazione:

```csharp
public class SaldoInsufficienteException : InvalidOperationException
{
    public decimal Saldo { get; }
    public decimal Richiesto { get; }

    public SaldoInsufficienteException(decimal saldo, decimal richiesto)
        : base($"Saldo insufficiente: {saldo} €, richiesti {richiesto} €")   // il Message
    {
        Saldo = saldo;
        Richiesto = richiesto;
    }
}
```

- Il nome finisce con `Exception` per convenzione.
- `: base(messaggio)` passa il testo alla classe madre, che lo espone in `Message`.
- Le proprietà portano i **dati**: chi cattura l'eccezione può usarli per reagire (mostrare quanto manca, proporre un importo minore...).

### Gerarchia e `catch`

```csharp
try
{
    conto.Preleva(500m);
}
catch (SaldoInsufficienteException ex)          // specifica
{
    Console.WriteLine($"Ti mancano {ex.Richiesto - ex.Saldo} €");
}
catch (InvalidOperationException ex)            // più generale: prende le altre operazioni non valide
{
    Console.WriteLine(ex.Message);
}
```

Un `catch` cattura il tipo indicato **e tutte le sue classi figlie**. Per questo l'ordine conta: se `catch (InvalidOperationException)` fosse primo, catturerebbe anche `SaldoInsufficienteException` e il secondo `catch` non verrebbe mai raggiunto. Il compilatore lo segnala con l'errore **CS0160**.

### `ArgumentOutOfRangeException` con `nameof`

Per un numero fuori dall'intervallo valido c'è un'eccezione apposita, che porta con sé il **nome** del parametro e il **valore** sbagliato:

```csharp
throw new ArgumentOutOfRangeException(nameof(quantita), quantita, "Deve essere almeno 1.");
```

`nameof(quantita)` produce la stringa `"quantita"`. Se un giorno rinomini il parametro, `nameof` si aggiorna da solo; una stringa scritta a mano no.

### Il metodo `Try...`

Le eccezioni sono pensate per situazioni **eccezionali**. Se chi chiama si aspetta spesso un rifiuto, è più comodo un metodo che restituisce `bool`:

```csharp
if (conto.TryPreleva(500m))
{
    Console.WriteLine("Prelievo fatto");
}
else
{
    Console.WriteLine("Prelievo non possibile");
}
```

.NET usa questo schema in molti punti: `int.TryParse`, `Dictionary.TryGetValue` ([Passo 18](18-dictionary.md)), `TryAdd`.

### Le regole in un posto solo

Se esistono sia `Preleva` (che lancia) sia `TryPreleva` (che restituisce `false`), le **regole** devono stare in un solo metodo privato usato da entrambi. Altrimenti, quando una regola cambia, bisogna ricordarsi di cambiarla in due punti.

## Nell'Officina

Le due eccezioni del garage ereditano da `InvalidOperationException` ([Parcheggio/](../Parcheggio/)):

```csharp
public class GaragePienoException : InvalidOperationException
{
    public string Targa { get; }
    public int Capienza { get; }

    public GaragePienoException(string targa, int capienza)
        : base($"Garage pieno (capienza {capienza}): {targa} rifiutato")
    {
        Targa = targa;
        Capienza = capienza;
    }
}

public class VeicoloGiaPresenteException : InvalidOperationException
{
    public string Targa { get; }

    public VeicoloGiaPresenteException(string targa)
        : base($"Veicolo {targa} è già presente nel garage.")
    {
        Targa = targa;
    }
}
```

In [Parcheggio/Garage.cs](../Parcheggio/Garage.cs), le regole stanno **solo** in `Verifica`, che **restituisce** l'eccezione (senza lanciarla) oppure `null`. `Aggiungi` la lancia, `TryAggiungi` restituisce `false`:

```csharp
public Garage(int capienzaMassima)
{
    if (capienzaMassima <= 0)
    {
        throw new ArgumentOutOfRangeException(
            nameof(capienzaMassima),
            capienzaMassima,
            "La capienza deve essere almeno 1.");
    }

    CapienzaMassima = capienzaMassima;
}

// Lancia un'eccezione se il veicolo non può entrare
public void Aggiungi(T veicolo)
{
    var errore = Verifica(veicolo);
    if (errore is not null)
    {
        VeicoloRifiutato?.Invoke(veicolo, errore.Message);   // evento, Passo 21
        throw errore;
    }

    Inserisci(veicolo);
}

// Non lancia eccezioni: restituisce true se il veicolo è entrato, false altrimenti
public bool TryAggiungi(T veicolo)
{
    var errore = Verifica(veicolo);
    if (errore is not null)
    {
        VeicoloRifiutato?.Invoke(veicolo, errore.Message);
        return false;
    }

    Inserisci(veicolo);
    return true;
}

// Restituisce l'eccezione che descrive il problema, oppure null se il veicolo può entrare.
// Creare un'eccezione senza lanciarla è economico: la parte costosa è il "throw".
private Exception? Verifica(T veicolo)
{
    if (_veicoli.ContainsKey(veicolo.Targa))
    {
        return new VeicoloGiaPresenteException(veicolo.Targa);
    }

    if (Numero >= CapienzaMassima)
    {
        return new GaragePienoException(veicolo.Targa, CapienzaMassima);
    }

    return null;
}
```

Anche l'**ordine dei controlli** in `Verifica` è una regola: un veicolo già presente in un garage pieno viene segnalato come "già presente", non come "garage pieno".

In [Program.cs](../Program.cs), `ProvaAggiungi` reagisce in modo diverso ai due casi, usando le **proprietà** dell'eccezione invece del messaggio:

```csharp
try
{
    garage.Aggiungi(veicolo);
    Console.WriteLine($"Aggiunto {veicolo.Targa} ({garage.Numero}/{garage.CapienzaMassima})");
}
catch (GaragePienoException ex)
{
    Console.WriteLine($"Rifiutato {ex.Targa}: tutti i {ex.Capienza} posti sono occupati");
}
catch (VeicoloGiaPresenteException ex)
{
    Console.WriteLine($"Rifiutato {ex.Targa}: è già parcheggiato qui");
}
```

Siccome entrambe ereditano da `InvalidOperationException`, chi non ha bisogno di distinguerle può scrivere un solo `catch (InvalidOperationException ex)`.

## Da ricordare

- Eccezione personalizzata = classe che eredita da un'eccezione esistente; nome che finisce con `Exception`.
- Il **tipo** dice cosa è successo, le **proprietà** portano i dati; `: base(messaggio)` imposta `Message`.
- `catch` dal più specifico al più generale (CS0160 se l'ordine è sbagliato).
- `ArgumentOutOfRangeException(nameof(param), valore, messaggio)` per i numeri fuori intervallo.
- `Try...` per i rifiuti "normali"; regole in un solo metodo condiviso.

---

[← Passo 13](13-enum-e-pattern-matching.md) · [Indice](README.md) · [Passo 15 →](15-async-await.md)
