using Microsoft.Extensions.Logging;
using Officina.Archivio;
using Officina.Estensioni;
using Officina.Veicoli;

namespace Officina.Servizi;

public class Accettazione
{
    private readonly IArchivioVeicoli _archivioVeicoli;

    private readonly ILogger<Accettazione> _log;

    public Accettazione(IArchivioVeicoli archivioVeicoli, ILogger<Accettazione> log)
    {
        _archivioVeicoli = archivioVeicoli;
        _log = log;
    }

    public async Task<bool> RegistraAsync(Veicolo veicolo)
    {
        List<Veicolo> veicoli = await _archivioVeicoli.CaricaAsync();

        if (veicoli.Contains(veicolo))
        {
            _log.LogWarning("Targa {Targa} già presente.", veicolo.Targa);
            return false;
        }

        veicoli.Add(veicolo);
        await _archivioVeicoli.SalvaAsync(veicoli);

        _log.LogInformation("Veicolo registrato: {Targa}.", veicolo.Targa);

        return true;
    }

    public async Task<decimal> TotaleBolloAsync()
    {
        List<Veicolo> veicoli = await _archivioVeicoli.CaricaAsync();
        return veicoli.TotaleBollo();
    }

    // --- Passo 30: i metodi che servono all'API ---

    public async Task<List<Veicolo>> ElencoAsync()
    {
        return await _archivioVeicoli.CaricaAsync();
    }

    // null se la targa non è registrata
    public async Task<Veicolo?> TrovaAsync(string targa)
    {
        List<Veicolo> veicoli = await _archivioVeicoli.CaricaAsync();
        return veicoli.FirstOrDefault(v => v.Targa == targa);
    }

    // true se il veicolo c'era ed è stato tolto, false se la targa non era registrata
    public async Task<bool> RimuoviAsync(string targa)
    {
        List<Veicolo> veicoli = await _archivioVeicoli.CaricaAsync();

        // RemoveAll restituisce quanti elementi ha tolto
        if (veicoli.RemoveAll(v => v.Targa == targa) == 0)
        {
            _log.LogWarning("Targa {Targa} non registrata: niente da rimuovere.", targa);
            return false;
        }

        await _archivioVeicoli.SalvaAsync(veicoli);

        _log.LogInformation("Veicolo rimosso: {Targa}.", targa);

        return true;
    }
}
