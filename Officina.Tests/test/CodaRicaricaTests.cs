using Microsoft.Extensions.Logging.Abstractions;
using Officina.Ricarica;
using Officina.Veicoli;

namespace Officina.Tests;

public class CodaRicaricaTests
{
    private static CodaRicarica NuovaCoda(int capienza) => new(capienza, NullLogger<CodaRicarica>.Instance);

    private static AutoElettrica NuovaAuto(int livello) => new($"E{livello}", "Tesla", 2030, 5, livello);

    // --- Costruzione ---

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Costruttore_CapienzaNonValida_LanciaArgumentOutOfRangeException(int capienza)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => NuovaCoda(capienza));
    }

    [Fact]
    public async Task AvviaColonnineAsync_ZeroColonnine_LanciaArgumentOutOfRangeException()
    {
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => NuovaCoda(2).AvviaColonnineAsync(0));
    }

    // --- Funzionamento ---

    [Fact]
    public async Task CodaChiusaSenzaVeicoli_RestituisceListaVuota()
    {
        var coda = NuovaCoda(2);
        var colonnine = coda.AvviaColonnineAsync(2);

        coda.Chiudi();

        Assert.Empty(await colonnine);
    }

    [Fact]
    public async Task TuttiIVeicoliAccodati_VengonoRicaricati()
    {
        var coda = NuovaCoda(2);
        List<AutoElettrica> auto = [NuovaAuto(90), NuovaAuto(80), NuovaAuto(70), NuovaAuto(90)];

        var colonnine = coda.AvviaColonnineAsync(2);
        foreach (var a in auto)
        {
            await coda.AccodaAsync(a);
        }
        coda.Chiudi();
        List<string> messaggi = await colonnine;

        Assert.Equal(4, messaggi.Count);
        Assert.All(auto, a => Assert.Equal(100, a.LivelloBatteria));
    }

    [Fact]
    public async Task DueColonnine_LavoranoInParallelo()
    {
        // 4 auto al 90%: uno scatto (200 ms) ciascuna. Con 1 colonnina ~800 ms, con 2 ~400 ms
        var coda = NuovaCoda(4);
        var cronometro = System.Diagnostics.Stopwatch.StartNew();

        var colonnine = coda.AvviaColonnineAsync(2);
        for (int i = 0; i < 4; i++)
        {
            await coda.AccodaAsync(new AutoElettrica($"E{i}", "Tesla", 2030, 5, 90));
        }
        coda.Chiudi();
        await colonnine;

        Assert.True(cronometro.ElapsedMilliseconds < 700, $"Troppo lento: {cronometro.ElapsedMilliseconds} ms");
    }

    [Fact]
    public async Task CodaPiena_ChiAccodaAspetta_FinoAQuandoUnaColonninaLiberaUnPosto()
    {
        var coda = NuovaCoda(1);

        await coda.AccodaAsync(NuovaAuto(90));            // c'è posto: entra subito
        Task seconda = coda.AccodaAsync(NuovaAuto(90));   // coda piena e nessuna colonnina: deve aspettare

        await Task.Delay(100);
        Assert.False(seconda.IsCompleted);               // è ancora ferma

        var colonnine = coda.AvviaColonnineAsync(1);     // una colonnina prende la prima auto e libera il posto
        await seconda.WaitAsync(TimeSpan.FromSeconds(2));
        coda.Chiudi();

        Assert.Equal(2, (await colonnine).Count);
    }

    [Fact]
    public async Task TokenAnnullato_LeColonnineSiFermano()
    {
        var coda = NuovaCoda(2);
        var annullato = new CancellationToken(canceled: true);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => coda.AvviaColonnineAsync(2, annullato));
    }
}
