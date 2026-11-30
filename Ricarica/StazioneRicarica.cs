using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace Officina.Ricarica;

public class StazioneRicarica
{
    // Fa partire TUTTE le ricariche insieme e consegna un messaggio per ognuna APPENA finisce:
    // il veicolo più carico (che finisce prima) arriva per primo, qualunque sia l'ordine della lista
    public async IAsyncEnumerable<string> RicaricaTuttiAsync(
        IEnumerable<IRicaricabile> veicoli,
        [EnumeratorCancellation] CancellationToken token = default)
    {
        var cronometro = Stopwatch.StartNew();

        // ToList: le ricariche partono ADESSO, tutte insieme (Select da solo sarebbe pigro)
        List<Task<string>> ricariche = veicoli
            .Select(v => RicaricaConDescrizioneAsync(v, cronometro, token))
            .ToList();

        // WhenEach consegna i task nell'ordine in cui FINISCONO
        await foreach (Task<string> finita in Task.WhenEach(ricariche))
        {
            yield return await finita;   // già finita: l'await legge il risultato (o rilancia l'eventuale eccezione)
        }
    }

    private static async Task<string> RicaricaConDescrizioneAsync(
        IRicaricabile veicolo, Stopwatch cronometro, CancellationToken token)
    {
        int partenza = veicolo.LivelloBatteria;
        await veicolo.RicaricaAsync(token);
        return $"da {partenza,3}% a {veicolo.LivelloBatteria}% dopo {cronometro.ElapsedMilliseconds,4} ms";
    }
}
