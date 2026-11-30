# Passo 16 — Test automatici con xUnit

[← Passo 15](15-async-await.md) · [Indice](README.md) · [Passo 17 →](17-namespace.md)

**File dell'Officina:** [Officina.Tests/](../Officina.Tests/), [Officina.Tests/Officina.Tests.csproj](../Officina.Tests/Officina.Tests.csproj), [Officina.csproj](../Officina.csproj)

## In breve

- Un **test automatico** è un metodo che esegue un pezzo di codice e **verifica** che il risultato sia quello atteso. Se non lo è, il test fallisce e dice perché.
- I test stanno in un **progetto separato** che fa riferimento al progetto principale.
- **xUnit** è la libreria di test: `[Fact]` per un test singolo, `[Theory]` + `[InlineData]` per lo stesso test con dati diversi, `Assert.*` per le verifiche.
- Si eseguono tutti con **`dotnet test Officina.Tests`**.

## Il concetto

### Perché i test

Controllare a mano l'output di `dotnet run` funziona finché il programma è piccolo. Quando cresce, ogni modifica rischia di rompere qualcosa in un'altra parte. I test automatici ricontrollano **tutto** in pochi secondi, ogni volta che vuoi.

Servono soprattutto quando **modifichi codice che funziona già** (refactoring): se i test passavano prima e passano dopo, il comportamento non è cambiato. Nel corso è successo, per esempio, quando il `Garage` è passato da una lista a un dizionario ([Passo 18](18-dictionary.md)).

### Il progetto di test

```
Officina/
├── Officina.csproj              il programma
└── Officina.Tests/
    ├── Officina.Tests.csproj    progetto di test: riferisce ..\Officina.csproj
    └── test/
        ├── VeicoloTests.cs
        ├── GarageTests.cs
        └── ...
```

Il progetto di test contiene i pacchetti di xUnit e un **riferimento** al progetto principale ([Officina.Tests/Officina.Tests.csproj](../Officina.Tests/Officina.Tests.csproj)):

```xml
<ItemGroup>
  <PackageReference Include="xunit" Version="2.9.3" />
  <PackageReference Include="xunit.runner.visualstudio" Version="3.1.4" />
  <PackageReference Include="Microsoft.NET.Test.Sdk" Version="17.14.1" />
</ItemGroup>

<ItemGroup>
  <Using Include="Xunit" />                     <!-- using Xunit; in tutti i file di test -->
</ItemGroup>

<ItemGroup>
  <ProjectReference Include="..\Officina.csproj" />
</ItemGroup>
```

Siccome la cartella dei test sta **dentro** quella del programma, il progetto principale proverebbe a compilare anche i file dei test (e fallirebbe, perché non conosce xUnit). Per questo [Officina.csproj](../Officina.csproj) li esclude:

```xml
<ItemGroup>
  <Compile Remove="Officina.Tests\**" />
  <None Remove="Officina.Tests\**" />
</ItemGroup>
```

### Struttura di un test: Arrange, Act, Assert

```csharp
public class CalcolatriceTests
{
    [Fact]                                           // questo metodo è un test
    public void Somma_DueNumeriPositivi_RestituisceLaSomma()
    {
        // Arrange: preparo
        var calcolatrice = new Calcolatrice();

        // Act: eseguo l'operazione da verificare
        int risultato = calcolatrice.Somma(2, 3);

        // Assert: verifico
        Assert.Equal(5, risultato);                  // prima il valore ATTESO, poi quello OTTENUTO
    }
}
```

Il nome del test segue lo schema **`Metodo_Situazione_RisultatoAtteso`**: quando un test fallisce, il nome dice già cosa non funziona.

### `[Theory]`: stesso test, dati diversi

```csharp
[Theory]
[InlineData(2, 3, 5)]
[InlineData(-1, 1, 0)]
[InlineData(0, 0, 0)]
public void Somma_VariCasi(int a, int b, int atteso)
{
    Assert.Equal(atteso, new Calcolatrice().Somma(a, b));
}
```

Ogni `[InlineData]` è un test separato. Dentro `InlineData` si possono mettere solo **costanti** (numeri, stringhe, valori di enum, `null`), non oggetti creati con `new`.

### Le verifiche più usate

| Verifica | Controlla che... |
|---|---|
| `Assert.Equal(atteso, valore)` | i valori siano uguali (usa `Equals`) |
| `Assert.True(cond)` / `Assert.False(cond)` | la condizione sia vera / falsa |
| `Assert.Null(x)` / `Assert.NotNull(x)` | sia (o non sia) `null` |
| `Assert.Same(a, b)` / `Assert.NotSame(a, b)` | sia (o non sia) **lo stesso oggetto** |
| `Assert.Empty(seq)` / `Assert.Single(seq)` | la sequenza sia vuota / abbia un solo elemento (che `Single` restituisce) |
| `Assert.Contains(parte, testo)` | il testo (o la collezione) contenga l'elemento |
| `Assert.InRange(valore, min, max)` | il valore sia nell'intervallo |
| `Assert.IsType<T>(x)` | l'oggetto sia **esattamente** di tipo `T` (e lo restituisce convertito) |
| `Assert.All(seq, v => ...)` | la verifica valga per ogni elemento |
| `Assert.Throws<E>(() => ...)` | il codice lanci **esattamente** l'eccezione `E` (e la restituisce) |
| `Assert.ThrowsAny<E>(() => ...)` | lanci `E` **o una sua classe figlia** |

### Test asincroni

Un test può essere `async Task` e usare `await`. Per le eccezioni c'è la versione asincrona:

```csharp
[Fact]
public async Task Scarica_IndirizzoSbagliato_LanciaEccezione()
{
    await Assert.ThrowsAsync<HttpRequestException>(() => client.ScaricaAsync("indirizzo-sbagliato"));
}
```

### I test girano in parallelo

xUnit esegue le classi di test **contemporaneamente**. Conseguenze:

- un test non deve dipendere da dati **statici** modificabili ([Passo 8](08-static.md)): un altro test potrebbe cambiarli nello stesso momento. Per questo nel progetto non ci sono test su `Veicolo.TotaleCreati`;
- se un test usa un **file**, ogni test deve avere il **suo** file, con un nome unico.

### Preparare e pulire: costruttore e `Dispose`

xUnit crea un'**istanza nuova** della classe di test **per ogni test**. Quindi il costruttore della classe è il posto per preparare, e `Dispose()` (implementando `IDisposable`) il posto per pulire.

## Nell'Officina

Ci sono file di test per quasi ogni classe, in [Officina.Tests/test/](../Officina.Tests/test/). Alcuni esempi tipici.

Un `[Theory]` sulle targhe non valide ([VeicoloTests.cs](../Officina.Tests/test/VeicoloTests.cs)):

```csharp
[Theory]
[InlineData("X")]      // troppo corta
[InlineData(null)]     // null
[InlineData("   ")]    // solo spazi
[InlineData("")]       // vuota
public void Costruttore_TargaNonValida_LanciaArgumentException(string? targa)
{
    // "!" = so che può essere null, è proprio il caso che voglio testare
    Assert.Throws<ArgumentException>(() => new Auto(targa!, "Panda", 2010, 5, Alimentazione.Benzina));
}
```

Un'eccezione personalizzata con le sue proprietà ([GarageTests.cs](../Officina.Tests/test/GarageTests.cs)):

```csharp
[Fact]
public void Aggiungi_GaragePieno_LanciaGaragePienoException()
{
    var garage = new Garage<Veicolo>(2);
    garage.Aggiungi(NuovaAuto("A1"));
    garage.Aggiungi(NuovaAuto("A2"));

    var ex = Assert.Throws<GaragePienoException>(() => garage.Aggiungi(NuovaAuto("A3")));

    Assert.Equal("A3", ex.Targa);
    Assert.Equal(2, ex.Capienza);
    Assert.Equal(2, garage.Numero);   // il garage non è cambiato
}
```

`NuovaAuto` è un **metodo di supporto** privato della classe di test: evita di ripetere il costruttore completo in ogni test.

Un file per ogni test, con pulizia automatica ([ArchivioVeicoliTests.cs](../Officina.Tests/test/ArchivioVeicoliTests.cs)):

```csharp
public class ArchivioVeicoliTests : IDisposable
{
    // Ogni test ha il suo file (Guid = nome sempre diverso): i test in parallelo non si pestano i piedi
    private readonly string _percorso = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.json");
    private readonly ArchivioVeicoli _archivio;

    public ArchivioVeicoliTests()
    {
        _archivio = new ArchivioVeicoli(_percorso);
    }

    public void Dispose()
    {
        File.Delete(_percorso);   // se il file non esiste, File.Delete non dà errore
    }
}
```

Un oggetto **finto** al posto di quello vero ([ArchivioInMemoria.cs](../Officina.Tests/test/ArchivioInMemoria.cs)): permette di testare `Accettazione` senza toccare il disco. Come e perché funziona è spiegato nel [Passo 20](20-dependency-injection.md).

## Da ricordare

- Test = codice che verifica altro codice; si lanciano con `dotnet test Officina.Tests`.
- Progetto separato con `ProjectReference`; il progetto principale esclude la cartella dei test.
- `[Fact]` singolo, `[Theory]` + `[InlineData]` (solo costanti) per più casi.
- Arrange / Act / Assert; nome `Metodo_Situazione_Risultato`; in `Assert.Equal` prima l'atteso.
- I test girano in parallelo: niente stato statico condiviso, un file per test.

---

[← Passo 15](15-async-await.md) · [Indice](README.md) · [Passo 17 →](17-namespace.md)
