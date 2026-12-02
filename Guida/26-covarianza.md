# Passo 26 — Covarianza e controvarianza (teoria)

[← Passo 25](25-record-avanzati.md) · [Indice](README.md) · [Passo 27 →](27-generic-host.md)

**Dove si vede nell'Officina:** [Program.cs](../Program.cs) (`StampaGarage<T>`), [Parcheggio/Garage.cs](../Parcheggio/Garage.cs) (`Cerca`), [Estensioni/VeicoloEstensioni.cs](../Estensioni/VeicoloEstensioni.cs)

## In breve

- Ogni `Moto` è un `Veicolo`, ma una `List<Moto>` **non** è una `List<Veicolo>`. Un `IEnumerable<Moto>` invece **è** un `IEnumerable<Veicolo>`.
- La differenza dipende da cosa si può fare con il tipo: se il tipo si può solo **leggere** (`out T`), la conversione verso il tipo più generale è sicura (**covarianza**).
- Se il tipo si può solo **ricevere** (`in T`), è sicura la conversione opposta (**controvarianza**).
- Funziona solo con **interfacce e delegati**, e solo con **tipi riferimento**.

## La domanda

Questo funziona:

```csharp
static void StampaTutti(IEnumerable<Veicolo> veicoli) { ... }

List<Moto> moto = [...];
StampaTutti(moto);                     // ✅ una lista di Moto va bene dove serve IEnumerable<Veicolo>
```

Questo no:

```csharp
static void Parcheggia(List<Veicolo> veicoli) { ... }

Parcheggia(moto);                      // ❌ CS1503: List<Moto> non è una List<Veicolo>
```

## Il motivo: con una `List` si può anche scrivere

Supponiamo che il compilatore lo permettesse:

```csharp
List<Moto> moto = [new Moto(...)];
List<Veicolo> veicoli = moto;          // immaginiamo che sia permesso...
veicoli.Add(new Auto(...));            // ...per List<Veicolo> è legale aggiungere un'Auto...

Moto m = moto[1];                      // 💥 ...ma ora nella lista di MOTO c'è un'AUTO
```

`veicoli` e `moto` sarebbero **la stessa lista** (due riferimenti allo stesso oggetto, [Passo 12](12-uguaglianza-record-struct.md)). Chi la vede "come lista di veicoli" potrebbe metterci dentro qualcosa che non è una moto.

Con `IEnumerable<T>` il rischio non esiste: si può **solo leggere**, non c'è nessun `Add`. Leggere una `Moto` e trattarla come `Veicolo` è sempre sicuro.

## Covarianza: `out T`

La differenza è scritta nella dichiarazione:

```csharp
public interface IEnumerable<out T> { ... }   // out: T esce soltanto
public class List<T> { ... }                  // niente: T entra (Add) ed esce (lettura)
```

**`out T`** è una promessa: "T compare solo come **risultato**, mai come parametro". Grazie a questa promessa il compilatore permette di andare **verso il tipo più generale**: `IEnumerable<Moto>` → `IEnumerable<Veicolo>`.

## Controvarianza: `in T`

Per i tipi che **ricevono** T vale il contrario. `Func` è dichiarato così:

```csharp
public delegate TResult Func<in T, out TResult>(T arg);   // T entra, TResult esce
```

**`in T`** è la promessa opposta: "T compare solo come **parametro**". La direzione si inverte: una funzione che sa gestire **qualsiasi** `Veicolo` sa gestire anche una `Moto`. Si va **verso il tipo più specifico**: `Func<Veicolo, bool>` → `Func<Moto, bool>`.

## Riassunto

| | Parola | T compare come | Conversione permessa | Esempi |
|---|---|---|---|---|
| **Covarianza** | `out T` | solo risultato | `X<Moto>` → `X<Veicolo>` | `IEnumerable<out T>`, `IReadOnlyList<out T>`, `IAsyncEnumerable<out T>`, `Func<..., out TResult>` |
| **Controvarianza** | `in T` | solo parametro | `X<Veicolo>` → `X<Moto>` | `Action<in T>`, `Func<in T, ...>`, `IComparer<in T>`, `IEquatable<in T>` |
| **Invarianza** | (niente) | tutte e due | nessuna | `List<T>`, `Dictionary<K,V>`, `Garage<T>`, `Task<T>` |

## Regole pratiche

- Funziona solo con **interfacce e delegati**, mai con le classi. Per questo `Garage<Moto>` non diventerà mai un `Garage<Veicolo>`: anche aggiungendo `out`, il compilatore non lo permette su una classe.
- Funziona solo con i **tipi riferimento**. `List<int>` non diventa `IEnumerable<object>`, perché `int` è un tipo valore.
- Per i parametri dei tuoi metodi, chiedi **il tipo più "piccolo" che ti basta**. `StampaTutti(IEnumerable<Veicolo>)` accetta liste, array, `Garage<Moto>.Veicoli` e risultati di LINQ; `StampaTutti(List<Veicolo>)` accetterebbe solo `List<Veicolo>`.

## Una trappola storica: gli array

Gli array sono covarianti **anche se ci si può scrivere dentro**. È una scelta dei primi tempi di .NET, rimasta per compatibilità:

```csharp
Veicolo[] veicoli = new Moto[2];       // ✅ compila (covarianza degli array)
veicoli[0] = new Auto(...);            // compila, ma a runtime: 💥 ArrayTypeMismatchException
```

È il problema della `List` immaginaria di prima, che con gli array esiste davvero. Il compilatore non lo vede, quindi .NET controlla **ogni scrittura** a runtime. È un motivo in più per esporre `IEnumerable<T>` o `IReadOnlyList<T>` invece degli array, come fa `Garage.Veicoli`.

## Nell'Officina

L'Officina usa la covarianza in più punti, anche se non è mai scritta esplicitamente.

`StampaGarage<T>` in [Program.cs](../Program.cs): `garage.Veicoli` è un `IEnumerable<T>` (per esempio `IEnumerable<Moto>`), passato a un metodo che chiede `IEnumerable<Veicolo>`:

```csharp
static void StampaGarage<T>(string nome, Garage<T> garage) where T : Veicolo
{
    Console.WriteLine($"{nome} ({garage.Numero}/{garage.CapienzaMassima}):");
    StampaTutti(garage.Veicoli);   // IEnumerable<T> -> IEnumerable<Veicolo>: covarianza
}
```

`TotaleBollo` ([Estensioni/VeicoloEstensioni.cs](../Estensioni/VeicoloEstensioni.cs)) è scritto per `IEnumerable<Veicolo>`, ma si può chiamare su qualsiasi sequenza di veicoli più specifici:

```csharp
List<Moto> soloMoto = [...];
decimal totale = soloMoto.TotaleBollo();   // IEnumerable<Moto> -> IEnumerable<Veicolo>
```

`Garage<Moto>.Cerca` ([Parcheggio/Garage.cs](../Parcheggio/Garage.cs)) chiede una `Func<Moto, bool>`, ma accetta una funzione scritta per qualsiasi veicolo:

```csharp
Func<Veicolo, bool> recente = v => v.Anno > 2020;   // scritta per QUALSIASI veicolo
var trovate = garageMoto.Cerca(recente);            // Func<Veicolo, bool> -> Func<Moto, bool>: controvarianza
```

E `Garage<T>` è **invariante**: `Garage<Moto>` e `Garage<Veicolo>` restano due tipi distinti ([Passo 10](10-generics.md)). È giusto così, perché il garage ha `Aggiungi(T)`: un `Garage<Moto>` visto come `Garage<Veicolo>` accetterebbe un'auto.

## Da ricordare

- `out T` (solo in uscita) → covarianza: `X<Figlia>` va bene dove serve `X<Madre>`.
- `in T` (solo in entrata) → controvarianza: `X<Madre>` va bene dove serve `X<Figlia>`.
- Niente `in`/`out` (es. `List<T>`) → invarianza: nessuna conversione.
- Solo interfacce e delegati, solo tipi riferimento.
- Nei parametri, preferisci `IEnumerable<T>` / `IReadOnlyList<T>` a `List<T>` e agli array.

---

[← Passo 25](25-record-avanzati.md) · [Indice](README.md) · [Passo 27 →](27-generic-host.md)
