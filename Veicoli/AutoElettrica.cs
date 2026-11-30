using Officina.Ricarica;

namespace Officina.Veicoli;

public class AutoElettrica : Auto, IRicaricabile
{
    private readonly Batteria _batteria;

    public int LivelloBatteria => _batteria.Livello;
    public string Ricarica() => _batteria.Ricarica();
    public Task<string> RicaricaAsync(CancellationToken token = default) => _batteria.RicaricaAsync(token);

    // Niente async né yield: passo avanti la sequenza della batteria così com'è
    public IAsyncEnumerable<int> RicaricaProgressivaAsync(CancellationToken token = default) =>
        _batteria.RicaricaProgressivaAsync(token);

    public AutoElettrica(string targa, string marca, int anno, int numeroPorte, int livelloBatteria)
        : base(targa, marca, anno, numeroPorte, Alimentazione.Elettrica)
    {
        _batteria = new Batteria(livelloBatteria);
    }

    public override string ToString() => $"{base.ToString()} / Livello batteria = {LivelloBatteria}%";
}