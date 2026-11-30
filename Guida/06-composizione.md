# Passo 6 — Composizione

[← Passo 5](05-interfacce.md) · [Indice](README.md) · [Passo 7 →](07-tostring-e-object.md)

**File dell'Officina:** [Ricarica/Batteria.cs](../Ricarica/Batteria.cs), [Veicoli/AutoElettrica.cs](../Veicoli/AutoElettrica.cs), [Veicoli/MotoElettrica.cs](../Veicoli/MotoElettrica.cs)

## In breve

- **Composizione** = un oggetto **contiene** un altro oggetto e gli affida (delega) una parte del lavoro.
- L'ereditarietà dice "**è un**" (un'Auto *è un* Veicolo); la composizione dice "**ha un**" (un'AutoElettrica *ha una* Batteria).
- Serve a **non duplicare** codice tra classi che non hanno una madre comune.
- Il campo che contiene l'oggetto è di solito `private readonly`.

## Il concetto

### Il problema della duplicazione

`AutoElettrica` e `MotoElettrica` devono entrambe gestire una batteria: livello, ricarica, messaggi. Hanno madri diverse (`Auto` e `Moto`), quindi non possono ereditare questa logica da una madre comune. Scrivere lo stesso codice in tutte e due le classi vorrebbe dire correggere ogni errore due volte.

### La soluzione: un oggetto che fa quel lavoro

Si mette la logica in una classe a sé, e le altre classi **contengono** un oggetto di quella classe:

```csharp
public class Motore
{
    public bool Acceso { get; private set; }

    public void Avvia()
    {
        Acceso = true;
    }
}

public class Tosaerba
{
    private readonly Motore _motore = new();   // il tosaerba HA un motore

    public bool InFunzione => _motore.Acceso;  // chiede al motore
    public void Accendi() => _motore.Avvia();  // delega al motore
}

public class Motoscafo
{
    private readonly Motore _motore = new();   // anche il motoscafo ha un motore

    public void Parti() => _motore.Avvia();
}
```

La logica del motore è scritta **una volta**, in `Motore`. `Tosaerba` e `Motoscafo` la usano senza avere niente in comune tra loro.

### `readonly`

Un campo `readonly` si può assegnare **solo nella dichiarazione o nel costruttore**. Dopo, il riferimento non può più cambiare: il tosaerba avrà sempre lo stesso motore. Questo non impedisce al motore di cambiare il proprio stato (`Acceso`), impedisce solo di sostituirlo con un altro motore.

### Inizializzare il campo

Se il campo non viene mai assegnato, vale `null`, e il primo utilizzo (`_motore.Avvia()`) lancia `NullReferenceException`. Il compilatore lo segnala in anticipo con un **avviso** (*CS0649* o *CS8618*): leggere gli avvisi evita questo tipo di errore.

### Composizione o ereditarietà?

Una regola pratica: usa l'ereditarietà solo quando la frase "X **è un** Y" è vera in ogni situazione. In tutti gli altri casi la composizione è più flessibile: puoi combinare più "pezzi", sostituirli e testarli separatamente.

## Nell'Officina

La classe [Ricarica/Batteria.cs](../Ricarica/Batteria.cs) contiene tutta la logica della batteria. Versione semplificata (la ricarica async è spiegata nei Passi 15, 23 e 24):

```csharp
public class Batteria
{
    public int Livello { get; private set; }

    public Batteria(int livelloIniziale)
    {
        Livello = livelloIniziale;
    }

    public string Ricarica()
    {
        var precedente = Livello;                 // salvo il valore PRIMA di cambiarlo
        if (precedente == 100) return " > Già carica!";

        Livello = 100;
        return RicaricaMessaggio(precedente);
    }

    private string RicaricaMessaggio(int precedente)
    {
        return $" > Livello batteria attuale = {precedente}%. Ricaricando...\n > Ricarica completata: {Livello}%";
    }
}
```

[Veicoli/AutoElettrica.cs](../Veicoli/AutoElettrica.cs) contiene una batteria e le delega tutto il lavoro:

```csharp
public class AutoElettrica : Auto, IRicaricabile
{
    private readonly Batteria _batteria;       // l'auto elettrica HA una batteria

    public int LivelloBatteria => _batteria.Livello;
    public string Ricarica() => _batteria.Ricarica();
    public Task<string> RicaricaAsync(CancellationToken token = default) => _batteria.RicaricaAsync(token);

    public AutoElettrica(string targa, string marca, int anno, int numeroPorte, int livelloBatteria)
        : base(targa, marca, anno, numeroPorte, Alimentazione.Elettrica)
    {
        _batteria = new Batteria(livelloBatteria);   // creata nel costruttore
    }
}
```

`MotoElettrica` ha la stessa struttura. Le due classi combinano tutti i concetti visti finora:

- **ereditarietà** (`: Auto`) per essere un'auto;
- **interfaccia** (`IRicaricabile`) per dichiarare che sanno ricaricarsi;
- **composizione** (`_batteria`) per non scrivere due volte come si ricarica.

Nota anche `var precedente = Livello;` in `Ricarica()`: il messaggio deve mostrare il livello **di prima**, quindi va salvato prima di assegnare `Livello = 100`.

## Da ricordare

- Composizione = "ha un"; ereditarietà = "è un".
- La logica comune va in una classe a sé, le altre la **contengono** e le **delegano** il lavoro.
- Campo `private readonly`: assegnato una volta (dichiarazione o costruttore), poi non cambia.
- Un campo mai assegnato vale `null`: il compilatore lo annuncia con un avviso.

---

[← Passo 5](05-interfacce.md) · [Indice](README.md) · [Passo 7 →](07-tostring-e-object.md)
