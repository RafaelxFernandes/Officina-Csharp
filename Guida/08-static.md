# Passo 8 — Membri statici

[← Passo 7](07-tostring-e-object.md) · [Indice](README.md) · [Passo 9 →](09-validazione-ed-eccezioni.md)

**File dell'Officina:** [Veicoli/Veicolo.cs](../Veicoli/Veicolo.cs), [Bollo/CalcolatoreBollo.cs](../Bollo/CalcolatoreBollo.cs), [Program.cs](../Program.cs)

## In breve

- Un membro **`static`** appartiene alla **classe**, non ai singoli oggetti: ne esiste **una sola copia**, condivisa da tutti.
- Si usa scrivendo il nome della classe: `Veicolo.TotaleCreati`, `Math.Max(3, 5)`, `Console.WriteLine(...)`.
- Un metodo statico **non ha un oggetto** su cui lavorare: non può usare le proprietà di istanza (`Targa`, `Marca`...).
- Una **classe `static`** contiene solo membri statici e non si può istanziare.

## Il concetto

### Di istanza o statico?

```csharp
public class Biglietto
{
    // statico: UNO solo per tutta la classe
    public static int Venduti { get; private set; }

    // di istanza: ogni biglietto ha il suo
    public int Numero { get; }

    public Biglietto()
    {
        Venduti++;            // aumenta il contatore condiviso
        Numero = Venduti;     // ogni biglietto ricorda il proprio numero
    }

    // statico: non lavora su un biglietto, lavora con i parametri che riceve
    public static decimal PrezzoScontato(decimal prezzo, int percentuale) =>
        prezzo * (100 - percentuale) / 100;
}
```

```csharp
var b1 = new Biglietto();
var b2 = new Biglietto();

Console.WriteLine(b1.Numero);              // 1   -> di istanza: si usa sull'oggetto
Console.WriteLine(b2.Numero);              // 2
Console.WriteLine(Biglietto.Venduti);      // 2   -> statico: si usa sulla classe
Console.WriteLine(Biglietto.PrezzoScontato(20m, 10));   // 18
```

### Cosa non può fare un metodo statico

Un metodo statico non viene chiamato **su** un oggetto, quindi non sa "di quale biglietto" si sta parlando:

```csharp
public static string Descrivi() => $"Biglietto n. {Numero}";
// ❌ CS0120: "È necessario un riferimento a un oggetto" -> quale Numero? di quale biglietto?
```

Se un metodo ha bisogno dei dati di un oggetto, deve essere di istanza, oppure ricevere l'oggetto come parametro.

### Quando usare `static`

- **Contatori e dati condivisi** da tutti gli oggetti (`Venduti`).
- **Funzioni pure**: ricevono tutto quello che serve come parametri e restituiscono un risultato, senza stato (`Math.Max`, `PrezzoScontato`).
- **Classi di sole funzioni**: `static class` (come `Math` o `Console`).

Attenzione ai dati statici modificabili: sono condivisi da **tutto** il programma, quindi qualunque parte del codice può cambiarli. Nei test automatici, che girano in parallelo, un contatore statico dà risultati imprevedibili ([Passo 16](16-test-xunit.md)).

### Classe statica

```csharp
public static class Convertitore
{
    public static double CelsiusInFahrenheit(double c) => c * 9 / 5 + 32;
}

// var c = new Convertitore();   // ❌ una classe static non si può istanziare
double f = Convertitore.CelsiusInFahrenheit(20);   // 68
```

## Nell'Officina

In [Veicoli/Veicolo.cs](../Veicoli/Veicolo.cs) ci sono un contatore e una funzione statica:

```csharp
public static int TotaleCreati { get; private set; }   // quanti veicoli sono stati creati in tutto

public static bool TargaValida(string targa)            // funzione pura: lavora solo sul parametro
{
    return !string.IsNullOrWhiteSpace(targa)
        && targa.Length >= 2;
}
```

- `TotaleCreati` viene incrementato nel costruttore (`TotaleCreati++;`) e letto in [Program.cs](../Program.cs) con `Veicolo.TotaleCreati`.
- `TargaValida` è statica perché serve **prima** che il veicolo esista: il costruttore la usa per decidere se crearlo ([Passo 9](09-validazione-ed-eccezioni.md)). Si può anche chiamare da fuori: `Veicolo.TargaValida("AB123CD")`.

[Bollo/CalcolatoreBollo.cs](../Bollo/CalcolatoreBollo.cs) è una classe statica: non ha stato, contiene solo una funzione ([Passo 13](13-enum-e-pattern-matching.md)):

```csharp
public static class CalcolatoreBollo
{
    public static decimal Calcola(Veicolo v) => v switch { ... };
}

decimal bollo = CalcolatoreBollo.Calcola(auto1);
```

### Funzioni locali statiche in `Program.cs`

Le sezioni di [Program.cs](../Program.cs) sono **funzioni locali** (funzioni dichiarate dentro il codice principale) marcate `static`:

```csharp
static void MostraLinq(List<Veicolo> veicoli) { ... }
```

Qui `static` ha un significato in più: la funzione **non può usare le variabili** dichiarate fuori da lei (come `auto1` o `veicoli`). Deve riceverle come parametri. Così ogni sezione dichiara esplicitamente di cosa ha bisogno.

## Da ricordare

- `static` = della classe, una copia sola; senza `static` = di ogni oggetto.
- Si usa con il nome della classe: `Veicolo.TotaleCreati`.
- Un metodo statico non ha `this`: niente proprietà di istanza.
- `static class`: solo membri statici, niente `new`.
- I dati statici modificabili sono condivisi da tutti: usali con prudenza.

---

[← Passo 7](07-tostring-e-object.md) · [Indice](README.md) · [Passo 9 →](09-validazione-ed-eccezioni.md)
