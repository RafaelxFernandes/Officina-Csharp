# Passo 9 — Validazione, proprietà complete ed eccezioni

[← Passo 8](08-static.md) · [Indice](README.md) · [Passo 10 →](10-generics.md)

**File dell'Officina:** [Veicoli/Veicolo.cs](../Veicoli/Veicolo.cs)

## In breve

- Un oggetto deve essere **sempre valido**: i controlli vanno fatti nel punto in cui i dati entrano.
- Una **proprietà completa** ha un campo e un `get`/`set` scritti a mano: nel `set`, la parola chiave **`value`** è il valore che stanno assegnando.
- **Guard clause**: i controlli si fanno **all'inizio** del metodo o del costruttore, prima di modificare qualsiasi cosa.
- Quando un dato non è valido si **lancia un'eccezione** con `throw`; chi chiama può **catturarla** con `try/catch`.

## Il concetto

### Proprietà completa con validazione

Una proprietà automatica (`{ get; set; }`) accetta qualsiasi valore. Per controllare cosa entra, si scrive la proprietà "per intero", con un campo dove salvare il valore:

```csharp
public class Termostato
{
    private int _temperatura;                 // il campo dove viene salvato il valore

    public int Temperatura
    {
        get => _temperatura;
        set
        {
            // value = il valore che stanno assegnando (es. termostato.Temperatura = 50 -> value vale 50)
            if (value < 5 || value > 30)
            {
                throw new ArgumentException($"Temperatura non valida: {value}");
            }
            _temperatura = value;
        }
    }
}
```

Nel `set` bisogna controllare **`value`**, non la proprietà stessa: `Temperatura` contiene ancora il valore **vecchio**, quello già accettato.

### Lanciare un'eccezione

`throw` interrompe immediatamente il metodo e "risale" verso chi l'ha chiamato, finché qualcuno non la cattura. Se nessuno la cattura, il programma termina con un errore.

Alcune eccezioni già pronte in .NET:

| Eccezione | Quando usarla |
|---|---|
| `ArgumentException` | un parametro ha un valore non valido |
| `ArgumentNullException` | un parametro è `null` ma non dovrebbe |
| `ArgumentOutOfRangeException` | un numero è fuori dall'intervallo permesso |
| `InvalidOperationException` | l'oggetto non è nello stato giusto per quell'operazione |

Le eccezioni personalizzate sono nel [Passo 14](14-eccezioni-personalizzate.md).

### Catturare un'eccezione: `try/catch`

```csharp
try
{
    termostato.Temperatura = 50;          // lancia ArgumentException
    Console.WriteLine("Non arrivo qui");  // saltata
}
catch (ArgumentException ex)
{
    Console.WriteLine($"Errore: {ex.Message}");   // "Errore: Temperatura non valida: 50"
}
// il programma continua da qui
```

Si cattura solo il tipo di eccezione che si sa gestire. Un `catch (Exception)` generico nasconderebbe anche errori di programmazione.

### Guard clause: prima i controlli, poi le modifiche

```csharp
public Prenotazione(string cliente, int posti)
{
    // 1. controlli: se qualcosa non va, esco SUBITO, senza aver toccato niente
    if (string.IsNullOrWhiteSpace(cliente))
    {
        throw new ArgumentException("Cliente obbligatorio");
    }

    // 2. solo ora modifico lo stato
    Cliente = cliente;
    Posti = posti;
    TotalePrenotazioni++;
}
```

Se il contatore `TotalePrenotazioni++` fosse **prima** del controllo, una prenotazione rifiutata verrebbe contata lo stesso. La regola: **nessun effetto prima di aver verificato che si può procedere.**

### Una regola, un posto solo

Se la stessa validazione è scritta in due punti (nel costruttore e nel `set`), prima o poi le due versioni diventano diverse. Meglio metterla in **un metodo** e chiamarlo da entrambi, oppure fare in modo che esista **un solo modo** di assegnare il valore.

## Nell'Officina

### Come si è evoluta `Targa`

La targa di un veicolo ha cambiato forma durante il corso, e i due passaggi mostrano due tecniche diverse:

1. **Proprietà completa con `set` validato** (questo passo): `Targa` aveva un campo `_targa` e il controllo nel `set`. Così anche `auto1.Targa = "X"` dopo la creazione veniva rifiutato.
2. **Proprietà immutabile con guard clause nel costruttore** (versione finale): la targa è l'**identità** del veicolo (viene usata da `Equals`, `HashSet` e come chiave del dizionario nei Passi 12 e 18) e non deve mai cambiare. Quindi `Targa` è diventata `{ get; }` e il controllo si fa una volta sola, nel costruttore.

Versione finale in [Veicoli/Veicolo.cs](../Veicoli/Veicolo.cs):

```csharp
public string Targa { get; }   // nessun set: non si può cambiare dopo la creazione

public Veicolo(string targa, string marca, int anno, Alimentazione alimentazione)
{
    // guard clause: prima il controllo...
    if (!TargaValida(targa))
    {
        throw new ArgumentException($"Targa non valida: '{targa}'");
    }

    // ...poi le assegnazioni e il contatore
    Targa = targa;
    Marca = marca;
    Anno = anno;
    Alimentazione = alimentazione;

    TotaleCreati++;
}

public static bool TargaValida(string targa)
{
    return !string.IsNullOrWhiteSpace(targa)   // gestisce anche null, "" e "   "
        && targa.Length >= 2;
}
```

Cosa notare:

- La regola di validazione sta **in un posto solo**, `TargaValida`. È `static` ([Passo 8](08-static.md)) perché si usa prima che il veicolo esista, e si può chiamare anche da fuori.
- `TotaleCreati++` è **dopo** il controllo: un veicolo rifiutato non viene contato.
- `string.IsNullOrWhiteSpace` controlla in un colpo solo `null`, stringa vuota e stringa di soli spazi.
- Il messaggio dell'eccezione contiene il valore sbagliato tra apici (`'X'`): così si vede anche una targa vuota o fatta di spazi.

La stessa tecnica (proprietà con validazione nell'assegnazione) torna nel [Passo 25](25-record-avanzati.md) con l'`init` del codice fiscale in `Proprietario`, e nel costruttore di `Garage` con la capienza ([Passo 14](14-eccezioni-personalizzate.md)).

## Da ricordare

- Valida dove i dati **entrano**: costruttore o `set`/`init`.
- Nel `set`, il nuovo valore è `value`; la proprietà contiene ancora quello vecchio.
- Guard clause: prima i controlli, poi le modifiche (contatori compresi).
- `throw` interrompe e risale; `try/catch (TipoSpecifico ex)` cattura solo ciò che sai gestire.
- Se un dato è l'identità di un oggetto, rendilo immutabile (`{ get; }`).

---

[← Passo 8](08-static.md) · [Indice](README.md) · [Passo 10 →](10-generics.md)
