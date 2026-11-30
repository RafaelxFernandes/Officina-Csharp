# Passo 25 — Record avanzati, `IEquatable<T>` e `IComparable<T>`

[← Passo 24](24-sequenze-asincrone.md) · [Indice](README.md) · [Passo 26 →](26-covarianza.md)

**File dell'Officina:** [Veicoli/Proprietario.cs](../Veicoli/Proprietario.cs), [Veicoli/Veicolo.cs](../Veicoli/Veicolo.cs), [Program.cs](../Program.cs) (sezione `MostraProprietari`)

## In breve

- Un record si può scrivere con **proprietà** invece che con i parametri tra parentesi: i valori si assegnano per nome, tra graffe.
- **`init`**: la proprietà si può assegnare **solo alla creazione** (o con `with`), poi l'oggetto è immutabile.
- **`required`**: la proprietà **deve** essere assegnata alla creazione, altrimenti il programma non compila.
- **`IEquatable<T>`** offre un `Equals` tipizzato (i record lo generano da soli); **`IComparable<T>`** dice in che ordine mettere gli oggetti (va scritto a mano).

## Il concetto

### Dal record posizionale al record con proprietà

Il record **posizionale** del [Passo 12](12-uguaglianza-record-struct.md):

```csharp
public record Proprietario(string Nome, string CodiceFiscale);
```

è comodo, ma i valori vanno passati **in ordine** (scambiarli compila lo stesso) e non c'è un posto naturale dove validarli.

L'alternativa, con un libro come esempio:

```csharp
public record Libro
{
    public required string Titolo { get; init; }   // required: DEVE essere impostata alla creazione
    public required string Autore { get; init; }
    public int? Anno { get; init; }                // facoltativa (int? = numero oppure null)

    private readonly string _isbn = "";
    public required string Isbn
    {
        get => _isbn;
        init => _isbn = value.Length == 13         // la validazione sta nell'init
            ? value
            : throw new ArgumentException($"ISBN non valido: '{value}'");
    }
}
```

```csharp
var libro = new Libro { Titolo = "Il nome della rosa", Autore = "Eco", Isbn = "9788845292613" };

// var x = new Libro { Titolo = "Senza autore" };   ❌ CS9035: manca la proprietà required 'Autore'
// libro.Titolo = "Altro";                          ❌ CS8852: init si può usare solo alla creazione

var copia = libro with { Anno = 1980 };             // copia con un valore cambiato
// var rotta = libro with { Isbn = "123" };         // ArgumentException: anche "with" passa dall'init
```

- La sintassi `new Tipo { Proprieta = valore, ... }` si chiama **inizializzatore di oggetto**: i nomi sono espliciti, l'ordine non conta.
- **`init`** funziona come `set`, ma solo durante la creazione.
- **`required`** fa controllare al compilatore che niente venga dimenticato.
- **`with` passa dagli `init`**: la validazione vale anche per le copie.
- Un `init` con corpo ha bisogno di un **campo** dove salvare il valore, come un `set` con validazione ([Passo 9](09-validazione-ed-eccezioni.md)).

### `IEquatable<T>`: `Equals` tipizzato

`object.Equals(object?)` riceve qualsiasi cosa, quindi deve prima controllare il tipo. `IEquatable<T>` aggiunge `Equals(T? altro)`, che riceve già il tipo giusto. `HashSet`, `Dictionary`, `List.Contains` e `GroupBy` usano la versione tipizzata quando esiste.

- I **record** implementano `IEquatable<T>` da soli.
- In una **classe** lo si implementa a mano, e `Equals(object?)` delega alla versione tipizzata, così la regola sta in un posto solo.

**Attenzione con le liste dentro i record:** l'uguaglianza confronta campo per campo, ma una `List` viene confrontata per **riferimento**. Due record con due liste diverse che contengono gli stessi elementi sono **diversi**.

### `IComparable<T>`: l'ordine naturale

`Order()`, `OrderBy(x => x)`, `List.Sort()` e `SortedSet` devono sapere quale elemento viene **prima**. Lo chiedono all'oggetto con `CompareTo`, che restituisce:

- un numero **negativo** se questo oggetto viene prima dell'altro;
- **0** se sono alla pari;
- un numero **positivo** se viene dopo.

```csharp
public record Libro : IComparable<Libro>
{
    public int CompareTo(Libro? altro)
    {
        if (altro is null) return 1;   // convenzione: null viene prima di tutto

        int perAutore = string.Compare(Autore, altro.Autore, StringComparison.OrdinalIgnoreCase);
        return perAutore != 0
            ? perAutore
            : string.Compare(Titolo, altro.Titolo, StringComparison.OrdinalIgnoreCase);   // a parità di autore
    }
}

var ordinati = libri.Order();   // usa CompareTo: niente lambda
```

I record **non** implementano `IComparable` da soli: l'uguaglianza ha un significato ovvio, l'ordine no, e lo decidi tu. Senza `IComparable`, `Order()` compila ma a runtime lancia `InvalidOperationException` ("Failed to compare two elements").

## Nell'Officina

[Veicoli/Proprietario.cs](../Veicoli/Proprietario.cs):

```csharp
public record Proprietario : IComparable<Proprietario>
{
    public required string Nome { get; init; }
    public required string Cognome { get; init; }
    public string? Telefono { get; init; }   // facoltativo: niente required

    // Proprietà con init "a mano": serve un campo dove salvare il valore validato
    private readonly string _codiceFiscale = "";

    public required string CodiceFiscale
    {
        get => _codiceFiscale;
        init => _codiceFiscale = CodiceFiscaleValido(value)
            ? value.ToUpperInvariant()   // "rssmra..." e "RSSMRA..." diventano lo stesso valore
            : throw new ArgumentException($"Codice fiscale non valido: '{value}'");
    }

    // 16 caratteri, solo lettere e cifre
    public static bool CodiceFiscaleValido(string codice) =>
        codice is { Length: 16 } && codice.All(char.IsLetterOrDigit);

    // < 0: io vengo prima; 0: pari; > 0: io vengo dopo
    public int CompareTo(Proprietario? altro)
    {
        if (altro is null) return 1;

        int perCognome = string.Compare(Cognome, altro.Cognome, StringComparison.OrdinalIgnoreCase);
        return perCognome != 0
            ? perCognome
            : string.Compare(Nome, altro.Nome, StringComparison.OrdinalIgnoreCase);
    }
}
```

Cosa notare:

- `ToUpperInvariant()` salva sempre in maiuscolo; "Invariant" vuol dire che il risultato non dipende dalla lingua del computer.
- `codice is { Length: 16 }` è un pattern di proprietà ([Passo 13](13-enum-e-pattern-matching.md)): controlla insieme che non sia `null` e che abbia 16 caratteri.
- `codice.All(char.IsLetterOrDigit)` passa un metodo come funzione ([Passo 21](21-delegati-ed-eventi.md)).
- La regola di validazione sta in un metodo `static` a parte, come `TargaValida` in `Veicolo`.

In [Veicoli/Veicolo.cs](../Veicoli/Veicolo.cs), `Veicolo` implementa `IEquatable<Veicolo>` e ha un proprietario modificabile:

```csharp
public abstract class Veicolo : IEquatable<Veicolo>
{
    // set (non init): un veicolo può cambiare proprietario. Stesso nome del tipo: C# lo permette
    public Proprietario? Proprietario { get; set; }

    // IEquatable<Veicolo>: la versione TIPIZZATA
    public bool Equals(Veicolo? altro)
    {
        return altro is not null && Targa == altro.Targa;
    }

    // La versione per object delega a quella tipizzata: la regola sta in un posto solo
    public override bool Equals(object? obj)
    {
        return Equals(obj as Veicolo);   // "as": converte se può, altrimenti null
    }
}
```

Sezione `MostraProprietari` in [Program.cs](../Program.cs), con l'output ottenuto:

```csharp
var rossi = new Proprietario { Nome = "Mario", Cognome = "Rossi", CodiceFiscale = "RSSMRA80A01H501U", Telefono = "333 111 2222" };
// ...
var rossiBis = new Proprietario { Nome = "Mario", Cognome = "Rossi", CodiceFiscale = "rssmra80a01h501u", Telefono = "333 111 2222" };

Console.WriteLine(rossi == rossiBis);                  // True: l'init ha messo il codice in maiuscolo
Console.WriteLine(ReferenceEquals(rossi, rossiBis));   // False: oggetti diversi

// Zip: abbina gli elementi di due sequenze a coppie (1° con 1°, 2° con 2°, ...)
Proprietario[] assegnazioni = [rossi, bianchi, rossiBis, verdi, bianchi, rossi];
foreach (var (veicolo, proprietario) in veicoli.Zip(assegnazioni))
{
    veicolo.Proprietario = proprietario;
}

// GroupBy usa l'uguaglianza del record; OrderBy(g => g.Key) usa CompareTo
var perProprietario = veicoli
    .GroupBy(v => v.Proprietario)
    .OrderBy(g => g.Key);
//   Bianchi Laura   A2, AE1
//   Rossi Mario     A1, M1, ME1     <- M1 ha rossiBis, ma finisce nel gruppo di Rossi
//   Verdi Giulia    M2

var rossiNuovoTelefono = rossi with { Telefono = "347 999 0000" };   // copia; rossi non cambia

try
{
    _ = new Proprietario { Nome = "Anna", Cognome = "Neri", CodiceFiscale = "ABC123" };
}
catch (ArgumentException ex)
{
    Console.WriteLine(ex.Message);   // Codice fiscale non valido: 'ABC123'
}
```

`_ = ...` scarta il risultato: l'oggetto viene creato (e quindi validato), ma non serve conservarlo.

Il proprietario viene anche salvato e ricaricato correttamente dal JSON ([Passo 19](19-json.md)): `System.Text.Json` sa ricreare record con proprietà `required` e `init`.

## Da ricordare

- Record con proprietà: `new Tipo { Nome = ..., ... }`; nomi espliciti, ordine libero.
- `init` = solo alla creazione o con `with`; `required` = obbligatoria, controllata dal compilatore.
- Validazione nell'`init`: vale anche per `with`.
- `IEquatable<T>`: `Equals` tipizzato, generato dai record; nelle classi `Equals(object?)` delega a quello.
- `IComparable<T>`: `CompareTo` negativo / 0 / positivo; va scritto a mano, abilita `Order()` e `OrderBy(x => x)`.

---

[← Passo 24](24-sequenze-asincrone.md) · [Indice](README.md) · [Passo 26 →](26-covarianza.md)
