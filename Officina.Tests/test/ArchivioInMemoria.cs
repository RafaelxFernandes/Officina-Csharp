using Officina.Archivio;
using Officina.Veicoli;

namespace Officina.Tests;

// Archivio FINTO per i test: niente file, tutto in una lista in memoria.
// Implementa la stessa interfaccia dell'archivio vero, quindi Accettazione non vede differenze.
public class ArchivioInMemoria : IArchivioVeicoli
{
    private List<Veicolo> _veicoli;

    // Quante volte è stato chiamato SalvaAsync: serve ai test per controllare
    // non solo COSA è stato salvato, ma anche SE è stato salvato
    public int NumeroSalvataggi { get; private set; }

    // Contenuto attuale dell'archivio, in sola lettura
    public IReadOnlyList<Veicolo> Contenuto => _veicoli;

    // "= null" -> parametro opzionale: new ArchivioInMemoria() parte vuoto
    public ArchivioInMemoria(IEnumerable<Veicolo>? iniziali = null)
    {
        _veicoli = [.. iniziali ?? []];
    }

    // Niente async: non c'è niente da aspettare.
    // Task.FromResult crea un Task<T> già completato con quel valore.
    public Task<List<Veicolo>> CaricaAsync()
    {
        // COPIA, come l'archivio vero (che ogni volta rilegge il file e crea oggetti nuovi):
        // se restituissi _veicoli, chi la modifica cambierebbe l'archivio senza chiamare SalvaAsync
        return Task.FromResult<List<Veicolo>>([.. _veicoli]);
    }

    public Task SalvaAsync(IEnumerable<Veicolo> veicoli)
    {
        _veicoli = [.. veicoli];   // copia anche qui: l'archivio non deve dipendere dalla lista del chiamante
        NumeroSalvataggi++;
        return Task.CompletedTask;   // Task "già finito", senza valore
    }
}
