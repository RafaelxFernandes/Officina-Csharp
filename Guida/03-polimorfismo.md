# Passo 3 — Polimorfismo

[← Passo 2](02-ereditarieta.md) · [Indice](README.md) · [Passo 4 →](04-classi-astratte.md)

**File dell'Officina:** [Program.cs](../Program.cs) (sezione `MostraRicarica`), [Veicoli/](../Veicoli/)

## In breve

- Una variabile del tipo **madre** può contenere un oggetto del tipo **figlia**: `Veicolo v = new Moto(...)`.
- Quando chiami un metodo ridefinito (`override`), viene eseguita la versione dell'**oggetto vero**, non quella del tipo della variabile.
- Dalla variabile `v` si vedono **solo** i membri di `Veicolo`. Per usare quelli di `Moto` bisogna controllare il tipo con `is`.

## Il concetto

### Il tipo della variabile e il tipo dell'oggetto

```csharp
Animale a = new Cane("Fido", true);   // variabile di tipo Animale, oggetto di tipo Cane
```

Qui ci sono **due tipi**:

- il **tipo della variabile** (`Animale`): decide **cosa puoi scrivere** nel codice;
- il **tipo dell'oggetto** (`Cane`): decide **quale codice viene eseguito**.

```csharp
Console.WriteLine(a.Verso());   // "Bau": viene eseguito l'override di Cane
Console.WriteLine(a.Nome);      // ✅ Nome esiste in Animale
// a.Addestrato                 // ❌ errore: per il compilatore "a" è solo un Animale
```

Polimorfismo significa "molte forme": la stessa chiamata `a.Verso()` produce risultati diversi a seconda dell'oggetto che c'è dietro.

### Perché è utile: trattare insieme oggetti diversi

```csharp
List<Animale> zoo = [new Cane("Fido", true), new Gatto("Micio"), new Cane("Rex", false)];

foreach (var animale in zoo)
{
    Console.WriteLine(animale.Verso());   // Bau, Miao, Bau
}
```

Il `foreach` non sa (e non deve sapere) quali animali ci sono nella lista. Se domani aggiungi una classe `Mucca`, questo codice funziona senza modifiche.

### Controllare il tipo: `is`

A volte serve sapere se un oggetto è di un tipo più specifico, per usarne i membri:

```csharp
if (animale is Cane cane)            // "se animale è un Cane, chiamalo cane"
{
    Console.WriteLine(cane.Addestrato);   // dentro l'if, "cane" è di tipo Cane
}
```

`is Tipo nome` fa due cose insieme: **controlla** il tipo e, se il controllo riesce, **crea una variabile** già convertita. Se l'oggetto non è di quel tipo, l'`if` è falso e la variabile non si può usare.

> Se ti trovi a scrivere molti `is` uno dopo l'altro per decidere cosa fare, di solito è meglio un metodo `virtual`/`override` (la decisione la prende l'oggetto) oppure uno `switch` con pattern ([Passo 13](13-enum-e-pattern-matching.md)).

## Nell'Officina

Tutti i veicoli stanno in una `List<Veicolo>`, anche se sono auto, moto e veicoli elettrici. La sezione `MostraRicarica` in [Program.cs](../Program.cs) li scorre tutti:

```csharp
static void MostraRicarica(List<Veicolo> veicoli)
{
    Titolo("Veicoli e ricarica");

    foreach (var v in veicoli)
    {
        Console.WriteLine(v);          // chiama ToString(): la versione di Auto, Moto, AutoElettrica...

        if (v is IRicaricabile r)      // "se v è ricaricabile, chiamalo r"
        {
            Console.WriteLine(r.Ricarica());
            Console.WriteLine(r.Ricarica());   // seconda volta: già carica
        }
    }

    Console.WriteLine($"Totale veicoli creati = {Veicolo.TotaleCreati}");
}
```

Cosa succede:

- `Console.WriteLine(v)` chiama `v.ToString()`. La variabile è di tipo `Veicolo`, ma viene eseguito l'`override` dell'oggetto vero: per una `Moto` compare la cilindrata, per un'`Auto` il numero di porte.
- `v.NumeroRuote` (usato dentro `ToString` di `Veicolo`) restituisce 4 o 2 a seconda dell'oggetto, anche se il codice è scritto una sola volta in `Veicolo`.
- `v is IRicaricabile r` controlla se il veicolo sa ricaricarsi. `IRicaricabile` è un'interfaccia ([Passo 5](05-interfacce.md)): `is` funziona allo stesso modo con classi e interfacce.

Il polimorfismo torna in tutto il progetto: `Garage<Veicolo>` accetta qualsiasi veicolo ([Passo 10](10-generics.md)), il calcolo del bollo decide in base al tipo ([Passo 13](13-enum-e-pattern-matching.md)), il JSON salva e ricrea il tipo giusto ([Passo 19](19-json.md)).

## Da ricordare

- `Madre x = new Figlia()` è sempre permesso: una figlia **è** una madre.
- Il tipo della variabile decide cosa puoi scrivere; il tipo dell'oggetto decide cosa viene eseguito.
- Gli `override` vengono scelti in base all'oggetto vero, al momento dell'esecuzione.
- `if (x is Tipo t)` controlla il tipo e crea una variabile già convertita.

---

[← Passo 2](02-ereditarieta.md) · [Indice](README.md) · [Passo 4 →](04-classi-astratte.md)
