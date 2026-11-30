# Passo 21 — Delegati, `Func`/`Action` ed eventi

[← Passo 20](20-dependency-injection.md) · [Indice](README.md) · [Passo 22 →](22-estensioni-e-yield.md)

**File dell'Officina:** [Parcheggio/Garage.cs](../Parcheggio/Garage.cs) (`Cerca` ed eventi), [Program.cs](../Program.cs) (sezione `MostraEventi`)

## In breve

- Un **delegato** è un tipo che contiene una **funzione**: le funzioni si possono passare come valori, come numeri e stringhe.
- I delegati più usati sono già pronti: **`Func<...>`** (restituisce un valore) e **`Action<...>`** (non restituisce niente).
- Le **lambda** di LINQ ([Passo 11](11-linq.md)) sono proprio funzioni passate come delegati.
- Un **evento** (`event`) permette a una classe di **avvisare** chi è interessato quando succede qualcosa, senza sapere chi sta ascoltando.

## Il concetto

### `Func` e `Action`

```csharp
// Func<...>: restituisce qualcosa. L'ULTIMO tipo è quello restituito
Func<int, int> doppio = x => x * 2;             // prende int, restituisce int
Func<string, bool> eLungo = s => s.Length > 5;  // prende string, restituisce bool

// Action<...>: non restituisce niente (void)
Action<string> saluta = nome => Console.WriteLine($"Ciao {nome}");

int risultato = doppio(21);   // 42: si chiama come un metodo normale
saluta("Anna");
```

`Where` di LINQ ha questa firma: `Where(Func<T, bool> condizione)`. Vuol dire "dammi una funzione che, per ogni elemento, mi dica sì o no".

### Metodi come valori

Al posto di una lambda si può passare un metodo esistente, scrivendone il nome **senza parentesi**:

```csharp
prodotti.Sum(p => Calcolatore.Iva(p));   // lambda che si limita a chiamare Iva
prodotti.Sum(Calcolatore.Iva);           // passo direttamente il metodo
```

Attenzione a dimenticare le parentesi quando si vuole **chiamare** il metodo: `$"{oggetto.Metodo}"` non chiama il metodo, lo trasforma in un delegato e stampa il nome del suo tipo (`System.Func'1[System.Boolean]`).

### Closure: la lambda ricorda le variabili intorno

```csharp
int contatore = 0;
Action incrementa = () => contatore++;   // usa una variabile esterna
incrementa();
incrementa();
Console.WriteLine(contatore);            // 2: ha modificato proprio quella variabile
```

`()` indica una lambda senza parametri. Una lambda con più istruzioni si scrive tra graffe: `(a, b) => { x = a; y = b; }`.

### Eventi

Un evento è una "lista di iscritti" che la classe avvisa al momento giusto:

```csharp
public class Forno
{
    public event Action<string>? CotturaFinita;   // "?" = finché nessuno si iscrive, vale null

    public void Cuoci(string piatto)
    {
        // ... cottura ...
        CotturaFinita?.Invoke(piatto);   // avvisa tutti gli iscritti; se non c'è nessuno, non fa niente
    }
}
```

```csharp
var forno = new Forno();
forno.CotturaFinita += piatto => Console.WriteLine($"{piatto} pronto!");   // += iscrive
forno.CotturaFinita += piatto => Console.WriteLine("Driiin");              // anche più di uno
forno.Cuoci("Lasagna");   // stampa entrambe le righe
```

- **`?.Invoke(...)`**: se nessuno è iscritto l'evento vale `null`, e `?.` evita la `NullReferenceException`. L'operatore **`?.`** vuol dire "chiama solo se non è `null`".
- **`+=`** iscrive, **`-=`** disiscrive.

### Perché la parola `event`

Senza `event` sarebbe una normale proprietà di tipo delegato, e chiunque da fuori potrebbe scrivere `forno.CotturaFinita = null` (cancellando tutti gli iscritti) o lanciare l'evento al posto del forno. Con `event`, da fuori si può **solo** fare `+=` e `-=` (errore *CS0070* altrimenti). Lanciare l'evento resta compito della classe.

### Disiscriversi: serve la stessa funzione

```csharp
forno.CotturaFinita += p => Console.WriteLine(p);
forno.CotturaFinita -= p => Console.WriteLine(p);   // ❌ un'altra lambda: non trova niente da togliere

Action<string> stampa = p => Console.WriteLine(p);
forno.CotturaFinita += stampa;
forno.CotturaFinita -= stampa;                      // ✅ stessa variabile, stesso oggetto
```

Due lambda scritte in modo identico sono **due oggetti diversi**. Per poter togliere un'iscrizione, la funzione va salvata in una variabile.

## Nell'Officina

[Parcheggio/Garage.cs](../Parcheggio/Garage.cs) ha un metodo che riceve una `Func` e tre eventi:

```csharp
public IEnumerable<T> Cerca(Func<T, bool> condizione) => Veicoli.Where(condizione);

public event Action<T>? VeicoloEntrato;
public event Action<T, string>? VeicoloRifiutato;   // secondo parametro: il motivo
public event Action<T>? VeicoloUscito;
```

Gli eventi vengono lanciati nei punti giusti:

```csharp
public void Aggiungi(T veicolo)
{
    var errore = Verifica(veicolo);
    if (errore is not null)
    {
        VeicoloRifiutato?.Invoke(veicolo, errore.Message);   // prima di lanciare l'eccezione
        throw errore;
    }

    Inserisci(veicolo);
}

private void Inserisci(T veicolo)            // usato sia da Aggiungi sia da TryAggiungi
{
    _veicoli.Add(veicolo.Targa, veicolo);
    VeicoloEntrato?.Invoke(veicolo);
}

public bool Rimuovi(string targa)
{
    if (_veicoli.Remove(targa, out var veicolo))
    {
        VeicoloUscito?.Invoke(veicolo);      // solo se il veicolo c'era davvero
        return true;
    }

    return false;
}
```

Il garage non sa chi sta ascoltando: potrebbe essere una stampa in console, un registro su file, un contatore. Aggiungere un nuovo "ascoltatore" non richiede di modificare `Garage`.

Sezione `MostraEventi` in [Program.cs](../Program.cs):

```csharp
var garagePiccolo = new Garage<Moto>(2);
garagePiccolo.VeicoloEntrato += v => Console.WriteLine($"Entrata: {v.Targa}");
garagePiccolo.VeicoloRifiutato += (v, motivo) => Console.WriteLine($"Rifiutata: {v.Targa} - {motivo}");
garagePiccolo.VeicoloUscito += v => Console.WriteLine($"Uscita: {v.Targa}");

// Closure: la lambda modifica la variabile "rifiutati" che sta FUORI da lei
int rifiutati = 0;
garagePiccolo.VeicoloRifiutato += (v, motivo) => rifiutati++;   // due parametri, anche se non li uso

// ... aggiunte e rimozioni ...

// Cerca riceve una Func<Moto, bool>: la condizione la decide chi chiama
StampaTutti(garagePiccolo.Cerca(v => v.Anno > 2020));
```

E la prova del `-=`, con l'output ottenuto:

```csharp
garageProva.VeicoloEntrato += v => Console.WriteLine($"  [lambda]    entrata {v.Targa}");
garageProva.VeicoloEntrato -= v => Console.WriteLine($"  [lambda]    entrata {v.Targa}");   // non toglie niente

Action<Moto> stampaEntrata = v => Console.WriteLine($"  [variabile] entrata {v.Targa}");
garageProva.VeicoloEntrato += stampaEntrata;
// P1 entra: stampano [lambda] e [variabile]

garageProva.VeicoloEntrato -= stampaEntrata;
// P2 entra: stampa solo [lambda]

// garageProva.VeicoloEntrato = null;   // ❌ CS0070: da fuori solo += e -=
```

`Cerca` restituisce il risultato di `Where`, che è pigro ([Passo 11](11-linq.md)): se nessuno legge il risultato, il filtro non viene nemmeno eseguito.

## Da ricordare

- Delegato = tipo che contiene una funzione. `Func<..., TRisultato>` restituisce, `Action<...>` no.
- Si può passare un metodo per nome (senza parentesi) al posto di una lambda.
- Closure: la lambda usa e modifica le variabili esterne.
- `event` + `?.Invoke(...)`: avvisa gli iscritti, senza errori se non ce ne sono.
- Da fuori solo `+=` e `-=`; per disiscriversi serve la stessa istanza (salvata in una variabile).

---

[← Passo 20](20-dependency-injection.md) · [Indice](README.md) · [Passo 22 →](22-estensioni-e-yield.md)
