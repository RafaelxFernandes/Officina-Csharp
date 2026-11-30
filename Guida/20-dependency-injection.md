# Passo 20 — Interfacce e dependency injection

[← Passo 19](19-json.md) · [Indice](README.md) · [Passo 21 →](21-delegati-ed-eventi.md)

**File dell'Officina:** [Archivio/IArchivioVeicoli.cs](../Archivio/IArchivioVeicoli.cs), [Servizi/Accettazione.cs](../Servizi/Accettazione.cs), [Program.cs](../Program.cs) (sezione `MostraAccettazione`), [Officina.Tests/test/ArchivioInMemoria.cs](../Officina.Tests/test/ArchivioInMemoria.cs)

## In breve

- Le **dipendenze** di una classe sono gli oggetti di cui ha bisogno per lavorare (un archivio, un servizio di posta...).
- **Dependency injection**: la classe **non crea** le sue dipendenze, le **riceve dal costruttore**, e le riceve come **interfaccia**.
- Così si può sostituire una dipendenza senza toccare la classe: un archivio su file nel programma, uno **finto** in memoria nei test.
- Le classi concrete si scelgono e si creano in **un solo punto**, all'inizio del programma.

## Il concetto

### Il problema: una classe "incollata" alle sue dipendenze

```csharp
public class ServizioPrenotazioni
{
    private readonly InvioEmail _email = new();   // decide LEI come inviare i messaggi

    public async Task PrenotaAsync(string cliente)
    {
        // ...
        await _email.InviaAsync(cliente, "Prenotazione confermata");
    }
}
```

Problemi:

- per testare `PrenotaAsync` bisognerebbe mandare email vere;
- non si può verificare facilmente "è stato inviato esattamente un messaggio";
- per passare dagli SMS alle email bisogna modificare `ServizioPrenotazioni`, anche se la logica di prenotazione non è cambiata.

### La soluzione: un'interfaccia ricevuta dal costruttore

```csharp
public interface IInviaMessaggi
{
    Task InviaAsync(string destinatario, string testo);
}

public class ServizioPrenotazioni
{
    private readonly IInviaMessaggi _messaggi;

    public ServizioPrenotazioni(IInviaMessaggi messaggi)   // la dipendenza arriva da fuori
    {
        _messaggi = messaggi;
    }

    public async Task PrenotaAsync(string cliente)
    {
        // ...
        await _messaggi.InviaAsync(cliente, "Prenotazione confermata");
    }
}
```

`ServizioPrenotazioni` dice **di cosa ha bisogno** ("qualcosa che sappia inviare messaggi"), non **chi** glielo fornisce.

### Nel programma: l'implementazione vera

```csharp
var servizio = new ServizioPrenotazioni(new InvioEmail());
```

Il punto in cui si scelgono le implementazioni concrete (di solito l'inizio di `Program.cs`) si chiama **composition root**. È l'unico posto in cui compaiono i `new` delle classi concrete; tutto il resto lavora con le interfacce.

### Nei test: un'implementazione finta

```csharp
public class InvioFinto : IInviaMessaggi
{
    public List<string> Inviati { get; } = [];

    public Task InviaAsync(string destinatario, string testo)
    {
        Inviati.Add($"{destinatario}: {testo}");
        return Task.CompletedTask;   // nessuna attesa vera: restituisco un Task "già finito"
    }
}
```

Il test crea `new ServizioPrenotazioni(new InvioFinto())`, chiama `PrenotaAsync` e controlla `Inviati.Count`. Nessuna email, nessun file, test velocissimo.

### `Task.CompletedTask` e `Task.FromResult`

Se un metodo deve restituire un `Task` ma non ha niente da aspettare, non serve `async`:

- `return Task.CompletedTask;` al posto di un `Task` vuoto;
- `return Task.FromResult(42);` al posto di un `Task<int>` con valore 42.

### Il finto deve comportarsi come il vero

Un oggetto finto è utile solo se si comporta come quello vero nelle cose che contano. Esempio: un archivio su file restituisce a ogni lettura **oggetti nuovi**, appena letti dal file. Se il finto restituisse sempre **la stessa lista interna**, chi la riceve potrebbe modificarla senza chiamare "salva", e l'archivio finto cambierebbe lo stesso. Un test potrebbe passare anche se il codice dimentica di salvare.

### Nelle applicazioni più grandi

Nei progetti più grandi un **contenitore di dependency injection** fa questi collegamenti in automatico: si registra "quando qualcuno chiede `IInviaMessaggi`, dagli un `InvioEmail`" e il contenitore crea gli oggetti con le loro dipendenze. Il principio è identico a quello fatto a mano.

## Nell'Officina

L'interfaccia [Archivio/IArchivioVeicoli.cs](../Archivio/IArchivioVeicoli.cs):

```csharp
public interface IArchivioVeicoli
{
    Task SalvaAsync(IEnumerable<Veicolo> veicoli);
    Task<List<Veicolo>> CaricaAsync();
}
```

`Percorso` non è nell'interfaccia: un archivio in memoria non ha un percorso. È un dettaglio dell'implementazione su file ([Passo 19](19-json.md)), non una cosa che ogni archivio sa fare.

[Servizi/Accettazione.cs](../Servizi/Accettazione.cs) riceve l'archivio dal costruttore e non sa dove finiscono i veicoli:

```csharp
public class Accettazione
{
    private readonly IArchivioVeicoli _archivioVeicoli;

    public Accettazione(IArchivioVeicoli archivioVeicoli)
    {
        _archivioVeicoli = archivioVeicoli;
    }

    // true = registrato e salvato; false = targa già presente, archivio NON toccato
    public async Task<bool> RegistraAsync(Veicolo veicolo)
    {
        List<Veicolo> veicoli = await _archivioVeicoli.CaricaAsync();

        if (veicoli.Contains(veicolo))   // usa Equals di Veicolo: confronta la targa
        {
            return false;
        }

        veicoli.Add(veicolo);
        await _archivioVeicoli.SalvaAsync(veicoli);
        return true;
    }

    public async Task<decimal> TotaleBolloAsync()
    {
        List<Veicolo> veicoli = await _archivioVeicoli.CaricaAsync();
        return veicoli.TotaleBollo();   // metodo di estensione, Passo 22
    }
}
```

Il composition root, in [Program.cs](../Program.cs), sezione `MostraAccettazione`:

```csharp
// L'UNICO punto in cui compare la classe concreta: qui scelgo "su file"
IArchivioVeicoli archivio = new ArchivioVeicoli("accettazione.json");
var accettazione = new Accettazione(archivio);

foreach (var v in veicoli)
{
    bool registrato = await accettazione.RegistraAsync(v);
    Console.WriteLine($"  {v.Targa,-5} {(registrato ? "registrato" : "già presente")}");
}
```

Lanciando il programma **due volte**, la seconda volta tutti i veicoli risultano "già presente": il file `accettazione.json` esiste ancora e contiene i veicoli della volta prima. È la prova che i dati sopravvivono alla chiusura del programma. Per ripartire da zero basta cancellare il file.

L'archivio finto dei test, [ArchivioInMemoria.cs](../Officina.Tests/test/ArchivioInMemoria.cs):

```csharp
public class ArchivioInMemoria : IArchivioVeicoli
{
    private List<Veicolo> _veicoli;

    public int NumeroSalvataggi { get; private set; }   // per verificare SE è stato salvato
    public IReadOnlyList<Veicolo> Contenuto => _veicoli;

    public ArchivioInMemoria(IEnumerable<Veicolo>? iniziali = null)   // parametro opzionale
    {
        _veicoli = [.. iniziali ?? []];
    }

    public Task<List<Veicolo>> CaricaAsync()
    {
        return Task.FromResult<List<Veicolo>>([.. _veicoli]);   // una COPIA, come l'archivio vero
    }

    public Task SalvaAsync(IEnumerable<Veicolo> veicoli)
    {
        _veicoli = [.. veicoli];
        NumeroSalvataggi++;
        return Task.CompletedTask;
    }
}
```

- `[.. sequenza]` crea una **lista nuova** con gli elementi della sequenza (l'operatore `..` "spande" gli elementi).
- `= null` rende il parametro **opzionale**: `new ArchivioInMemoria()` parte vuoto.
- `NumeroSalvataggi` permette di verificare una cosa difficile da controllare con un file: che una targa duplicata **non** provochi un salvataggio.

## Da ricordare

- Le dipendenze si **ricevono** dal costruttore, come **interfaccia**; non si creano dentro la classe.
- Le classi concrete si scelgono in un solo punto (composition root).
- Nell'interfaccia va solo ciò che **ogni** implementazione sa fare.
- Oggetti finti per i test: `Task.CompletedTask`, `Task.FromResult(...)`; devono comportarsi come i veri (copie!).
- Vantaggio: cambiare il "come" (file, database, memoria) senza toccare la logica.

---

[← Passo 19](19-json.md) · [Indice](README.md) · [Passo 21 →](21-delegati-ed-eventi.md)
