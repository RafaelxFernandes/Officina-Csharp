# Passo 17 — Namespace e organizzazione del codice

[← Passo 16](16-test-xunit.md) · [Indice](README.md) · [Passo 18 →](18-dictionary.md)

**File dell'Officina:** tutte le cartelle del progetto; [Program.cs](../Program.cs); [Officina.csproj](../Officina.csproj)

## In breve

- Un **namespace** è un "cognome" per le classi: `Officina.Veicoli.Auto` e un'eventuale `Noleggio.Auto` non si confondono.
- Si dichiara in cima al file con **`namespace Nome;`** (forma "file-scoped": vale per tutto il file).
- Per usare una classe di un altro namespace si scrive **`using Nome;`** in cima al file.
- Per convenzione **cartelle e namespace coincidono**: il file `Veicoli/Auto.cs` sta nel namespace `Officina.Veicoli`.

## Il concetto

### Dichiarare un namespace

```csharp
namespace Negozio.Prodotti;    // tutto il file appartiene a questo namespace

public class Prodotto { ... }
public class Categoria { ... }
```

Il nome completo della classe diventa `Negozio.Prodotti.Prodotto`. Esiste anche la forma con le graffe (`namespace Negozio.Prodotti { ... }`), che però aggiunge un livello di indentazione a tutto il file: la forma con il punto e virgola è quella moderna.

### Usare un altro namespace: `using`

```csharp
using Negozio.Prodotti;        // da qui in poi posso scrivere solo "Prodotto"

namespace Negozio.Ordini;

public class Ordine
{
    public List<Prodotto> Righe { get; } = [];
}
```

Senza `using` bisognerebbe scrivere ogni volta il nome completo `Negozio.Prodotti.Prodotto`. Se una classe "non esiste" (errore *CS0246*) ma sei sicuro di averla scritta, quasi sempre manca un `using`.

Le classi nello **stesso namespace** si vedono senza `using`.

### `using` impliciti e `global using`

In [Officina.csproj](../Officina.csproj) c'è `<ImplicitUsings>enable</ImplicitUsings>`: il compilatore aggiunge da solo i `using` più comuni (`System`, `System.Collections.Generic`, `System.Linq`, `System.IO`, `System.Threading.Tasks`...). È per questo che `List`, `Console`, `File` e i metodi LINQ funzionano senza scrivere niente.

Un `using` valido in **tutti** i file del progetto si scrive con `global`:

```csharp
global using Negozio.Prodotti;   // in un file qualsiasi, vale per tutto il progetto
```

oppure nel `.csproj`:

```xml
<ItemGroup>
  <Using Include="Xunit" />
</ItemGroup>
```

### Organizzare per argomento

Le cartelle (e quindi i namespace) si organizzano per **argomento**, non per tipo tecnico. Una cartella `Classi/` o `Interfacce/` dice *cosa sono* i file; una cartella `Ricarica/` dice *di cosa si occupano*, ed è molto più utile quando cerchi qualcosa.

### Il file principale

`Program.cs` contiene **istruzioni di primo livello** (codice scritto direttamente, senza una classe `Main`). Queste istruzioni stanno sempre nel **namespace globale**: `Program.cs` non dichiara un namespace, usa solo i `using`. E un solo file per progetto può contenerle (errore *CS8803* se ci sono istruzioni di primo livello in un altro file).

## Nell'Officina

Le cartelle e i namespace del progetto:

| Cartella | Namespace | Contenuto |
|---|---|---|
| `Veicoli/` | `Officina.Veicoli` | `Veicolo`, `Auto`, `Moto`, elettriche, `Alimentazione`, `Proprietario` |
| `Ricarica/` | `Officina.Ricarica` | `IRicaricabile`, `Batteria`, `StazioneRicarica` |
| `Parcheggio/` | `Officina.Parcheggio` | `Garage<T>`, eccezioni del garage |
| `Bollo/` | `Officina.Bollo` | `CalcolatoreBollo` |
| `Archivio/` | `Officina.Archivio` | `IArchivioVeicoli`, `ArchivioVeicoli` |
| `Servizi/` | `Officina.Servizi` | `Accettazione` |
| `Estensioni/` | `Officina.Estensioni` | `VeicoloEstensioni` |
| `Officina.Tests/test/` | `Officina.Tests` | tutti i test |

Un file tipico, [Parcheggio/Garage.cs](../Parcheggio/Garage.cs):

```csharp
using Officina.Veicoli;          // Garage usa Veicolo, che sta in un altro namespace

namespace Officina.Parcheggio;   // namespace del file = cartella

public class Garage<T> where T : Veicolo
{
    // ...
}
```

[Program.cs](../Program.cs) non dichiara un namespace e importa tutto quello che usa:

```csharp
using Officina.Archivio;
using Officina.Bollo;
using Officina.Estensioni;
using Officina.Parcheggio;
using Officina.Ricarica;
using Officina.Servizi;
using Officina.Veicoli;

var auto1 = new Auto("A1", "Tuc Tuc", 2025, 2, Alimentazione.Benzina);
// ...
```

I `using` dicono anche quali parti del progetto **dipendono** da quali altre. Per esempio `Ricarica/` non ha `using Officina.Veicoli`: la stazione di ricarica funziona con qualsiasi `IRicaricabile`, non solo con i veicoli ([Passo 24](24-sequenze-asincrone.md)).

Nel progetto di test, `Xunit` è un using globale definito nel `.csproj`, e ogni file aggiunge i namespace del programma che gli servono:

```csharp
using Officina.Parcheggio;
using Officina.Veicoli;

namespace Officina.Tests;

public class GarageTests { ... }
```

## Da ricordare

- `namespace Nome;` in cima al file; `using Nome;` per usare classi di altri namespace.
- Cartella = namespace, organizzati per argomento.
- `ImplicitUsings` aggiunge da solo i `using` più comuni; `global using` (o `<Using>` nel `.csproj`) vale per tutto il progetto.
- `Program.cs` sta nel namespace globale ed è l'unico file con istruzioni di primo livello.
- Errore "tipo non trovato" (CS0246): controlla prima i `using`.

---

[← Passo 16](16-test-xunit.md) · [Indice](README.md) · [Passo 18 →](18-dictionary.md)
