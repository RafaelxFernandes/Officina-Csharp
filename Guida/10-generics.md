# Passo 10 — Generics

[← Passo 9](09-validazione-ed-eccezioni.md) · [Indice](README.md) · [Passo 11 →](11-linq.md)

**File dell'Officina:** [Parcheggio/Garage.cs](../Parcheggio/Garage.cs), [Program.cs](../Program.cs) (sezione `MostraGarage`, funzioni `ProvaAggiungi<T>` e `StampaGarage<T>`)

## In breve

- Una classe **generica** ha un **parametro di tipo** (`T`) tra `< >`: il tipo vero si sceglie quando la si usa (`Garage<Moto>`, `List<string>`).
- Lo stesso codice funziona con tipi diversi, mantenendo il **controllo dei tipi** del compilatore.
- Un **vincolo** (`where T : Veicolo`) limita i tipi accettati e permette di usare i membri di quel tipo.
- Anche un singolo **metodo** può essere generico: `void ProvaAggiungi<T>(Garage<T> garage, T veicolo)`.

## Il concetto

### Il problema

Vuoi una "scatola" che contenga un elemento. Senza generics hai due strade, entrambe scomode:

- una classe per ogni tipo (`ScatolaDiLibri`, `ScatolaDiPenne`...), cioè codice duplicato;
- una classe con `object`, che accetta tutto ma perde il tipo: per leggere l'elemento serve un cast, e un errore si scopre solo a runtime.

### La soluzione: un parametro di tipo

```csharp
public class Scatola<T>          // T è un "segnaposto" per un tipo
{
    private readonly List<T> _contenuto = [];

    public void Metti(T elemento) => _contenuto.Add(elemento);
    public T Prendi(int indice) => _contenuto[indice];
    public int Quanti => _contenuto.Count;
}
```

```csharp
var libri = new Scatola<Libro>();     // qui T = Libro
libri.Metti(new Libro("Il Gattopardo", "Tomasi di Lampedusa"));
Libro primo = libri.Prendi(0);        // esce un Libro: niente cast

// libri.Metti("una stringa");        // ❌ errore di compilazione: serve un Libro
```

`List<T>` e `Dictionary<TKey, TValue>` ([Passo 18](18-dictionary.md)) sono classi generiche di .NET costruite esattamente così.

### Vincoli: `where`

Dentro `Scatola<T>` non si sa niente di `T`: potrebbe essere qualsiasi tipo, quindi non si può usare nessuna sua proprietà. Un vincolo dice "T deve essere almeno questo":

```csharp
public class Biblioteca<T> where T : Libro     // T deve essere Libro o una sua figlia
{
    private readonly List<T> _libri = [];

    public T? TrovaPerTitolo(string titolo) =>
        _libri.FirstOrDefault(l => l.Titolo == titolo);   // grazie al vincolo, so che T ha Titolo
}
```

Altri vincoli frequenti: `where T : class` (solo tipi riferimento), `where T : new()` (deve avere un costruttore vuoto), `where T : IComparable<T>` (deve implementare un'interfaccia).

### `T?` e `default`

`T?` vuol dire "un `T` oppure niente". Quando non c'è niente da restituire si usa `default`, che per le classi vale `null`.

### Metodi generici

Un metodo può avere il suo parametro di tipo, anche dentro una classe normale:

```csharp
static void StampaPrimo<T>(List<T> lista)
{
    Console.WriteLine(lista[0]);
}

StampaPrimo(new List<int> { 1, 2, 3 });   // T = int, dedotto dal compilatore
```

Spesso non serve scrivere `<int>`: il compilatore **deduce** `T` dagli argomenti.

### Una differenza importante

`Garage<Moto>` e `Garage<Veicolo>` sono **due tipi diversi**: uno non si può usare al posto dell'altro, anche se ogni `Moto` è un `Veicolo`. Il motivo è spiegato nel [Passo 26](26-covarianza.md).

## Nell'Officina

[Parcheggio/Garage.cs](../Parcheggio/Garage.cs) è una classe generica con un vincolo. Ecco le parti che riguardano i generics (l'interno usa un dizionario, [Passo 18](18-dictionary.md)):

```csharp
public class Garage<T> where T : Veicolo
{
    private readonly Dictionary<string, T> _veicoli = [];

    public IEnumerable<T> Veicoli => _veicoli.Values;
    public int CapienzaMassima { get; }
    public int Numero => _veicoli.Count;

    public void Aggiungi(T veicolo) { ... }     // accetta solo T

    public T? TrovaPerTarga(string targa)       // restituisce un T, oppure null
    {
        return _veicoli.TryGetValue(targa, out var veicolo)
            ? veicolo
            : default;
    }
}
```

- `where T : Veicolo` permette di scrivere `veicolo.Targa` dentro il garage.
- `TrovaPerTarga` restituisce `T?`, non `Veicolo?`: da un `Garage<Moto>` esce una `Moto?`, quindi si può leggere direttamente la `Cilindrata`.

In [Program.cs](../Program.cs), sezione `MostraGarage`:

```csharp
var garageVeicoli = new Garage<Veicolo>(5);   // accetta qualsiasi veicolo
var garageMoto = new Garage<Moto>(2);         // accetta solo Moto (e figlie, come MotoElettrica)

ProvaAggiungi(garageMoto, moto);              // ✅
ProvaAggiungi(garageMoto, motoElettrica);     // ✅ MotoElettrica è una Moto
// garageMoto.Aggiungi(auto1);                // ❌ errore di compilazione: un'Auto non è una Moto

var trovata = garageMoto.TrovaPerTarga("M1");
if (trovata is not null)
{
    Console.WriteLine($"trovata {trovata.Marca}, {trovata.Cilindrata}cc");   // Cilindrata senza cast
}
```

E due **metodi generici** che funzionano con qualsiasi garage:

```csharp
// Metodo GENERICO: funziona con qualsiasi Garage<T>, purché T sia un Veicolo
static void ProvaAggiungi<T>(Garage<T> garage, T veicolo) where T : Veicolo
{
    try
    {
        garage.Aggiungi(veicolo);
        Console.WriteLine($"Aggiunto {veicolo.Targa} ({garage.Numero}/{garage.CapienzaMassima})");
    }
    catch (GaragePienoException ex) { ... }          // Passo 14
    catch (VeicoloGiaPresenteException ex) { ... }
}

static void StampaGarage<T>(string nome, Garage<T> garage) where T : Veicolo
{
    Console.WriteLine($"{nome} ({garage.Numero}/{garage.CapienzaMassima}):");
    StampaTutti(garage.Veicoli);
}
```

Il vincolo `where T : Veicolo` va ripetuto sul metodo: il metodo ha il suo `T`, diverso da quello della classe, e deve dichiarare le stesse condizioni per poter usare `Garage<T>`.

## Da ricordare

- `Classe<T>`: il tipo si sceglie quando la usi; il compilatore controlla che sia rispettato.
- `where T : Base` permette di usare i membri di `Base` dentro la classe.
- `T?` + `default`: "un T oppure niente".
- Un metodo può essere generico da solo: `Metodo<T>(...)`; spesso `T` viene dedotto.
- `Classe<Figlia>` e `Classe<Madre>` sono tipi diversi.

---

[← Passo 9](09-validazione-ed-eccezioni.md) · [Indice](README.md) · [Passo 11 →](11-linq.md)
