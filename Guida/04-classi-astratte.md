# Passo 4 — Classi astratte

[← Passo 3](03-polimorfismo.md) · [Indice](README.md) · [Passo 5 →](05-interfacce.md)

**File dell'Officina:** [Veicoli/Veicolo.cs](../Veicoli/Veicolo.cs), [Veicoli/Auto.cs](../Veicoli/Auto.cs), [Veicoli/Moto.cs](../Veicoli/Moto.cs)

## In breve

- Una classe **`abstract`** non si può istanziare con `new`: esiste solo per essere ereditata.
- Può contenere membri **`abstract`**: dichiarati senza corpo, che **ogni** figlia è obbligata a implementare.
- Può contenere anche membri normali, con il loro codice, che le figlie ereditano.

## Il concetto

### Quando una classe non ha senso "da sola"

Nella realtà non esiste un "animale generico" o una "forma generica": esistono cani, gatti, cerchi, quadrati. La classe madre descrive cosa hanno in comune, ma creare un oggetto di quel tipo non avrebbe senso.

```csharp
public abstract class Forma
{
    public string Nome { get; }

    protected Forma(string nome)    // protected: lo possono chiamare solo le classi figlie
    {
        Nome = nome;
    }

    // abstract: niente corpo. Ogni forma DEVE dire come si calcola la sua area
    public abstract double Area { get; }

    // metodo normale: ereditato così com'è da tutte le figlie
    public string Descrivi() => $"{Nome}: area {Area:F2}";
}

public class Cerchio : Forma
{
    public double Raggio { get; }

    public Cerchio(double raggio) : base("Cerchio")
    {
        Raggio = raggio;
    }

    public override double Area => Math.PI * Raggio * Raggio;   // obbligatorio
}
```

```csharp
// var f = new Forma("boh");      // ❌ errore: non si può creare un'istanza di una classe astratta
Forma f = new Cerchio(2);         // ✅ variabile di tipo astratto, oggetto concreto (Passo 3)
Console.WriteLine(f.Descrivi());  // "Cerchio: area 12,57"
```

`{Area:F2}` è un formato: `F2` = numero con 2 cifre decimali.

### Cosa garantisce `abstract`

- **Sulla classe:** nessuno può creare un oggetto incompleto.
- **Sul membro:** il compilatore **obbliga** ogni figlia concreta a scrivere l'`override`. Se te ne dimentichi, il programma non compila. È una garanzia molto più forte di un metodo `virtual` con un valore "di ripiego".

### `abstract` e `virtual`

| | `virtual` | `abstract` |
|---|---|---|
| Ha un corpo nella madre? | sì | no |
| La figlia deve ridefinirlo? | no, può | sì, deve |
| Dove si può usare | in qualsiasi classe | solo in una classe `abstract` |

In entrambi i casi la figlia usa `override`.

### Il trucco di `Descrivi()`

`Descrivi()` è scritto nella classe astratta ma usa `Area`, che lì non ha codice. Funziona perché, quando viene chiamato, l'oggetto è sempre una figlia concreta: viene eseguito l'`override` della figlia ([Passo 3](03-polimorfismo.md)). La madre definisce lo **schema**, le figlie riempiono i **dettagli**.

## Nell'Officina

`Veicolo` è astratta ([Veicoli/Veicolo.cs](../Veicoli/Veicolo.cs)):

```csharp
public abstract class Veicolo : IEquatable<Veicolo>
{
    public abstract int NumeroRuote { get; }   // ogni veicolo concreto DEVE dire quante ruote ha

    // ...

    public override string ToString()
    {
        return $"{Marca} ({Anno}) - targa '{Targa}' - numero ruote = {NumeroRuote}";
    }
}
```

`Auto` e `Moto` sono obbligate a implementare `NumeroRuote`:

```csharp
public override int NumeroRuote => 4;   // in Auto
public override int NumeroRuote => 2;   // in Moto
```

E in [Program.cs](../Program.cs) c'è un promemoria:

```csharp
// var v = new Veicolo(...);   // ❌ Veicolo è abstract: non si può istanziare
```

Il `ToString()` di `Veicolo` usa `NumeroRuote` anche se `Veicolo` non sa quanto vale: è lo stesso schema di `Descrivi()` con `Area`.

## Da ricordare

- `abstract class`: non si può fare `new`, si può solo ereditare.
- `abstract` su un membro: niente corpo, ogni figlia concreta deve fare `override`.
- La classe astratta può avere anche codice normale che usa i membri astratti.
- Usa `abstract` quando "il generico" non ha senso da solo e vuoi che il compilatore obblighi le figlie a completare lo schema.

---

[← Passo 3](03-polimorfismo.md) · [Indice](README.md) · [Passo 5 →](05-interfacce.md)
