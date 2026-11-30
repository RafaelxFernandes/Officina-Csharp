# Passo 5 — Interfacce

[← Passo 4](04-classi-astratte.md) · [Indice](README.md) · [Passo 6 →](06-composizione.md)

**File dell'Officina:** [Ricarica/IRicaricabile.cs](../Ricarica/IRicaricabile.cs), [Veicoli/AutoElettrica.cs](../Veicoli/AutoElettrica.cs), [Veicoli/MotoElettrica.cs](../Veicoli/MotoElettrica.cs)

## In breve

- Un'**interfaccia** è un **contratto**: elenca cosa una classe sa fare, senza dire come.
- Una classe può avere **una sola classe madre** ma implementare **molte interfacce**.
- Per convenzione il nome inizia con `I` (`IRicaricabile`, `IComparable`, `IEnumerable`).
- I membri dell'interfaccia si implementano come normali membri `public`, **senza** `override`.

## Il concetto

### Il problema

Un'`AutoElettrica` è un'`Auto` (ereditarietà). Ma è anche "una cosa che si ricarica", come una `MotoElettrica`, che invece è una `Moto`. Queste due classi non hanno una madre comune "elettrica", e non possono averla: ognuna ha già la sua madre.

Le interfacce risolvono proprio questo: descrivono una **capacità** che classi diverse possono avere, indipendentemente da chi è la loro madre.

### Dichiarare e implementare

```csharp
public interface IStampabile
{
    string Titolo { get; }       // proprietà: solo la firma
    void Stampa();               // metodo: solo la firma, niente corpo
}

public class Fattura : Documento, IStampabile   // prima la classe madre, poi le interfacce
{
    public string Titolo => $"Fattura n. {Numero}";

    public void Stampa()                         // public, senza override
    {
        Console.WriteLine($"Stampo {Titolo}");
    }
}

public class Foto : IStampabile, IComparable<Foto>   // nessuna madre, due interfacce
{
    // ...
}
```

Regole:

- Nella dichiarazione `class X : A, IB, IC`, la **classe madre va per prima**, poi le interfacce.
- I membri di un'interfaccia sono automaticamente pubblici: nella classe vanno scritti `public`.
- Se manca anche un solo membro, il programma non compila.

### Usare un'interfaccia come tipo

Come per le classi ([Passo 3](03-polimorfismo.md)), una variabile può essere del tipo dell'interfaccia:

```csharp
List<IStampabile> daStampare = [new Fattura(...), new Foto(...)];

foreach (var documento in daStampare)
{
    documento.Stampa();   // fatture e foto insieme: conta solo che sappiano stamparsi
}

if (oggetto is IStampabile s)   // "se l'oggetto sa stamparsi, chiamalo s"
{
    s.Stampa();
}
```

### Classe astratta o interfaccia?

| | Classe astratta (Passo 4) | Interfaccia |
|---|---|---|
| Quante per classe | una sola | quante vuoi |
| Contiene codice e dati | sì | no (solo firme) |
| Significato | "è un tipo di..." | "sa fare..." |
| Esempio | un'`Auto` **è un** `Veicolo` | un'`AutoElettrica` **sa ricaricarsi** |

### Cambiare un'interfaccia

Se aggiungi un membro a un'interfaccia, **tutte** le classi che la implementano devono aggiungerlo, altrimenti non compilano. È il prezzo del contratto: chi lo firma deve rispettarlo per intero.

## Nell'Officina

L'interfaccia [Ricarica/IRicaricabile.cs](../Ricarica/IRicaricabile.cs), nella versione finale (i metodi async arrivano nei Passi 15, 23 e 24):

```csharp
public interface IRicaricabile
{
    int LivelloBatteria { get; }
    string Ricarica();
    Task<string> RicaricaAsync(CancellationToken token = default);
    IAsyncEnumerable<int> RicaricaProgressivaAsync(CancellationToken token = default);
}
```

Due classi con madri diverse la implementano:

```csharp
public class AutoElettrica : Auto, IRicaricabile   // madre Auto + capacità di ricaricarsi
public class MotoElettrica : Moto, IRicaricabile   // madre Moto + la stessa capacità
```

E in [Program.cs](../Program.cs) il codice non deve sapere se un veicolo è un'auto o una moto elettrica, gli basta sapere che è ricaricabile:

```csharp
if (v is IRicaricabile r)
{
    Console.WriteLine(r.Ricarica());
}
```

L'interfaccia torna più avanti con un ruolo diverso: `IArchivioVeicoli` ([Passo 20](20-dependency-injection.md)) serve a rendere **sostituibile** una dipendenza, per esempio un archivio su file con uno in memoria nei test.

## Da ricordare

- Interfaccia = contratto "sa fare", senza codice.
- `class X : Madre, IUna, IAltra`: madre per prima, interfacce dopo, quante vuoi.
- I membri si implementano `public`, senza `override`.
- Una variabile di tipo interfaccia accetta qualsiasi oggetto che la implementa.
- Cambiare l'interfaccia obbliga ad aggiornare tutte le classi che la implementano.

---

[← Passo 4](04-classi-astratte.md) · [Indice](README.md) · [Passo 6 →](06-composizione.md)
