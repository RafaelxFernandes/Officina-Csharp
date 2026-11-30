# Passo 22 — Metodi di estensione e `yield return`

[← Passo 21](21-delegati-ed-eventi.md) · [Indice](README.md) · [Passo 23 →](23-cancellation-token.md)

**File dell'Officina:** [Estensioni/VeicoloEstensioni.cs](../Estensioni/VeicoloEstensioni.cs), [Servizi/Accettazione.cs](../Servizi/Accettazione.cs), [Program.cs](../Program.cs) (sezione `MostraEstensioni`)

## In breve

- Un **metodo di estensione** "aggiunge" un metodo a un tipo esistente senza modificarlo: si dichiara `static`, in una classe `static`, con **`this`** davanti al primo parametro.
- Si chiama come se fosse un metodo dell'oggetto: `"anna".EPalindromo()`. Tutto LINQ è fatto così.
- **`yield return`** permette di scrivere un metodo che produce una sequenza **un elemento alla volta**, solo quando qualcuno lo chiede.
- È così che funziona l'**esecuzione differita** di LINQ ([Passo 11](11-linq.md)).

## Il concetto

### Metodi di estensione

Tre regole:

1. stanno in una classe **`static`**;
2. sono metodi **`static`**;
3. il primo parametro ha davanti **`this`**: è il tipo che stai estendendo.

```csharp
namespace Testi;

public static class StringaEstensioni
{
    public static bool EPalindromo(this string testo)
    {
        string pulito = testo.ToLower().Replace(" ", "");
        return pulito.SequenceEqual(pulito.Reverse());
    }

    // Altri parametri dopo il primo: si passano normalmente
    public static string Tronca(this string testo, int lunghezza) =>
        testo.Length <= lunghezza ? testo : testo[..lunghezza] + "...";
}
```

```csharp
using Testi;                            // senza questo using, i metodi "non esistono"

bool p = "Anna".EPalindromo();          // si chiama come un metodo dell'oggetto...
bool q = StringaEstensioni.EPalindromo("Anna");   // ...ma in realtà il compilatore scrive questo
string t = "Officina meccanica".Tronca(8);        // "Officina..."
```

`testo[..lunghezza]` prende i primi `lunghezza` caratteri (un **intervallo**: `..n` = "dall'inizio fino a n escluso").

Cose da sapere:

- Un metodo di estensione **non è davvero dentro la classe**: vede solo i membri pubblici.
- Se la classe ha già un metodo con lo stesso nome, vince sempre quello della classe.
- Funziona solo se il suo namespace è importato con `using`.

### LINQ è fatto di metodi di estensione

La firma di `Where`:

```csharp
public static IEnumerable<T> Where<T>(this IEnumerable<T> sorgente, Func<T, bool> condizione)
```

`this` sul primo parametro (questo passo), una `Func` come secondo ([Passo 21](21-delegati-ed-eventi.md)), un metodo generico ([Passo 10](10-generics.md)). E funziona su liste e array solo perché `ImplicitUsings` importa `System.Linq` ([Passo 17](17-namespace.md)).

### `yield return`: sequenze pigre

```csharp
static IEnumerable<int> Pari(int massimo)
{
    for (int i = 0; i <= massimo; i += 2)
    {
        Console.WriteLine($"  (calcolo {i})");
        yield return i;          // "consegna" i e si FERMA qui, finché non viene chiesto il prossimo
    }
}

var numeri = Pari(1000);         // non stampa NIENTE: il metodo non è ancora partito
int primo = numeri.First();      // stampa solo "(calcolo 0)": chiesto un elemento, calcolato uno
foreach (var n in numeri) { }    // ora calcola tutti e 501, ripartendo dall'inizio
```

- Un metodo con `yield return` non viene eseguito quando lo chiami: restituisce una sequenza "in attesa".
- Ogni volta che chi scorre chiede un elemento, il metodo riparte da dove si era fermato e arriva al prossimo `yield return`.
- **`yield break;`** termina la sequenza in anticipo.
- Se nessuno scorre la sequenza, il codice dentro il metodo non viene **mai** eseguito.

`Where` di LINQ, semplificato, è scritto proprio così:

```csharp
foreach (var elemento in sorgente)
{
    if (condizione(elemento))
    {
        yield return elemento;
    }
}
```

## Nell'Officina

[Estensioni/VeicoloEstensioni.cs](../Estensioni/VeicoloEstensioni.cs):

```csharp
// Metodi di estensione: classe static, metodi static, "this" sul primo parametro
public static class VeicoloEstensioni
{
    // --- Sul singolo veicolo ---

    public static bool EElettrico(this Veicolo v) => v.Alimentazione == Alimentazione.Elettrica;

    public static decimal Bollo(this Veicolo v) => CalcolatoreBollo.Calcola(v);

    // L'anno arriva da fuori (non DateTime.Now): stesso risultato oggi e fra dieci anni -> test stabili
    public static bool EStorico(this Veicolo v, int annoCorrente) => (annoCorrente - v.Anno) >= 30;

    // --- Sulle sequenze ---

    // Generico: da una List<Moto> escono Moto, non Veicolo.
    // yield return: ogni veicolo viene controllato solo quando qualcuno chiede il prossimo
    public static IEnumerable<T> SoloElettrici<T>(this IEnumerable<T> veicoli) where T : Veicolo
    {
        foreach (var veicolo in veicoli)
        {
            if (veicolo.EElettrico())
            {
                yield return veicolo;
            }
        }
    }

    public static decimal TotaleBollo(this IEnumerable<Veicolo> veicoli)
    {
        decimal totale = 0;
        foreach (var veicolo in veicoli)
        {
            totale += veicolo.Bollo();
        }

        return totale;
    }
}
```

Cosa notare:

- `EStorico` riceve l'anno corrente come parametro invece di leggere l'orologio (`DateTime.Now`): il risultato non dipende da quando lo esegui.
- `SoloElettrici<T>` è **generico**: chiamato su una `List<Moto>` restituisce `IEnumerable<Moto>`, quindi `Cilindrata` resta accessibile senza cast.
- `TotaleBollo` è usato anche in [Servizi/Accettazione.cs](../Servizi/Accettazione.cs): `return veicoli.TotaleBollo();`.

Sezione `MostraEstensioni` in [Program.cs](../Program.cs):

```csharp
foreach (var veicolo in veicoli)
{
    // Estensioni chiamate come metodi dell'oggetto, CON le parentesi
    Console.WriteLine($"  {veicolo.Targa,-5} elettrico: {veicolo.EElettrico(),-5}  bollo: {veicolo.Bollo(),4} €  storico: {veicolo.EStorico(2026)}");
}

// Le mie estensioni e quelle di LINQ sono la stessa cosa: si concatenano liberamente
var elettriciPerAnno = veicoli
    .SoloElettrici()           // mia
    .OrderBy(v => v.Anno)      // LINQ
    .Select(v => $"{v.Targa} ({v.Anno})");

// Pigrizia di yield return: il Select stampa ogni veicolo nel momento in cui viene CONTROLLATO
var elettrici = veicoli
    .Select(v => { Console.WriteLine($"  (controllo {v.Targa})"); return v; })
    .SoloElettrici();
Console.WriteLine("  Query scritta: nessun controllo è ancora partito");

var primo = elettrici.First();   // controlla A1, A2, M1, M2, AE1... e si ferma: ME1 non viene mai guardata
```

L'output dell'ultima parte mostra che scrivere la query non esegue niente, e che `First()` si ferma al primo elemento che soddisfa la condizione.

## Da ricordare

- Estensione: `static` in classe `static`, `this` sul primo parametro, serve il `using` del suo namespace.
- Si chiama come un metodo dell'oggetto, ma vede solo i membri pubblici.
- LINQ = metodi di estensione su `IEnumerable<T>`.
- `yield return`: il metodo consegna un elemento e si ferma; riparte quando ne viene chiesto un altro.
- Niente lettura della sequenza = niente esecuzione.

---

[← Passo 21](21-delegati-ed-eventi.md) · [Indice](README.md) · [Passo 23 →](23-cancellation-token.md)
