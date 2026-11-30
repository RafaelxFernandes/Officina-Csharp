# Passo 11 — LINQ

[← Passo 10](10-generics.md) · [Indice](README.md) · [Passo 12 →](12-uguaglianza-record-struct.md)

**File dell'Officina:** [Program.cs](../Program.cs) (sezioni `MostraLinq` ed `MostraEsecuzioneDifferita`)

## In breve

- **LINQ** è un insieme di metodi per interrogare collezioni: filtrare, ordinare, trasformare, contare, raggruppare.
- Ogni metodo riceve una **lambda** (`v => v.Anno > 2020`): una piccola funzione che dice cosa fare con ogni elemento.
- I metodi si **concatenano**: `lista.Where(...).OrderBy(...).Select(...)`.
- Molti metodi sono **pigri** (esecuzione differita): non fanno niente finché qualcuno non legge il risultato.

## Il concetto

### Lambda

Una lambda è una funzione senza nome, scritta in una riga:

```csharp
v => v.Anno > 2020
// "dato v, restituisci v.Anno > 2020"
```

A sinistra di `=>` c'è il parametro (il nome lo scegli tu), a destra il risultato. Cosa sia davvero una lambda è spiegato nel [Passo 21](21-delegati-ed-eventi.md).

### I metodi principali

Esempio con una lista di prodotti (`Nome`, `Prezzo`, `Categoria`):

| Metodo | Cosa fa | Esempio |
|---|---|---|
| `Where` | filtra | `prodotti.Where(p => p.Prezzo < 10)` |
| `Select` | trasforma ogni elemento | `prodotti.Select(p => p.Nome)` |
| `OrderBy` / `OrderByDescending` | ordina | `prodotti.OrderBy(p => p.Prezzo)` |
| `ThenBy` | secondo criterio di ordinamento | `.OrderBy(p => p.Categoria).ThenBy(p => p.Nome)` |
| `Count` | conta (anche con condizione) | `prodotti.Count(p => p.Prezzo > 100)` |
| `Any` / `All` | almeno uno / tutti | `prodotti.Any(p => p.Prezzo == 0)` |
| `First` / `FirstOrDefault` | il primo (o `null` se non c'è) | `prodotti.FirstOrDefault(p => p.Nome == "Pane")` |
| `Sum` / `Average` / `Max` / `Min` | calcoli | `prodotti.Sum(p => p.Prezzo)` |
| `MaxBy` / `MinBy` | l'**elemento** con il valore massimo | `prodotti.MaxBy(p => p.Prezzo)` |
| `OfType<T>` | solo gli elementi di un certo tipo | `animali.OfType<Cane>()` |
| `GroupBy` | raggruppa per una chiave | `prodotti.GroupBy(p => p.Categoria)` |
| `ToList` / `ToArray` | esegue subito e crea una collezione | `.ToList()` |

`Max(p => p.Prezzo)` restituisce **il prezzo** più alto; `MaxBy(p => p.Prezzo)` restituisce **il prodotto** con il prezzo più alto.

### Concatenare

Ogni metodo restituisce una nuova sequenza, su cui si può chiamare il metodo successivo:

```csharp
var economici = prodotti
    .Where(p => p.Prezzo < 10)          // filtro
    .OrderBy(p => p.Prezzo)             // ordino
    .Select(p => $"{p.Nome}: {p.Prezzo} €");   // trasformo in testo
```

La lista originale **non viene modificata**: LINQ legge e produce risultati nuovi.

### Esecuzione differita

`Where`, `Select`, `OrderBy` e simili **non eseguono niente** quando li scrivi: preparano una "ricetta". La ricetta viene eseguita quando qualcuno legge il risultato (`foreach`, `ToList`, `Count`, `First`...), e **ogni volta** che lo legge.

```csharp
var lista = new List<int> { 1, 2, 3 };
var grandi = lista.Where(n => n > 2);          // ricetta, non ancora eseguita
var fotografia = lista.Where(n => n > 2).ToList();   // eseguita subito: risultato "congelato"

lista.Add(10);

Console.WriteLine(grandi.Count());       // 2 -> la ricetta viene eseguita ORA e vede il 10
Console.WriteLine(fotografia.Count);     // 1 -> fotografia di prima
```

Usa `ToList()` quando vuoi "fotografare" il risultato, o quando lo leggerai più volte e non vuoi rieseguire il filtro ogni volta. Come funziona l'esecuzione differita "dentro" è spiegato nel [Passo 22](22-estensioni-e-yield.md).

### `IEnumerable<T>`

Il tipo restituito da quasi tutti i metodi LINQ è `IEnumerable<T>`: "una sequenza che si può scorrere". Lo implementano liste, array, dizionari, set. Un parametro di tipo `IEnumerable<T>` accetta tutte queste collezioni.

## Nell'Officina

Sezione `MostraLinq` in [Program.cs](../Program.cs):

```csharp
// a) filtro
var successiviAl2020 = veicoli.Where(v => v.Anno > 2020);

// b) ordinamento su due criteri
var ordinati = veicoli
    .OrderBy(v => v.Anno)
    .ThenBy(v => v.Marca);   // nel 2025: Ducati, Fiat, Tuc Tuc

// c) trasformazione: solo le targhe
var targhe = veicoli.Select(v => v.Targa);

// d) conteggio per tipo
int ricaricabili = veicoli.OfType<IRicaricabile>().Count();

// e) massimo: dopo OfType<Moto>() gli elementi sono Moto -> Cilindrata senza "is"
var motoPiuPotente = veicoli
    .OfType<Moto>()
    .MaxBy(m => m.Cilindrata);

// f) media: Average accetta direttamente la lambda
double mediaAnni = veicoli.Average(v => v.Anno);
Console.WriteLine($"{mediaAnni:F1}");   // F1 = una cifra decimale
```

La funzione di supporto `ElencoTarghe`, usata in molte sezioni:

```csharp
static string ElencoTarghe(IEnumerable<Veicolo> veicoli)
{
    var targhe = veicoli.Select(v => v.Targa);
    return targhe.Any() ? string.Join(", ", targhe) : "(nessuno)";
}
```

`string.Join(", ", sequenza)` unisce gli elementi con il separatore indicato. `condizione ? A : B` è l'**operatore ternario**: "se la condizione è vera A, altrimenti B".

L'esecuzione differita, sezione `MostraEsecuzioneDifferita`:

```csharp
List<Veicolo> lista = [new Auto("V1", "Vecchia", 2000, 3, Alimentazione.Benzina)];

var ricetta = lista.Where(v => v.Anno > 2020);             // NON eseguita: è solo la "ricetta"
var fotografia = lista.Where(v => v.Anno > 2020).ToList(); // eseguita SUBITO: lista "congelata"

lista.Add(new Auto("N1", "Nuova", 2026, 5, Alimentazione.Benzina));   // aggiunta DOPO

Console.WriteLine($"Senza ToList: {ElencoTarghe(ricetta)}");     // vede N1
Console.WriteLine($"Con ToList:   {ElencoTarghe(fotografia)}");  // (nessuno)
```

LINQ torna in quasi tutti i passi successivi: `GroupBy` nel [Passo 13](13-enum-e-pattern-matching.md), `ToDictionary` nel [Passo 18](18-dictionary.md), metodi LINQ scritti a mano nel [Passo 22](22-estensioni-e-yield.md), LINQ asincrono nel [Passo 24](24-sequenze-asincrone.md).

## Da ricordare

- Lambda: `parametro => risultato`.
- LINQ non modifica la collezione originale: produce sequenze nuove.
- I metodi si concatenano; l'ordine conta (prima filtra, poi ordina: meno elementi da ordinare).
- Esecuzione differita: la query parte quando la leggi, e ogni volta che la leggi. `ToList()` la esegue subito.
- `IEnumerable<T>` è il tipo "sequenza": accetta liste, array, dizionari, risultati di LINQ.

---

[← Passo 10](10-generics.md) · [Indice](README.md) · [Passo 12 →](12-uguaglianza-record-struct.md)
