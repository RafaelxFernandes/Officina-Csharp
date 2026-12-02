using Officina.Veicoli;

namespace Officina.Parcheggio;

// Thread-safe (Passo 29): più thread possono usare lo stesso garage contemporaneamente.
// Regole: il dizionario si tocca SOLO dentro il lock; controllo e inserimento nello STESSO lock;
// gli eventi si lanciano FUORI dal lock (il codice degli iscritti non deve bloccare il garage)
public class Garage<T> where T : Veicolo
{
    private readonly Dictionary<string, T> _veicoli = [];

    // Il "lucchetto": dentro un lock(_blocco) entra un thread alla volta
    private readonly Lock _blocco = new();

    // Una COPIA fatta dentro il lock: chi la scorre non se la trova modificata a metà da un altro thread
    public IEnumerable<T> Veicoli
    {
        get
        {
            lock (_blocco)
            {
                return [.. _veicoli.Values];
            }
        }
    }

    // Lavora sulla copia: la condizione (codice di chi chiama) viene eseguita fuori dal lock
    public IEnumerable<T> Cerca(Func<T, bool> condizione) => Veicoli.Where(condizione);

    public event Action<T>? VeicoloEntrato;
    public event Action<T, string>? VeicoloRifiutato;
    public event Action<T>? VeicoloUscito;

    public int CapienzaMassima { get; }

    public int Numero
    {
        get
        {
            lock (_blocco)
            {
                return _veicoli.Count;
            }
        }
    }

    public Garage(int capienzaMassima)
    {
        if (capienzaMassima <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(capienzaMassima),
                capienzaMassima,
                "La capienza deve essere almeno 1.");
        }

        CapienzaMassima = capienzaMassima;
    }

    // Lancia un'eccezione se il veicolo non può entrare
    public void Aggiungi(T veicolo)
    {
        var errore = VerificaEInserisci(veicolo);

        // Da qui siamo FUORI dal lock: si possono avvisare gli iscritti
        if (errore is not null)
        {
            VeicoloRifiutato?.Invoke(veicolo, errore.Message);
            throw errore;
        }

        VeicoloEntrato?.Invoke(veicolo);
    }

    // Non lancia eccezioni: restituisce true se il veicolo è entrato, false altrimenti
    public bool TryAggiungi(T veicolo)
    {
        var errore = VerificaEInserisci(veicolo);

        if (errore is not null)
        {
            VeicoloRifiutato?.Invoke(veicolo, errore.Message);
            return false;
        }

        VeicoloEntrato?.Invoke(veicolo);
        return true;
    }

    // true se il veicolo c'era ed è stato tolto, false se la targa non era presente
    public bool Rimuovi(string targa)
    {
        T rimosso;

        lock (_blocco)
        {
            if (!_veicoli.Remove(targa, out var veicolo))
            {
                return false;   // uscire con return da un lock lo rilascia comunque
            }

            rimosso = veicolo;
        }

        VeicoloUscito?.Invoke(rimosso);   // fuori dal lock
        return true;
    }

    public T? TrovaPerTarga(string targa)
    {
        lock (_blocco)
        {
            return _veicoli.TryGetValue(targa, out var veicolo)
                ? veicolo
                : default;
        }
    }

    // CHECK-THEN-ACT: controllo e inserimento nello STESSO lock. Se fossero in due lock separati,
    // due thread potrebbero superare entrambi il controllo "c'è ancora posto" prima che uno dei due inserisca.
    // Restituisce l'eccezione che descrive il problema, oppure null se il veicolo è entrato
    private Exception? VerificaEInserisci(T veicolo)
    {
        lock (_blocco)
        {
            var errore = Verifica(veicolo);
            if (errore is null)
            {
                _veicoli.Add(veicolo.Targa, veicolo);
            }

            return errore;
        }
    }

    // Le regole stanno solo qui. Va chiamata SOLO da dentro il lock.
    // Creare un'eccezione senza lanciarla è economico: la parte costosa è il "throw".
    private Exception? Verifica(T veicolo)
    {
        if (_veicoli.ContainsKey(veicolo.Targa))
        {
            return new VeicoloGiaPresenteException(veicolo.Targa);
        }

        if (_veicoli.Count >= CapienzaMassima)   // _veicoli.Count, non Numero: siamo già dentro il lock
        {
            return new GaragePienoException(veicolo.Targa, CapienzaMassima);
        }

        return null;
    }
}
