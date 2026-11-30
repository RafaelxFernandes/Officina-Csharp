using Officina.Veicoli;

namespace Officina.Archivio;

public interface IArchivioVeicoli
{
    Task SalvaAsync(IEnumerable<Veicolo> veicoli);
    Task<List<Veicolo>> CaricaAsync();
}