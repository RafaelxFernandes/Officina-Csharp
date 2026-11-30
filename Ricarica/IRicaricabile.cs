namespace Officina.Ricarica;

public interface IRicaricabile
{
    int LivelloBatteria { get; }
    string Ricarica();
    Task<string> RicaricaAsync(CancellationToken token = default);
    IAsyncEnumerable<int> RicaricaProgressivaAsync(CancellationToken token = default);
}