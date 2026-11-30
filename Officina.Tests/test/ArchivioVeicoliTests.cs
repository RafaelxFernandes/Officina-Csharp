using Officina.Archivio;
using Officina.Veicoli;

namespace Officina.Tests;

// IDisposable: xUnit crea un'istanza NUOVA di questa classe per ogni test,
// e alla fine del test chiama Dispose() -> posto ideale per cancellare il file temporaneo
public class ArchivioVeicoliTests : IDisposable
{
    // Ogni test ha il suo file (Guid = nome sempre diverso): i test in parallelo non si pestano i piedi
    private readonly string _percorso = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.json");
    private readonly ArchivioVeicoli _archivio;

    public ArchivioVeicoliTests()
    {
        _archivio = new ArchivioVeicoli(_percorso);
    }

    public void Dispose()
    {
        File.Delete(_percorso);   // se il file non esiste, File.Delete non dà errore
    }

    private static List<Veicolo> VeicoliDiProva() =>
    [
        new Auto("A1", "Fiat", 2025, 5, Alimentazione.Diesel),
        new Moto("M1", "Yamaha", 1990, 200, Alimentazione.Benzina),
        new AutoElettrica("AE1", "Tesla", 2030, 5, 30),
        new MotoElettrica("ME1", "E-Yamaha", 2035, 500, 15)
    ];

    // --- SalvaAsync ---

    [Fact]
    public async Task SalvaAsync_CreaIlFileNelPercorsoIndicato()
    {
        await _archivio.SalvaAsync(VeicoliDiProva());

        Assert.True(File.Exists(_percorso));
    }

    [Fact]
    public async Task SalvaAsync_AlimentazioneScrittaComeTesto()
    {
        await _archivio.SalvaAsync(VeicoliDiProva());

        string json = await File.ReadAllTextAsync(_percorso);

        // con JsonStringEnumConverter: "Diesel", senza: 1
        Assert.Contains("\"Diesel\"", json);
    }

    // --- CaricaAsync ---

    [Fact]
    public async Task CaricaAsync_FileInesistente_RestituisceListaVuota()
    {
        // nessun SalvaAsync: il file non esiste

        List<Veicolo> caricati = await _archivio.CaricaAsync();

        Assert.Empty(caricati);
    }

    // --- Andata e ritorno: salvo, ricarico, confronto ---

    [Fact]
    public async Task SalvaECarica_MantieneNumeroETarghe()
    {
        var originali = VeicoliDiProva();

        await _archivio.SalvaAsync(originali);
        List<Veicolo> caricati = await _archivio.CaricaAsync();

        Assert.Equal(originali.Select(v => v.Targa), caricati.Select(v => v.Targa));   // stesse targhe, stesso ordine
    }

    [Fact]
    public async Task SalvaECarica_AutoElettrica_RestaAutoElettricaConStessaBatteria()
    {
        await _archivio.SalvaAsync(VeicoliDiProva());
        List<Veicolo> caricati = await _archivio.CaricaAsync();

        Veicolo veicolo = caricati.Single(v => v.Targa == "AE1");

        // IsType verifica il tipo ESATTO e restituisce l'oggetto già convertito
        var auto = Assert.IsType<AutoElettrica>(veicolo);
        Assert.Equal(30, auto.LivelloBatteria);
        Assert.Equal(Alimentazione.Elettrica, auto.Alimentazione);
    }

    [Fact]
    public async Task SalvaECarica_Moto_MantieneCilindrataEAlimentazione()
    {
        await _archivio.SalvaAsync(VeicoliDiProva());
        List<Veicolo> caricati = await _archivio.CaricaAsync();

        var moto = Assert.IsType<Moto>(caricati.Single(v => v.Targa == "M1"));   // Moto, non MotoElettrica
        Assert.Equal(200, moto.Cilindrata);
        Assert.Equal(Alimentazione.Benzina, moto.Alimentazione);
    }

    [Fact]
    public async Task SalvaECarica_MantieneIlProprietario()
    {
        // Il JSON deve saper ricreare un record con proprietà required/init
        var proprietario = new Proprietario
        {
            Nome = "Mario", Cognome = "Rossi", CodiceFiscale = "RSSMRA80A01H501U", Telefono = "333"
        };
        var auto = new Auto("A1", "Fiat", 2025, 5, Alimentazione.Diesel) { Proprietario = proprietario };

        await _archivio.SalvaAsync([auto]);
        Veicolo caricato = (await _archivio.CaricaAsync()).Single();

        Assert.Equal(proprietario, caricato.Proprietario);       // stessi valori (record)...
        Assert.NotSame(proprietario, caricato.Proprietario);     // ...ma oggetto nuovo
    }

    [Fact]
    public async Task SalvaECarica_SenzaProprietario_RestaNull()
    {
        await _archivio.SalvaAsync([new Auto("A1", "Fiat", 2025, 5, Alimentazione.Diesel)]);

        Assert.Null((await _archivio.CaricaAsync()).Single().Proprietario);
    }

    [Fact]
    public async Task SalvaECarica_RestituisceOggettiNuoviConStessaTarga()
    {
        var originale = new Auto("A1", "Fiat", 2025, 5, Alimentazione.Diesel);

        await _archivio.SalvaAsync([originale]);
        Veicolo caricato = (await _archivio.CaricaAsync()).Single();

        Assert.Equal(originale, caricato);     // Equals: stessa targa
        Assert.NotSame(originale, caricato);   // ma un oggetto diverso
    }
}
