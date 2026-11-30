using Officina.Veicoli;

namespace Officina.Parcheggio;

public class Garage<T> where T : Veicolo
{
    private readonly Dictionary<string, T> _veicoli = [];

    public IEnumerable<T> Veicoli => _veicoli.Values;

    public IEnumerable<T> Cerca(Func<T, bool> condizione) => Veicoli.Where(condizione);

    public event Action<T>? VeicoloEntrato;
    public event Action<T, string>? VeicoloRifiutato;
    public event Action<T>? VeicoloUscito;

    public int CapienzaMassima { get; }
    public int Numero => _veicoli.Count;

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
        var errore = Verifica(veicolo);
        if (errore is not null)
        {
            VeicoloRifiutato?.Invoke(veicolo, errore.Message);
            throw errore;
        }

        Inserisci(veicolo);
    }

    // Non lancia eccezioni: restituisce true se il veicolo è entrato, false altrimenti
    public bool TryAggiungi(T veicolo)
    {
        var errore = Verifica(veicolo);
        if (errore is not null)
        {
            VeicoloRifiutato?.Invoke(veicolo, errore.Message);
            return false;
        }

        Inserisci(veicolo);
        return true;
    }    

    // true se il veicolo c'era ed è stato tolto, false se la targa non era presente
    public bool Rimuovi(string targa) {
        if (_veicoli.Remove(targa, out var veicolo))
        {
            VeicoloUscito?.Invoke(veicolo);
            return true;
        }
        
        return false;
    } 

    public T? TrovaPerTarga(string targa)
    {
        return _veicoli.TryGetValue(targa, out var veicolo)
            ? veicolo
            : default;
    }

    // Restituisce l'eccezione che descrive il problema, oppure null se il veicolo può entrare.
    // Creare un'eccezione senza lanciarla è economico: la parte costosa è il "throw".
    private Exception? Verifica(T veicolo)
    {
        if (_veicoli.ContainsKey(veicolo.Targa))
        {
            return new VeicoloGiaPresenteException(veicolo.Targa);
        }

        if (Numero >= CapienzaMassima)
        {
            return new GaragePienoException(veicolo.Targa, CapienzaMassima);
        }

        return null;
    }

    private void Inserisci(T veicolo)
    {
        _veicoli.Add(veicolo.Targa, veicolo);
        VeicoloEntrato?.Invoke(veicolo);
    }
        
}
