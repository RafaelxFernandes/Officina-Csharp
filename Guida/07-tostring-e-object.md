# Passo 7 — `ToString()` e la classe `object`

[← Passo 6](06-composizione.md) · [Indice](README.md) · [Passo 8 →](08-static.md)

**File dell'Officina:** [Veicoli/Veicolo.cs](../Veicoli/Veicolo.cs), [Veicoli/Auto.cs](../Veicoli/Auto.cs), [Veicoli/AutoElettrica.cs](../Veicoli/AutoElettrica.cs)

## In breve

- **Ogni** classe C# eredita, direttamente o indirettamente, da `object`.
- `object` offre alcuni metodi `virtual` che tutte le classi possono ridefinire: `ToString()`, `Equals()`, `GetHashCode()`.
- `ToString()` restituisce la descrizione testuale dell'oggetto. `Console.WriteLine(x)` e l'interpolazione `$"{x}"` lo chiamano automaticamente.
- Una classe **restituisce** la sua descrizione con `ToString()`; **non** la stampa da sola.

## Il concetto

### Tutti discendono da `object`

Anche se scrivi `class Lampada { }` senza nessuna madre, il compilatore la tratta come `class Lampada : object`. Per questo qualsiasi oggetto ha già dei metodi che non hai scritto tu:

| Metodo di `object` | Cosa fa di default | Si ridefinisce per... |
|---|---|---|
| `ToString()` | restituisce il nome completo del tipo (`"Officina.Veicoli.Auto"`) | dare una descrizione leggibile |
| `Equals(object?)` | confronta i **riferimenti** (stesso oggetto?) | confrontare i valori ([Passo 12](12-uguaglianza-record-struct.md)) |
| `GetHashCode()` | numero legato al riferimento | va ridefinito insieme a `Equals` |

### Ridefinire `ToString()`

```csharp
public class Libro
{
    public string Titolo { get; }
    public string Autore { get; }

    public Libro(string titolo, string autore)
    {
        Titolo = titolo;
        Autore = autore;
    }

    public override string ToString() => $"\"{Titolo}\" di {Autore}";
}
```

```csharp
var libro = new Libro("Il Gattopardo", "Tomasi di Lampedusa");

Console.WriteLine(libro);                  // "Il Gattopardo" di Tomasi di Lampedusa
string riga = $"Sto leggendo {libro}";     // anche l'interpolazione chiama ToString()
```

Senza l'`override`, verrebbe stampato `Libro` (con il namespace davanti): l'implementazione di `object`.

### Restituire, non stampare

Una classe non dovrebbe chiamare `Console.WriteLine` per descriversi. Se `ToString()` **restituisce** una stringa, chi la usa decide cosa farne: stamparla, salvarla in un file, mostrarla in una pagina web, confrontarla in un test. Se la classe stampa da sola, funziona solo in una console.

### Catene di `ToString()`

Con più livelli di ereditarietà, ogni classe aggiunge il suo pezzo con `base.ToString()` ([Passo 2](02-ereditarieta.md)):

```csharp
public override string ToString() => $"{base.ToString()}, pagine: {Pagine}";
```

### Impedire ulteriori ridefinizioni: `sealed`

Un `override` resta a sua volta ridefinibile dalle classi figlie. Per bloccarlo:

```csharp
public sealed override string ToString() => ...;   // nessuna figlia potrà ridefinirlo
public sealed class Fattura { ... }                 // nessuna classe potrà ereditare da Fattura
```

## Nell'Officina

`ToString()` è ridefinito a ogni livello della gerarchia, e ogni livello riusa quello sopra:

```csharp
// Veicolo
public override string ToString()
{
    return $"{Marca} ({Anno}) - targa '{Targa}' - numero ruote = {NumeroRuote}";
}

// Auto : Veicolo
public override string ToString() => $"{base.ToString()} / Numero porte: {NumeroPorte}";

// AutoElettrica : Auto
public override string ToString() => $"{base.ToString()} / Livello batteria = {LivelloBatteria}%";
```

Per un'`AutoElettrica`, `Console.WriteLine(v)` produce le tre parti concatenate:

```
Tesla (2030) - targa 'AE1' - numero ruote = 4 / Numero porte: 6 / Livello batteria = 30%
```

Nel codice di [Program.cs](../Program.cs) basta scrivere `Console.WriteLine(v)` o `$"  {v}"`: la descrizione la sceglie l'oggetto ([Passo 3](03-polimorfismo.md)).

Più avanti, `Equals` e `GetHashCode` di `object` vengono ridefiniti in `Veicolo` ([Passo 12](12-uguaglianza-record-struct.md)), e i `record` generano da soli un `ToString()` con tutte le proprietà ([Passo 25](25-record-avanzati.md)).

## Da ricordare

- Ogni classe eredita da `object`: `ToString`, `Equals`, `GetHashCode` esistono sempre.
- `Console.WriteLine(x)` e `$"{x}"` chiamano `x.ToString()`.
- `ToString()` restituisce una stringa, non stampa.
- Con l'ereditarietà, `base.ToString()` evita di ripetere la descrizione comune.
- `sealed` blocca ulteriori `override` (su un metodo) o l'ereditarietà (su una classe).

---

[← Passo 6](06-composizione.md) · [Indice](README.md) · [Passo 8 →](08-static.md)
