using System.Collections.Concurrent;
using System.Diagnostics;
using System.Threading.Channels;
using Microsoft.Extensions.Logging;

namespace Officina.Ricarica;

// Produttori e consumatori (Passo 29): chi arriva mette il veicolo in coda (produttore),
// le colonnine li prendono uno alla volta e li ricaricano (consumatori).
// Il Channel è la coda thread-safe in mezzo: due colonnine non prendono mai lo stesso veicolo
public class CodaRicarica
{
    private readonly Channel<IRicaricabile> _canale;
    private readonly ILogger<CodaRicarica> _log;

    public int Capienza { get; }

    public CodaRicarica(int capienza, ILogger<CodaRicarica> log)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(capienza, 1);

        Capienza = capienza;
        _log = log;

        // Bounded = limitata: quando ci sono già "capienza" veicoli in attesa, chi accoda ASPETTA
        _canale = Channel.CreateBounded<IRicaricabile>(capienza);
    }

    // Se la coda è piena, l'await aspetta che una colonnina prenda un veicolo e liberi un posto
    public async Task AccodaAsync(IRicaricabile veicolo, CancellationToken token = default)
    {
        await _canale.Writer.WriteAsync(veicolo, token);
    }

    // "Non arriva più nessuno": le colonnine finiscono i veicoli in coda e poi si fermano.
    // Una coda chiusa non si riapre (come un token annullato)
    public void Chiudi() => _canale.Writer.Complete();

    // Fa partire le colonnine e restituisce un Task che finisce quando la coda è chiusa E vuota.
    // Quindi: prima AvviaColonnineAsync (SENZA await), poi accodare, poi Chiudi, infine await
    public async Task<List<string>> AvviaColonnineAsync(int numero, CancellationToken token = default)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(numero, 1);

        // Più colonnine scrivono INSIEME: serve una collezione thread-safe (una List non lo è)
        var messaggi = new ConcurrentQueue<string>();
        var cronometro = Stopwatch.StartNew();

        // ToArray: le colonnine partono SUBITO, tutte insieme (Select da solo sarebbe pigro)
        Task[] colonnine = Enumerable.Range(1, numero)
            .Select(n => ColonninaAsync($"C{n}", messaggi, cronometro, token))
            .ToArray();

        await Task.WhenAll(colonnine);

        return [.. messaggi];
    }

    // Una colonnina: prende un veicolo dalla coda, lo ricarica, ne prende un altro... finché la coda non è chiusa e vuota
    private async Task ColonninaAsync(string nome, ConcurrentQueue<string> messaggi, Stopwatch cronometro, CancellationToken token)
    {
        await foreach (var veicolo in _canale.Reader.ReadAllAsync(token))
        {
            int partenza = veicolo.LivelloBatteria;
            await veicolo.RicaricaAsync(token);

            _log.LogInformation("Colonnina {Colonnina}: ricaricato da {Partenza}% a {Millisecondi} ms",
                nome, partenza, cronometro.ElapsedMilliseconds);

            messaggi.Enqueue($"{nome}: da {partenza}% a {veicolo.LivelloBatteria}%");
        }
    }
}
