using Officina.Ricarica;
using Officina.Veicoli;

namespace Officina.Tests;

public class StazioneRicaricaTests
{
    [Fact]
    public async Task RicaricaTuttiAsync_ListaVuota_SequenzaVuota()
    {
        var stazione = new StazioneRicarica();

        Assert.Empty(await stazione.RicaricaTuttiAsync([]).ToListAsync());
    }

    [Fact]
    public async Task RicaricaTuttiAsync_RicaricaTuttiA100()
    {
        List<IRicaricabile> veicoli =
        [
            new AutoElettrica("AE1", "Tesla", 2030, 5, 80),
            new MotoElettrica("ME1", "E-Yamaha", 2030, 500, 50)
        ];

        List<string> messaggi = await new StazioneRicarica().RicaricaTuttiAsync(veicoli).ToListAsync();

        Assert.Equal(2, messaggi.Count);
        Assert.All(veicoli, v => Assert.Equal(100, v.LivelloBatteria));   // All: la verifica vale per OGNI elemento
    }

    [Fact]
    public async Task RicaricaTuttiAsync_MessaggiNellOrdineDiCompletamento()
    {
        // Lista in ordine 90 - 10 - 60: finiscono in ordine 90 (1 scatto), 60 (4), 10 (9)
        List<IRicaricabile> veicoli =
        [
            new AutoElettrica("AE1", "Tesla", 2030, 5, 90),
            new MotoElettrica("ME1", "E-Yamaha", 2030, 500, 10),
            new AutoElettrica("AE2", "Tesla", 2030, 5, 60)
        ];

        List<string> messaggi = await new StazioneRicarica().RicaricaTuttiAsync(veicoli).ToListAsync();

        Assert.StartsWith("da  90%", messaggi[0]);
        Assert.StartsWith("da  60%", messaggi[1]);
        Assert.StartsWith("da  10%", messaggi[2]);
    }

    [Fact]
    public async Task RicaricaTuttiAsync_InParallelo_DuraQuantoIlPiuLento()
    {
        // In sequenza: 1 + 1 + 1 scatti = ~600 ms. In parallelo: ~200 ms
        List<IRicaricabile> veicoli =
        [
            new AutoElettrica("AE1", "Tesla", 2030, 5, 90),
            new AutoElettrica("AE2", "Tesla", 2030, 5, 90),
            new AutoElettrica("AE3", "Tesla", 2030, 5, 90)
        ];
        var cronometro = System.Diagnostics.Stopwatch.StartNew();

        await new StazioneRicarica().RicaricaTuttiAsync(veicoli).ToListAsync();

        Assert.True(cronometro.ElapsedMilliseconds < 500, $"Troppo lento: {cronometro.ElapsedMilliseconds} ms");
    }

    [Fact]
    public async Task RicaricaTuttiAsync_TokenAnnullato_LanciaEccezione()
    {
        List<IRicaricabile> veicoli = [new AutoElettrica("AE1", "Tesla", 2030, 5, 10)];
        var annullato = new CancellationToken(canceled: true);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            async () => await new StazioneRicarica().RicaricaTuttiAsync(veicoli, annullato).ToListAsync());

        Assert.Equal(10, veicoli[0].LivelloBatteria);
    }
}
