# Passo 12 — Uguaglianza, `record` e `struct`

[← Passo 11](11-linq.md) · [Indice](README.md) · [Passo 13 →](13-enum-e-pattern-matching.md)

**File dell'Officina:** [Veicoli/Veicolo.cs](../Veicoli/Veicolo.cs), [Veicoli/Proprietario.cs](../Veicoli/Proprietario.cs), [Program.cs](../Program.cs) (sezione `MostraUguaglianza`)

## In breve

- Per le classi, di default "uguale" vuol dire "**lo stesso oggetto in memoria**" (uguaglianza per **riferimento**).
- Per confrontare i **valori** si ridefiniscono `Equals` **e** `GetHashCode`, sempre insieme.
- `==` sulle classi continua a confrontare i riferimenti, anche dopo aver ridefinito `Equals`.
- Un **`record`** confronta per valore automaticamente; uno **`struct`** è un tipo valore, che viene **copiato** quando lo assegni.

## Il concetto

### Riferimenti

Una variabile di tipo classe non contiene l'oggetto: contiene un **riferimento** (un "indirizzo") all'oggetto.

```csharp
var a = new Libro("Il Gattopardo", "Tomasi");
var b = new Libro("Il Gattopardo", "Tomasi");   // stessi dati, ma un SECONDO oggetto
var c = a;                                       // c punta allo STESSO oggetto di a

Console.WriteLine(a == b);   // False: due oggetti diversi
Console.WriteLine(a == c);   // True: stesso oggetto
```

Conseguenza importante: se modifichi l'oggetto attraverso `c`, lo vedi anche da `a`, perché è lo stesso oggetto.

### Ridefinire `Equals` e `GetHashCode`

Se per te due libri con lo stesso codice ISBN sono "lo stesso libro":

```csharp
public override bool Equals(object? obj) => obj is Libro altro && Isbn == altro.Isbn;

public override int GetHashCode() => Isbn.GetHashCode();
```

**Regola d'oro:** se due oggetti sono uguali per `Equals`, devono avere lo **stesso** `GetHashCode`. Per questo si ridefiniscono sempre insieme, e usando gli **stessi campi**.

### A cosa serve `GetHashCode`

`HashSet<T>` e `Dictionary<K,V>` ([Passo 18](18-dictionary.md)) non confrontano ogni elemento con tutti gli altri: usano l'hash per andare direttamente nel "cassetto" giusto, e solo lì usano `Equals`.

```csharp
var set = new HashSet<Libro> { a, b };
Console.WriteLine(set.Count);   // 1 con Equals/GetHashCode ridefiniti, 2 senza
```

**Attenzione:** se un campo usato in `GetHashCode` cambia dopo che l'oggetto è stato messo in un `HashSet` o usato come chiave di un dizionario, l'oggetto finisce nel "cassetto sbagliato" e non viene più trovato. I campi usati per l'uguaglianza dovrebbero essere **immutabili**.

### `==` non cambia

Ridefinire `Equals` **non** cambia `==`. Sulle classi `==` resta il confronto tra riferimenti (a meno di ridefinire anche l'operatore, cosa che i `record` fanno da soli).

### `record`: uguaglianza per valore già pronta

```csharp
public record Punto(int X, int Y);   // record "posizionale": proprietà, costruttore e altro già pronti

var p1 = new Punto(1, 2);
var p2 = new Punto(1, 2);

Console.WriteLine(p1 == p2);        // True: stessi valori
Console.WriteLine(p1.Equals(p2));   // True
Console.WriteLine(p1);              // Punto { X = 1, Y = 2 }  -> ToString già pronto

var p3 = p1 with { Y = 5 };         // copia di p1 con Y cambiato; p1 resta com'era
```

Un `record` genera da solo: proprietà, costruttore, `Equals`, `GetHashCode`, `==`, `!=`, `ToString()` e il supporto a `with`. È ideale per oggetti che rappresentano **dati** (un indirizzo, un proprietario, una coordinata). I record con proprietà `required`/`init` sono nel [Passo 25](25-record-avanzati.md).

### `struct`: tipo valore

```csharp
public struct Colore
{
    public int R, G, B;
}

var rosso = new Colore { R = 255 };
var copia = rosso;     // COPIA dei valori, non un secondo riferimento
copia.R = 0;

Console.WriteLine(rosso.R);   // 255: l'originale non è cambiato
```

| | `class` | `struct` |
|---|---|---|
| Tipo | riferimento | valore |
| Assegnazione `b = a` | due variabili, **un** oggetto | due copie indipendenti |
| Può essere `null` | sì | no (a meno di `Colore?`) |
| Ereditarietà | sì | no |
| Uso tipico | oggetti con identità e comportamento | valori piccoli (coordinate, colori, date) |

`int`, `double`, `bool`, `decimal`, `DateTime` sono tutti `struct`. `string` è una classe, ma si comporta come un valore: è immutabile e `==` confronta il testo.

## Nell'Officina

`Veicolo` ridefinisce l'uguaglianza sulla **targa** ([Veicoli/Veicolo.cs](../Veicoli/Veicolo.cs)). Versione finale, con `IEquatable<Veicolo>` aggiunto nel [Passo 25](25-record-avanzati.md):

```csharp
public bool Equals(Veicolo? altro)
{
    return altro is not null && Targa == altro.Targa;
}

public override bool Equals(object? obj)
{
    return Equals(obj as Veicolo);
}

public override int GetHashCode()
{
    return Targa.GetHashCode();
}
```

La targa è immutabile (`{ get; }`, [Passo 9](09-validazione-ed-eccezioni.md)): l'hash di un veicolo non può cambiare mentre è dentro un `HashSet` o un dizionario.

Sezione `MostraUguaglianza` in [Program.cs](../Program.cs):

```csharp
var moto1 = new Moto("M1", "Yamaha", 1990, 200, Alimentazione.Benzina);
var moto2 = new Moto("M1", "Ducati", 2025, 900, Alimentazione.Benzina);   // stessa targa

Console.WriteLine($"{moto1.Targa} Equals {moto2.Targa}? {moto1.Equals(moto2)}");   // True
Console.WriteLine($"{moto1.Targa} == {moto2.Targa}? {moto1 == moto2}");           // False: riferimenti

var insieme = new HashSet<Veicolo> { moto1, moto2 };   // la seconda è "uguale" alla prima
Console.WriteLine(insieme.Count);                      // 1

// Record: Equals e == confrontano i valori
var p1 = new Proprietario { Nome = "Mario", Cognome = "Rossi", CodiceFiscale = "RSSMRA80A01H501U" };
var p2 = new Proprietario { Nome = "Mario", Cognome = "Rossi", CodiceFiscale = "RSSMRA80A01H501U" };
Console.WriteLine($"p1 == p2? {p1 == p2}");            // True

var p3 = p1 with { Nome = "Pippo" };                   // copia con il nome cambiato
```

Il `Garage` rifiuta un veicolo con una targa già presente anche se è un oggetto diverso: è questa uguaglianza sulla targa a deciderlo ([Passo 14](14-eccezioni-personalizzate.md), [Passo 18](18-dictionary.md)).

## Da ricordare

- Classi: `==` e `Equals` di default confrontano i **riferimenti**.
- `Equals` e `GetHashCode` si ridefiniscono **insieme**, sugli **stessi** campi, possibilmente immutabili.
- Ridefinire `Equals` non cambia `==` nelle classi.
- `record`: uguaglianza per valore, `ToString` e `with` già pronti.
- `struct`: tipo valore, ogni assegnazione è una copia.

---

[← Passo 11](11-linq.md) · [Indice](README.md) · [Passo 13 →](13-enum-e-pattern-matching.md)
