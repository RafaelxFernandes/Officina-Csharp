using Officina.Archivio;
using Officina.Estensioni;
using Officina.Veicoli;

namespace Officina.Servizi;

public class Accettazione
{
    private readonly IArchivioVeicoli _archivioVeicoli;

    public Accettazione(IArchivioVeicoli archivioVeicoli)
    {
        _archivioVeicoli = archivioVeicoli;
    }

    public async Task<bool> RegistraAsync(Veicolo veicolo)
    {
        List<Veicolo> veicoli = await _archivioVeicoli.CaricaAsync();

        if (veicoli.Contains(veicolo))
        {
            return false;
        }

        veicoli.Add(veicolo);
        await _archivioVeicoli.SalvaAsync(veicoli);
        return true;
    }

    public async Task<decimal> TotaleBolloAsync()
    {
        List<Veicolo> veicoli = await _archivioVeicoli.CaricaAsync();
        return veicoli.TotaleBollo();
    }
}
