# Passo 13 — Enum e `switch` con pattern matching

[← Passo 12](12-uguaglianza-record-struct.md) · [Indice](README.md) · [Passo 14 →](14-eccezioni-personalizzate.md)

**File dell'Officina:** [Veicoli/Alimentazione.cs](../Veicoli/Alimentazione.cs), [Bollo/CalcolatoreBollo.cs](../Bollo/CalcolatoreBollo.cs), [Program.cs](../Program.cs) (sezione `MostraBollo`)

## In breve

- Un **`enum`** è un elenco di valori con un nome (`Benzina`, `Diesel`...). Al posto di stringhe o numeri "magici", il compilatore controlla che il valore esista.
- Dietro le quinte un enum è un **`int`** con un nome.
- Lo **`switch` espressione** sceglie un risultato in base a dei **pattern**: tipo, valori delle proprietà, confronti.
- I casi vengono controllati **dall'alto in basso**: vince il primo che corrisponde.

## Il concetto

### Enum

```csharp
public enum Taglia { Piccola, Media, Grande }

var t = Taglia.Media;
// var x = Taglia.Gigante;   // ❌ errore di compilazione: valore inesistente
```

Con una stringa (`"media"`, `"Media"`, `"medio"`...) un errore di battitura passa inosservato fino all'esecuzione. Con un enum, l'errore lo trova il compilatore, e l'editor suggerisce i valori possibili.

### Un enum è un numero con un nome

```csharp
int n = (int)Taglia.Media;          // 1 (i valori partono da 0)
var strana = (Taglia)42;            // compila! È un Taglia che vale 42, senza nome
Console.WriteLine(strana);          // 42

bool esiste = Enum.IsDefined(strana);           // False: controlla che il valore abbia un nome
foreach (var taglia in Enum.GetValues<Taglia>()) // tutti i valori dell'enum
{
    Console.WriteLine(taglia);      // Piccola, Media, Grande
}
```

`ToString()` di un enum restituisce il nome (`"Media"`). Quando un enum arriva dall'esterno (un file, un input) conviene controllarlo con `Enum.IsDefined`.

### `switch` espressione

```csharp
decimal Sconto(Taglia t) => t switch
{
    Taglia.Piccola => 0.05m,
    Taglia.Media   => 0.10m,
    Taglia.Grande  => 0.15m,
    _ => throw new ArgumentException($"Taglia sconosciuta: {t}")   // _ = "tutto il resto"
};
```

Ogni riga è `pattern => risultato`. Lo `switch` espressione **restituisce un valore**, quindi si può usare a destra di `=` o dopo `=>`. Il suffisso `m` indica un `decimal` (il tipo giusto per i soldi: niente errori di arrotondamento).

### Pattern

| Pattern | Esempio | Corrisponde se... |
|---|---|---|
| costante | `Taglia.Media` | il valore è uguale |
| tipo | `Cane` | l'oggetto è un `Cane` (o una sua figlia) |
| proprietà | `{ Eta: 3 }` | la proprietà ha quel valore |
| relazionale | `{ Eta: > 10 }` | il confronto è vero |
| tipo + proprietà | `Cane { Addestrato: true }` | entrambe le cose |
| scarto | `_` | sempre (il caso finale) |

```csharp
string Descrivi(Animale a) => a switch
{
    Cane { Addestrato: true } => "cane addestrato",
    Cane                      => "cane",
    { Eta: > 15 }             => "animale anziano",
    _                         => "animale"
};
```

### L'ordine dei casi

I casi si controllano **in ordine**, e vince il **primo** che corrisponde. Un caso specifico deve stare **prima** di uno più generale: se `Cane` fosse sopra `Cane { Addestrato: true }`, il secondo non verrebbe mai raggiunto. In quel caso il compilatore dà l'errore **CS8510** ("il pattern è già gestito da un caso precedente").

## Nell'Officina

L'enum [Veicoli/Alimentazione.cs](../Veicoli/Alimentazione.cs):

```csharp
public enum Alimentazione { Benzina, Diesel, Gpl, Elettrica }
```

Ogni veicolo ha la sua `Alimentazione`. `AutoElettrica` e `MotoElettrica` passano sempre `Alimentazione.Elettrica` alla madre, senza chiederla nel costruttore.

[Bollo/CalcolatoreBollo.cs](../Bollo/CalcolatoreBollo.cs) calcola il bollo con uno `switch` su tipi e proprietà:

```csharp
public static decimal Calcola(Veicolo v) => v switch
{
    { Alimentazione: Alimentazione.Elettrica } => 0m,     // 1. qualsiasi elettrico: gratis

    Moto { Cilindrata: > 500 } => 80m,                    // 2. moto grosse
    Moto => 40m,                                          // 3. tutte le altre moto

    Auto { Alimentazione: Alimentazione.Diesel } => 200m, // 4. auto diesel
    Auto => 150m,                                         // 5. tutte le altre auto

    _ => throw new ArgumentException("Tipo di veicolo non valido")
};
```

L'**ordine** decide il risultato. Una `MotoElettrica` da 5000cc corrisponderebbe sia al caso 1 sia al caso 2: vince il caso 1 perché viene prima, quindi paga 0 €. Se il caso dell'elettrico fosse in fondo, le moto elettriche pagherebbero 80 €.

Sezione `MostraBollo` in [Program.cs](../Program.cs):

```csharp
// ",-5" = allinea a sinistra in 5 caratteri, ",4" = allinea a destra in 4 -> colonne ordinate
foreach (var v in veicoli)
{
    Console.WriteLine($"  {v.Targa,-5} {v.Alimentazione,-10} {CalcolatoreBollo.Calcola(v),4} €");
}

decimal totale = veicoli.Sum(v => CalcolatoreBollo.Calcola(v));

// Un gruppo per ogni alimentazione PRESENTE nella lista
var gruppi = veicoli
    .GroupBy(v => v.Alimentazione)   // chiave del gruppo = alimentazione
    .OrderBy(g => g.Key);

foreach (var gruppo in gruppi)
{
    // un gruppo è a sua volta una sequenza di veicoli: Count() e Select() funzionano anche qui
    var targhe = string.Join(", ", gruppo.Select(v => v.Targa));
    Console.WriteLine($"  {gruppo.Key,-10} {gruppo.Count()} ({targhe})");
}

// TUTTI i valori dell'enum, anche quelli senza veicoli (Gpl: 0)
foreach (var alimentazione in Enum.GetValues<Alimentazione>())
{
    int quanti = veicoli.Count(v => v.Alimentazione == alimentazione);
    Console.WriteLine($"  {alimentazione,-10} {quanti}");
}
```

- **`GroupBy`** crea un gruppo per ogni chiave **presente**; ogni gruppo ha una `Key` ed è a sua volta una sequenza.
- **`Enum.GetValues`** elenca **tutti** i valori, anche quelli senza veicoli: le due tecniche rispondono a domande diverse.
- **`{valore,-10}`** e **`{valore,4}`** nell'interpolazione allineano il testo in colonne.

## Da ricordare

- `enum` = valori con nome, controllati dal compilatore; dietro c'è un `int`.
- `(Enum)42` compila: per valori che arrivano da fuori, controlla con `Enum.IsDefined`.
- `switch` espressione: `pattern => risultato`, restituisce un valore, `_` per il resto.
- Pattern di tipo, di proprietà, relazionali, combinabili.
- Ordine dei casi: dal più specifico al più generale. Vince il primo.

---

[← Passo 12](12-uguaglianza-record-struct.md) · [Indice](README.md) · [Passo 14 →](14-eccezioni-personalizzate.md)
