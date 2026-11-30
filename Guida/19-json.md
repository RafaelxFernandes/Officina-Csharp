# Passo 19 — Salvare e caricare in JSON

[← Passo 18](18-dictionary.md) · [Indice](README.md) · [Passo 20 →](20-dependency-injection.md)

**File dell'Officina:** [Archivio/ArchivioVeicoli.cs](../Archivio/ArchivioVeicoli.cs), [Veicoli/Veicolo.cs](../Veicoli/Veicolo.cs) (attributi), [Program.cs](../Program.cs) (sezione `MostraArchivio`)

## In breve

- Gli oggetti esistono solo in memoria: quando il programma finisce, spariscono. Per ritrovarli bisogna **serializzarli** (oggetti → testo) e salvarli su file; per rileggerli si **deserializzano** (testo → oggetti).
- **JSON** è il formato di testo più usato; in .NET lo gestisce `System.Text.Json`.
- I file si leggono e scrivono con i metodi **async** di `File` ([Passo 15](15-async-await.md)).
- Per salvare una lista di una classe **astratta** con figlie diverse servono degli **attributi** che dicano quali figlie esistono.

## Il concetto

### Serializzare e deserializzare

```csharp
using System.Text.Json;

public record Contatto(string Nome, string Telefono);

List<Contatto> contatti = [new("Anna", "333 111"), new("Marco", "333 222")];

// oggetti -> testo
string json = JsonSerializer.Serialize(contatti);
// [{"Nome":"Anna","Telefono":"333 111"},{"Nome":"Marco","Telefono":"333 222"}]

// testo -> oggetti: il tipo lo devi indicare tu
List<Contatto> letti = JsonSerializer.Deserialize<List<Contatto>>(json) ?? [];
```

`Deserialize` restituisce `T?` (il file potrebbe contenere letteralmente `null`). `?? []` vuol dire "se è `null`, usa una lista vuota": l'operatore **`??`** restituisce il valore di destra quando quello di sinistra è `null`.

### Leggere e scrivere file

```csharp
await File.WriteAllTextAsync("rubrica.json", json);          // crea o sovrascrive
string testo = await File.ReadAllTextAsync("rubrica.json");  // se il file non esiste -> FileNotFoundException
bool esiste = File.Exists("rubrica.json");
```

Un percorso **relativo** (`"rubrica.json"`) è relativo alla cartella da cui lanci il programma. `Path.Combine(cartella, "file.json")` costruisce percorsi senza preoccuparsi delle barre.

### Opzioni

```csharp
private static readonly JsonSerializerOptions Opzioni = new()
{
    WriteIndented = true,                           // JSON "a capo", leggibile
    Converters = { new JsonStringEnumConverter() }  // enum come "Diesel" invece di 1
};

string json = JsonSerializer.Serialize(contatti, Opzioni);
var letti = JsonSerializer.Deserialize<List<Contatto>>(json, Opzioni);
```

- Le opzioni vanno passate **sia** quando salvi **sia** quando leggi: se salvi `"Diesel"` e rileggi senza il convertitore, la lettura fallisce.
- Crea le opzioni **una volta sola** (`static readonly`) e riusale: il serializzatore conserva al loro interno dei calcoli già fatti.

### Cosa viene salvato

- Tutte le proprietà **pubbliche**, comprese quelle calcolate (scritte, ma ignorate in lettura).
- **Non** i campi privati.
- **Non** le proprietà `static` (appartengono alla classe, non all'oggetto).

### Come vengono ricreati gli oggetti

Per le proprietà senza `set` (`{ get; }`), il serializzatore usa il **costruttore**: abbina ogni parametro alla proprietà con lo stesso nome, senza badare a maiuscole e minuscole (`targa` ↔ `Targa`). Funziona quindi solo se i nomi dei parametri corrispondono alle proprietà. Le proprietà con `set` o `init` vengono assegnate dopo il costruttore.

Siccome passa dal costruttore, anche la **validazione** viene eseguita: un JSON con una targa non valida lancia la stessa eccezione di `new Auto(...)`.

### Classi astratte e figlie: il polimorfismo

Se salvi una `List<Animale>` con dentro cani e gatti, in lettura il serializzatore non sa quale classe creare, e `Animale` (astratta) non si può istanziare. Si dichiarano le figlie con degli **attributi** sulla classe madre:

```csharp
[JsonPolymorphic(TypeDiscriminatorPropertyName = "$tipo")]
[JsonDerivedType(typeof(Cane), "cane")]
[JsonDerivedType(typeof(Gatto), "gatto")]
public abstract class Animale { ... }
```

Nel JSON ogni oggetto riceve un campo `"$tipo": "cane"`, e in lettura il serializzatore sa quale classe creare. Le righe tra `[ ]` si chiamano **attributi**: informazioni aggiuntive attaccate al codice, che altri strumenti leggono (anche `[Fact]` dei test è un attributo).

## Nell'Officina

Gli attributi su [Veicoli/Veicolo.cs](../Veicoli/Veicolo.cs), uno per ogni classe concreta:

```csharp
[JsonPolymorphic(TypeDiscriminatorPropertyName = "$tipo")]
[JsonDerivedType(typeof(Auto), "auto")]
[JsonDerivedType(typeof(Moto), "moto")]
[JsonDerivedType(typeof(AutoElettrica), "autoelettrica")]
[JsonDerivedType(typeof(MotoElettrica), "motoelettrica")]
public abstract class Veicolo : IEquatable<Veicolo>
```

[Archivio/ArchivioVeicoli.cs](../Archivio/ArchivioVeicoli.cs) (implementa l'interfaccia `IArchivioVeicoli` del [Passo 20](20-dependency-injection.md)):

```csharp
public class ArchivioVeicoli : IArchivioVeicoli
{
    public string Percorso { get; }

    private static readonly JsonSerializerOptions Opzioni = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public ArchivioVeicoli(string percorso)
    {
        Percorso = percorso;
    }

    public async Task SalvaAsync(IEnumerable<Veicolo> veicoli)
    {
        string json = JsonSerializer.Serialize(veicoli, Opzioni);
        await File.WriteAllTextAsync(Percorso, json);
    }

    public async Task<List<Veicolo>> CaricaAsync()
    {
        if (!File.Exists(Percorso)) return [];   // nessun file: archivio vuoto, non un errore

        string testo = await File.ReadAllTextAsync(Percorso);
        List<Veicolo> veicoli = JsonSerializer.Deserialize<List<Veicolo>>(testo, Opzioni) ?? [];
        return veicoli;
    }
}
```

Un pezzo del file prodotto:

```json
[
  {
    "$tipo": "autoelettrica",
    "LivelloBatteria": 30,
    "NumeroPorte": 6,
    "NumeroRuote": 4,
    "Targa": "AE1",
    "Marca": "Tesla",
    "Anno": 2030,
    "Alimentazione": "Elettrica",
    "Proprietario": null
  }
]
```

Cosa notare:

- `"$tipo"` è il primo campo: in lettura indica quale costruttore chiamare.
- La batteria è un campo privato (`_batteria`) e non viene salvata. Però `LivelloBatteria` è pubblica e corrisponde al parametro `livelloBatteria` del costruttore di `AutoElettrica`, quindi la batteria viene ricostruita con il livello giusto.
- `NumeroRuote` è calcolata: viene scritta ma ignorata in lettura.
- `Proprietario` ha `set`: viene assegnata dopo il costruttore ([Passo 25](25-record-avanzati.md)).

Nella sezione `MostraArchivio` di [Program.cs](../Program.cs), i veicoli vengono salvati, ricaricati e confrontati:

```csharp
var archivio = new ArchivioVeicoli("veicoli.json");
await archivio.SalvaAsync(veicoli);

List<Veicolo> caricati = await archivio.CaricaAsync();
foreach (var v in caricati)
{
    Console.WriteLine($"  {v.GetType().Name,-14} {v}");   // Auto, Moto, AutoElettrica... il tipo giusto
}

Console.WriteLine($"Equals:          {originale.Equals(caricato)}");            // True: stessa targa
Console.WriteLine($"ReferenceEquals: {ReferenceEquals(originale, caricato)}");  // False: oggetto nuovo
```

`GetType().Name` restituisce il nome della classe vera dell'oggetto. `ReferenceEquals(a, b)` controlla se due variabili puntano allo **stesso** oggetto, indipendentemente da come è ridefinito `Equals`.

## Da ricordare

- Serializzare = oggetti → testo; deserializzare = testo → oggetti (il tipo lo indichi tu).
- `File.WriteAllTextAsync` / `ReadAllTextAsync` / `Exists`.
- Opzioni `static readonly`, passate sia in scrittura sia in lettura.
- Proprietà senza `set` → ricreate dal costruttore, con i nomi dei parametri uguali alle proprietà.
- Gerarchie con classe astratta → `[JsonPolymorphic]` + un `[JsonDerivedType]` per ogni figlia concreta.

---

[← Passo 18](18-dictionary.md) · [Indice](README.md) · [Passo 20 →](20-dependency-injection.md)
