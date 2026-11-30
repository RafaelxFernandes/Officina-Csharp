# Passo 2 — Ereditarietà

[← Passo 1](01-classi-e-proprieta.md) · [Indice](README.md) · [Passo 3 →](03-polimorfismo.md)

**File dell'Officina:** [Veicoli/Veicolo.cs](../Veicoli/Veicolo.cs), [Veicoli/Auto.cs](../Veicoli/Auto.cs), [Veicoli/Moto.cs](../Veicoli/Moto.cs)

## In breve

- Una classe può **ereditare** da un'altra con `: ClasseBase`: riceve tutte le sue proprietà e i suoi metodi.
- La classe figlia aggiunge ciò che la rende diversa e può **ridefinire** (`override`) i comportamenti della madre.
- Il costruttore della figlia deve chiamare quello della madre con `: base(...)`.
- Un metodo si può ridefinire solo se la madre lo permette con `virtual` (o `abstract`, Passo 4).

## Il concetto

### Ereditare

L'ereditarietà serve quando più classi sono **varianti della stessa cosa**: condividono dati e comportamenti comuni, e ognuna aggiunge qualcosa.

```csharp
public class Animale
{
    public string Nome { get; }

    public Animale(string nome)
    {
        Nome = nome;
    }

    // virtual: le classi figlie POSSONO ridefinirlo
    public virtual string Verso() => "...";
}

public class Cane : Animale            // Cane eredita da Animale
{
    public bool Addestrato { get; set; }   // proprietà in più, solo del cane

    // : base(nome) chiama il costruttore di Animale, che assegna Nome
    public Cane(string nome, bool addestrato) : base(nome)
    {
        Addestrato = addestrato;
    }

    // override: sostituisce la versione di Animale
    public override string Verso() => "Bau";
}
```

```csharp
var fido = new Cane("Fido", true);
Console.WriteLine(fido.Nome);      // "Fido": proprietà ereditata da Animale
Console.WriteLine(fido.Verso());   // "Bau": versione ridefinita nel Cane
```

### `: base(...)`: il costruttore della madre

Quando crei un `Cane`, prima viene costruita la parte "Animale", poi la parte "Cane". Se il costruttore di `Animale` richiede dei parametri, il `Cane` **deve** passarglieli con `: base(...)`. Se lo dimentichi, il compilatore dà l'errore *CS7036* ("non è stato specificato alcun argomento corrispondente al parametro obbligatorio").

### `virtual` e `override`

- **`virtual`** sulla madre: "questo metodo si può ridefinire".
- **`override`** sulla figlia: "sto ridefinendo quel metodo".

In C# entrambe le parole sono **obbligatorie**. Senza `virtual` non si può fare `override`; senza `override` il compilatore avvisa che stai *nascondendo* il metodo invece di ridefinirlo.

### `base.Metodo()`: riusare la versione della madre

Dentro un `override` puoi chiamare la versione originale e aggiungere qualcosa:

```csharp
public override string Descrizione() => $"{base.Descrizione()}, addestrato: {Addestrato}";
```

### Una sola madre

Una classe C# può ereditare da **una sola** classe. Per "aggiungere capacità" da più fonti si usano le interfacce ([Passo 5](05-interfacce.md)).

## Nell'Officina

`Auto` e `Moto` ereditano da `Veicolo`. Ognuna aggiunge la sua proprietà specifica e ridefinisce il numero di ruote e la descrizione.

[Veicoli/Auto.cs](../Veicoli/Auto.cs):

```csharp
public class Auto : Veicolo          // Auto eredita da Veicolo
{
    public int NumeroPorte { get; set; }
    public override int NumeroRuote => 4;      // "=>" = proprietà che restituisce sempre 4

    public Auto(string targa, string marca, int anno, int numeroPorte, Alimentazione alimentazione)
        : base(targa, marca, anno, alimentazione)   // la parte "Veicolo" la costruisce Veicolo
    {
        NumeroPorte = numeroPorte;                  // la parte "Auto" la costruisco io
    }

    public override string ToString() => $"{base.ToString()} / Numero porte: {NumeroPorte}";
}
```

[Veicoli/Moto.cs](../Veicoli/Moto.cs):

```csharp
public class Moto : Veicolo
{
    public int Cilindrata { get; set; }
    public override int NumeroRuote => 2;

    public Moto(string targa, string marca, int anno, int cilindrata, Alimentazione alimentazione)
        : base(targa, marca, anno, alimentazione)
    {
        Cilindrata = cilindrata;
    }

    public override string ToString() => $"{base.ToString()} / Cilindrata: {Cilindrata}cc";
}
```

Cosa notare:

- `Auto` riceve 5 parametri: 4 li passa a `Veicolo` con `base(...)`, il quinto (`numeroPorte`) lo usa lei.
- `ToString()` riusa la descrizione di `Veicolo` con `base.ToString()` e ci aggiunge il dettaglio della figlia. La descrizione comune è scritta **una volta sola**, in `Veicolo`.
- L'ereditarietà può avere più livelli: `AutoElettrica : Auto : Veicolo` ([Passo 5](05-interfacce.md)). Un `AutoElettrica` è anche un `Auto` ed è anche un `Veicolo`.

## Da ricordare

- `class Figlia : Madre` = la figlia riceve tutto ciò che è pubblico (e `protected`) della madre.
- Il costruttore della figlia chiama quello della madre con `: base(...)`.
- `virtual` (madre) + `override` (figlia), entrambe obbligatorie.
- `base.Metodo()` riusa la versione della madre: niente codice duplicato.
- Una sola classe madre; per altre capacità si usano le interfacce.

---

[← Passo 1](01-classi-e-proprieta.md) · [Indice](README.md) · [Passo 3 →](03-polimorfismo.md)
