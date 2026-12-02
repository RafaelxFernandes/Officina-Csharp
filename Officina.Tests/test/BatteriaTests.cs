using Officina.Ricarica;
using Officina.Veicoli;

namespace Officina.Tests;

public class BatteriaTests
{
    // --- Costruzione (Passo 30: il livello va da 0 a 100) ---

    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    [InlineData(150)]
    public void Costruttore_LivelloFuoriDa0A100_LanciaArgumentOutOfRangeException(int livello)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Batteria(livello));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(100)]
    public void Costruttore_LivelloAiLimiti_EValido(int livello)
    {
        Assert.Equal(livello, new Batteria(livello).Livello);
    }

    [Fact]
    public void AutoElettrica_LivelloNonValido_LanciaArgumentException()
    {
        // È quello che conta per l'API: una ArgumentException diventa 400
        Assert.ThrowsAny<ArgumentException>(() => new AutoElettrica("AE1", "Tesla", 2030, 5, 150));
    }

    // --- Ricarica (sincrona) ---

    [Fact]
    public void Ricarica_BatteriaScarica_PortaA100()
    {
        var batteria = new Batteria(30);

        batteria.Ricarica();

        Assert.Equal(100, batteria.Livello);
    }

    [Fact]
    public void Ricarica_BatteriaScarica_MessaggioContieneLivelloPrecedente()
    {
        var batteria = new Batteria(30);

        string messaggio = batteria.Ricarica();

        Assert.Contains("30%", messaggio);
        Assert.Contains("Ricarica completata: 100%", messaggio);
    }

    [Fact]
    public void Ricarica_BatteriaGiaCarica_RestituisceGiaCarica()
    {
        var batteria = new Batteria(100);

        Assert.Contains("Già carica", batteria.Ricarica());
    }

    // --- RicaricaAsync: un test può essere async Task e usare await ---

    [Fact]
    public async Task RicaricaAsync_BatteriaScarica_PortaA100()
    {
        var batteria = new Batteria(90);   // 10 punti mancanti -> 200 ms: il test resta veloce

        string messaggio = await batteria.RicaricaAsync();

        Assert.Equal(100, batteria.Livello);
        Assert.Contains("90%", messaggio);
    }

    [Fact]
    public async Task RicaricaAsync_BatteriaGiaCarica_RestituisceGiaCarica()
    {
        var batteria = new Batteria(100);

        Assert.Contains("Già carica", await batteria.RicaricaAsync());
    }

    [Fact]
    public async Task RicaricaAsync_PrimaDellAwait_LivelloNonEAncoraCambiato()
    {
        var batteria = new Batteria(90);

        Task<string> ricarica = batteria.RicaricaAsync();   // parte, ma non aspetto
        Assert.Equal(90, batteria.Livello);                 // la ricarica è ancora in corso

        await ricarica;                                     // adesso aspetto che finisca
        Assert.Equal(100, batteria.Livello);
    }

    // --- Tramite l'interfaccia (i veicoli delegano alla batteria) ---

    [Fact]
    public async Task RicaricaAsync_TramiteInterfaccia_RicaricaIlVeicolo()
    {
        IRicaricabile auto = new AutoElettrica("AE1", "Tesla", 2030, 5, 90);

        await auto.RicaricaAsync();

        Assert.Equal(100, auto.LivelloBatteria);
    }

    // --- Ricarica a scatti (Passo 23) ---

    [Fact]
    public async Task RicaricaAsync_NonSuperaMai100()
    {
        var batteria = new Batteria(95);   // +10 porterebbe a 105

        await batteria.RicaricaAsync();

        Assert.Equal(100, batteria.Livello);
    }

    [Fact]
    public async Task RicaricaAsync_MessaggioMostraLivelloInizialeEFinale()
    {
        var batteria = new Batteria(80);

        string messaggio = await batteria.RicaricaAsync();

        Assert.Contains("80%", messaggio);                         // da dove è partita
        Assert.Contains("Ricarica completata: 100%", messaggio);   // dove è arrivata
    }

    // --- Annullamento (Passo 23) ---

    [Fact]
    public async Task RicaricaAsync_TokenGiaAnnullato_LanciaEccezioneELivelloInvariato()
    {
        var batteria = new Batteria(10);
        var annullato = new CancellationToken(canceled: true);

        // ThrowsAnyAsync: accetta anche le classi figlie (TaskCanceledException)
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => batteria.RicaricaAsync(annullato));

        Assert.Equal(10, batteria.Livello);
    }

    [Fact]
    public async Task RicaricaAsync_AnnullataAMeta_LivelloParziale()
    {
        var batteria = new Batteria(10);
        using var telecomando = new CancellationTokenSource();
        telecomando.CancelAfter(250);   // dopo il primo scatto (200 ms), prima della fine

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => batteria.RicaricaAsync(telecomando.Token));

        // La carica fatta fino all'annullamento resta: né 10 (niente) né 100 (tutto)
        Assert.InRange(batteria.Livello, 11, 99);
    }

    [Fact]
    public async Task RicaricaAsync_AnnullataTramiteVeicolo_IlTokenArrivaAllaBatteria()
    {
        // Verifica la CATENA: veicolo -> batteria -> Task.Delay
        IRicaricabile auto = new AutoElettrica("AE1", "Tesla", 2030, 5, 10);
        using var telecomando = new CancellationTokenSource();
        telecomando.CancelAfter(250);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => auto.RicaricaAsync(telecomando.Token));

        Assert.InRange(auto.LivelloBatteria, 11, 99);
    }

    // --- RicaricaProgressivaAsync (Passo 24) ---

    [Fact]
    public async Task RicaricaProgressivaAsync_Da70_ConsegnaOgniScatto()
    {
        var batteria = new Batteria(70);

        // ToListAsync: raccoglie tutta la sequenza asincrona in una lista (LINQ per IAsyncEnumerable)
        List<int> scatti = await batteria.RicaricaProgressivaAsync().ToListAsync();

        Assert.Equal([80, 90, 100], scatti);
    }

    [Fact]
    public async Task RicaricaProgressivaAsync_Da95_UltimoScattoSiFermaA100()
    {
        var batteria = new Batteria(95);

        List<int> scatti = await batteria.RicaricaProgressivaAsync().ToListAsync();

        Assert.Equal([100], scatti);
    }

    [Fact]
    public async Task RicaricaProgressivaAsync_GiaCarica_SequenzaVuota()
    {
        var batteria = new Batteria(100);

        Assert.Empty(await batteria.RicaricaProgressivaAsync().ToListAsync());
    }

    [Fact]
    public async Task RicaricaProgressivaAsync_NessunoLaScorre_NonParteNiente()
    {
        var batteria = new Batteria(70);

        var sequenza = batteria.RicaricaProgressivaAsync();   // creata, ma nessun await foreach
        await Task.Delay(300);                                // più di uno scatto

        Assert.Equal(70, batteria.Livello);                   // pigra: non è partita
        GC.KeepAlive(sequenza);
    }

    [Fact]
    public async Task RicaricaProgressivaAsync_Break_LaRicaricaSiFerma()
    {
        var batteria = new Batteria(70);

        await foreach (var livello in batteria.RicaricaProgressivaAsync())
        {
            break;   // esco dopo il primo scatto (80)
        }
        await Task.Delay(300);   // se continuasse da sola, qui farebbe almeno un altro scatto

        Assert.Equal(80, batteria.Livello);
    }

    [Fact]
    public async Task RicaricaProgressivaAsync_WithCancellation_IlTokenArrivaAlMetodo()
    {
        // Verifica [EnumeratorCancellation]: il token passato "da fuori" deve fermare la sequenza
        var batteria = new Batteria(10);
        var annullato = new CancellationToken(canceled: true);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
        {
            await foreach (var _ in batteria.RicaricaProgressivaAsync().WithCancellation(annullato))
            {
            }
        });

        Assert.Equal(10, batteria.Livello);
    }

    [Fact]
    public async Task RicaricaProgressivaAsync_TramiteInterfaccia_ArrivaA100()
    {
        IRicaricabile moto = new MotoElettrica("ME1", "E-Yamaha", 2030, 500, 80);

        List<int> scatti = await moto.RicaricaProgressivaAsync().ToListAsync();

        Assert.Equal([90, 100], scatti);
        Assert.Equal(100, moto.LivelloBatteria);
    }

    [Fact]
    public async Task RicaricaAsync_MotoAnnullataTramiteVeicolo_IlTokenArrivaAllaBatteria()
    {
        IRicaricabile moto = new MotoElettrica("ME1", "E-Yamaha", 2030, 500, 10);
        using var telecomando = new CancellationTokenSource();
        telecomando.CancelAfter(250);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => moto.RicaricaAsync(telecomando.Token));

        Assert.InRange(moto.LivelloBatteria, 11, 99);
    }
}
