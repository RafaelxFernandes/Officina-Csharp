# Passo 18 — Dizionari: `Dictionary<TKey, TValue>`

[← Passo 17](17-namespace.md) · [Indice](README.md) · [Passo 19 →](19-json.md)

**File dell'Officina:** [Parcheggio/Garage.cs](../Parcheggio/Garage.cs), [Program.cs](../Program.cs) (sezione `MostraDizionario`)

## In breve

- Un **dizionario** associa una **chiave** a un **valore**, come una rubrica: dal nome trovi il numero.
- Cercare per chiave è **immediato**, anche con milioni di elementi; cercare in una lista vuol dire scorrerla tutta.
- Usa il `GetHashCode` della chiave ([Passo 12](12-uguaglianza-record-struct.md)): le chiavi **non devono cambiare** dopo l'inserimento.
- L'**ordine** degli elementi non è garantito.

## Il concetto

### Operazioni principali

```csharp
Dictionary<string, string> rubrica = new();   // chiave: nome, valore: telefono

rubrica.Add("Anna", "333 111");               // aggiunge; se la chiave c'è già -> ArgumentException
rubrica["Marco"] = "333 222";                 // aggiunge, oppure SOSTITUISCE se c'è già
rubrica.TryAdd("Anna", "000");                // false: la chiave esiste già, nessuna eccezione

string tel = rubrica["Anna"];                 // legge; se la chiave manca -> KeyNotFoundException

if (rubrica.TryGetValue("Luca", out var numero))   // legge senza rischi (schema Try, Passo 14)
{
    Console.WriteLine(numero);
}

bool c = rubrica.ContainsKey("Marco");        // true
rubrica.Remove("Marco");                      // true se l'ha trovata e rimossa
rubrica.Remove("Anna", out var rimosso);      // rimuove E restituisce il valore rimosso
int quanti = rubrica.Count;

rubrica.Keys      // solo le chiavi
rubrica.Values    // solo i valori
```

### `out`: un secondo valore restituito

`TryGetValue(chiave, out var valore)` restituisce **due** cose: il `bool` (trovato o no) come risultato normale, e il valore attraverso il parametro **`out`**. `out var numero` dichiara la variabile direttamente dentro la chiamata. Se la chiave non c'è, `numero` vale il valore di default (`null` per le classi).

### Scorrere un dizionario

```csharp
foreach (var (nome, telefono) in rubrica)     // ogni elemento è una coppia chiave/valore
{
    Console.WriteLine($"{nome}: {telefono}");
}
```

`var (nome, telefono)` **scompone** la coppia in due variabili con un nome chiaro, al posto di `coppia.Key` e `coppia.Value`.

L'ordine in cui escono gli elementi **non è garantito**: il dizionario è fatto per cercare, non per mantenere una sequenza. Se serve un ordine, lo si chiede esplicitamente: `rubrica.OrderBy(c => c.Key)`.

### Da LINQ a dizionario

```csharp
var perNome = persone.ToDictionary(p => p.Nome);              // chiave = Nome, valore = la persona
var etaPerNome = persone.ToDictionary(p => p.Nome, p => p.Eta); // chiave = Nome, valore = Eta
```

Se due elementi hanno la stessa chiave, `ToDictionary` lancia `ArgumentException`.

### Perché le chiavi devono essere immutabili

Il dizionario mette ogni elemento nel "cassetto" indicato dall'hash della chiave. Se la chiave cambia dopo l'inserimento, il suo hash cambia, ma l'elemento resta nel cassetto vecchio: non verrà più trovato. Per questo le chiavi migliori sono stringhe, numeri, enum, record immutabili.

## Nell'Officina

### Il garage: da lista a dizionario

All'inizio `Garage<T>` usava una `List<T>`: per cercare una targa o controllare un duplicato scorreva tutti i veicoli. Il passo 18 l'ha trasformato in un dizionario con la **targa come chiave**. La targa è perfetta come chiave perché è immutabile ([Passo 9](09-validazione-ed-eccezioni.md)).

Da fuori non è cambiato niente: stessi metodi, stesse firme, stesso comportamento. I test esistenti sono passati senza modifiche, a conferma che il refactoring non aveva rotto niente ([Passo 16](16-test-xunit.md)).

[Parcheggio/Garage.cs](../Parcheggio/Garage.cs):

```csharp
public class Garage<T> where T : Veicolo
{
    private readonly Dictionary<string, T> _veicoli = [];   // targa -> veicolo

    public IEnumerable<T> Veicoli => _veicoli.Values;        // da fuori: solo una sequenza da leggere
    public int Numero => _veicoli.Count;

    public T? TrovaPerTarga(string targa)
    {
        return _veicoli.TryGetValue(targa, out var veicolo)  // ricerca immediata
            ? veicolo
            : default;
    }

    private Exception? Verifica(T veicolo)
    {
        if (_veicoli.ContainsKey(veicolo.Targa))             // duplicato? immediato
        {
            return new VeicoloGiaPresenteException(veicolo.Targa);
        }
        // ...
    }

    private void Inserisci(T veicolo)
    {
        // Add, non TryAdd: dopo Verifica la chiave non può esistere.
        // Se succedesse lo stesso (un errore in Verifica), Add lancia un'eccezione invece di ignorarlo in silenzio.
        _veicoli.Add(veicolo.Targa, veicolo);
        VeicoloEntrato?.Invoke(veicolo);   // evento, Passo 21
    }

    public bool Rimuovi(string targa)
    {
        if (_veicoli.Remove(targa, out var veicolo))   // rimuove e restituisce il veicolo
        {
            VeicoloUscito?.Invoke(veicolo);
            return true;
        }

        return false;
    }
}
```

Cosa notare:

- `Veicoli` espone `_veicoli.Values` come `IEnumerable<T>`: chi usa il garage può leggere, ma non aggiungere o togliere veicoli scavalcando i controlli.
- `Add` invece di `TryAdd` in `Inserisci`: quando una cosa "non può succedere", è meglio che faccia rumore se succede. `TryAdd` restituirebbe `false` e il veicolo sparirebbe senza nessun avviso.
- Con il dizionario, "già presente" si decide sulla **chiave** (`ContainsKey`), non più con `Equals`. Il risultato è lo stesso perché `Equals` di `Veicolo` confronta proprio la targa.

### La sezione `MostraDizionario`

In [Program.cs](../Program.cs):

```csharp
// chiave = Targa, valore = il veicolo stesso
Dictionary<string, Veicolo> dictVeicoli = veicoli.ToDictionary(v => v.Targa);

if (dictVeicoli.TryGetValue("ZZ", out var veicoloAssente)) { ... }
else { Console.WriteLine("Targa ZZ: non trovata"); }

// Totale del bollo per ogni alimentazione: GroupBy (Passo 13) + ToDictionary
Dictionary<Alimentazione, decimal> bolliPerAlimentazione = dictVeicoli.Values
    .GroupBy(v => v.Alimentazione)
    .ToDictionary(
        gruppo => gruppo.Key,
        gruppo => gruppo.Sum(v => CalcolatoreBollo.Calcola(v)));

// L'ordine di un dizionario non è garantito: se serve, lo chiedo esplicitamente
foreach (var (alimentazione, totale) in bolliPerAlimentazione.OrderBy(c => c.Key))
{
    Console.WriteLine($"  {alimentazione,-10} {totale} €");
}

// Le due eccezioni tipiche, catturate per vederle
try { var risultato = dictVeicoli["ZZ"]; }
catch (KeyNotFoundException ex) { ... }   // "The given key 'ZZ' was not present in the dictionary."

try { dictVeicoli.Add("A1", new Auto("A1", "Duplicata", 2025, 2, Alimentazione.Benzina)); }
catch (ArgumentException ex) { ... }      // "An item with the same key has already been added. Key: A1"
```

## Da ricordare

- `Dictionary<K,V>`: ricerca immediata per chiave.
- `d[k]` lancia se manca, `TryGetValue` no; `Add` lancia se esiste, `d[k] = v` sostituisce, `TryAdd` restituisce `false`.
- `out var x`: un valore in più restituito attraverso il parametro.
- `foreach (var (chiave, valore) in d)` per scorrere; l'ordine non è garantito.
- Chiavi immutabili. Esporre `.Values` come `IEnumerable<T>` protegge il dizionario interno.

---

[← Passo 17](17-namespace.md) · [Indice](README.md) · [Passo 19 →](19-json.md)
