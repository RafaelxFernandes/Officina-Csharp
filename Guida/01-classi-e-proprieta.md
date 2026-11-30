# Passo 1 — Classi, proprietà e costruttori

[Indice](README.md) · [Passo 2 →](02-ereditarieta.md)

**File dell'Officina:** [Veicoli/Veicolo.cs](../Veicoli/Veicolo.cs), [Program.cs](../Program.cs)

## In breve

- Una **classe** è uno stampo: descrive quali dati e quali comportamenti avranno gli oggetti di quel tipo.
- Un **oggetto** (o **istanza**) è una copia concreta creata con `new`.
- I dati si espongono con le **proprietà** (`{ get; set; }`), non con campi pubblici.
- Il **costruttore** è il metodo speciale che prepara l'oggetto al momento della creazione.

## Il concetto

### Classe e oggetto

```csharp
public class Lampada
{
    // Proprietà: dati dell'oggetto
    public string Colore { get; set; }
    public bool Accesa { get; private set; }   // leggibile da tutti, modificabile solo da dentro la classe

    // Costruttore: stesso nome della classe, nessun tipo di ritorno
    public Lampada(string colore)
    {
        Colore = colore;
        Accesa = false;
    }

    // Metodo: comportamento dell'oggetto
    public void Accendi()
    {
        Accesa = true;
    }
}
```

```csharp
var lampada = new Lampada("rossa");   // new chiama il costruttore e crea l'oggetto
lampada.Accendi();                    // chiamo un metodo SU quell'oggetto
Console.WriteLine(lampada.Accesa);    // True

// lampada.Accesa = false;            // ❌ errore: il set è private
```

### Campi e proprietà

Un **campo** è una variabile che appartiene all'oggetto. Per convenzione i campi sono `private` e il loro nome inizia con `_`:

```csharp
private int _contatore;
```

Una **proprietà** è il modo C# di esporre un dato all'esterno. Da fuori si usa come una variabile (`lampada.Colore = "blu"`), ma dentro può avere logica:

| Forma | Significato |
|---|---|
| `public string Colore { get; set; }` | proprietà automatica: il compilatore crea il campo nascosto |
| `public bool Accesa { get; private set; }` | tutti possono leggerla, solo la classe può modificarla |
| `public string Targa { get; }` | si può assegnare **solo nel costruttore**, poi non cambia più |
| `public int Doppio => Valore * 2;` | **calcolata**: ricalcolata a ogni lettura, non memorizza niente |

> **`=>` calcola, `{ get; set; }` memorizza.** `public int Livello => 30;` restituisce *sempre* 30: non è un valore iniziale, è una formula.

Le proprietà con validazione (un `set` con un controllo dentro) sono nel [Passo 9](09-validazione-ed-eccezioni.md).

### Il costruttore

- Ha lo **stesso nome della classe** e **nessun tipo di ritorno** (nemmeno `void`).
- Riceve i dati necessari a creare un oggetto valido.
- Se non ne scrivi nessuno, C# ne crea uno vuoto. Se ne scrivi uno con parametri, quello vuoto non esiste più.

I parametri del costruttore si scrivono in minuscolo (`colore`), le proprietà in maiuscolo (`Colore`): `Colore = colore;` vuol dire "copia il parametro nella proprietà".

### `var` e interpolazione di stringhe

```csharp
var lampada = new Lampada("rossa");   // var: il tipo lo deduce il compilatore (Lampada)
Lampada altra = new("verde");         // forma equivalente: il tipo è a sinistra, new() lo deduce

string testo = $"La lampada {lampada.Colore} è accesa? {lampada.Accesa}";
// $"..." = interpolazione: le espressioni tra { } vengono calcolate e inserite nel testo
```

`var` non vuol dire "tipo qualsiasi": il tipo è deciso una volta per tutte al momento della dichiarazione.

### Metodi di istanza

Un metodo dentro la classe lavora **sui dati del proprio oggetto**. Non serve passargli come parametri i dati che l'oggetto ha già:

```csharp
// ✅ usa le proprietà dell'oggetto
public string Descrivi() => $"Lampada {Colore}";

// ❌ inutile: l'oggetto conosce già il suo colore
public string Descrivi(string colore) => $"Lampada {colore}";
```

## Nell'Officina

La classe base del progetto è `Veicolo` ([Veicoli/Veicolo.cs](../Veicoli/Veicolo.cs)). Questa è la parte che riguarda il Passo 1 (le altre parti sono spiegate nei passi successivi):

```csharp
public abstract class Veicolo : IEquatable<Veicolo>
{
    public string Targa { get; }              // solo get: assegnata nel costruttore, poi non cambia

    public string Marca { get; set; }         // leggibile e modificabile da tutti

    public int Anno { get; private set; }     // leggibile da tutti, modificabile solo da Veicolo

    public Alimentazione Alimentazione { get; }

    public Veicolo(string targa, string marca, int anno, Alimentazione alimentazione)
    {
        // ... validazione della targa (Passo 9) ...

        Targa = targa;
        Marca = marca;
        Anno = anno;
        Alimentazione = alimentazione;
    }
}
```

Le tre proprietà mostrano i tre livelli di accesso:

- `Marca { get; set; }`: la marca si può correggere in qualsiasi momento.
- `Anno { get; private set; }`: solo il codice dentro `Veicolo` può cambiarlo.
- `Targa { get; }`: una volta creato il veicolo, la targa non cambia più. È l'identità del veicolo (Passi 9, 12 e 18 spiegano perché è importante).

In [Program.cs](../Program.cs) gli oggetti vengono creati con `new` e messi in una lista:

```csharp
var auto1 = new Auto("A1", "Tuc Tuc", 2025, 2, Alimentazione.Benzina);
var moto1 = new Moto("M1", "Yamaha", 1990, 200, Alimentazione.Benzina);

List<Veicolo> veicoli = [auto1, auto2, moto1, moto2, autoElettrica1, motoElettrica1];
```

`[a, b, c]` è una **collection expression**: crea la lista già con gli elementi dentro.

## Da ricordare

- Classe = stampo, oggetto = copia concreta creata con `new`.
- Campi `private` con `_`, proprietà `public` con la maiuscola.
- `{ get; set; }`, `{ get; private set; }`, `{ get; }` e `=>` hanno significati diversi: scegli il più restrittivo che ti basta.
- Il costruttore prepara un oggetto **valido**: se un dato è obbligatorio, chiedilo nel costruttore.
- Sempre le graffe `{ }` dopo `if`, `for`, `foreach`, anche per una sola istruzione: senza graffe solo la prima riga fa parte del blocco, qualunque sia l'indentazione.

---

[Indice](README.md) · [Passo 2 →](02-ereditarieta.md)
