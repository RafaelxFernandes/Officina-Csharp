using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Officina.Database;
using Officina.Servizi;
using Officina.Veicoli;

namespace Officina.Tests;

// Fabbrica minima per i test: nel programma la crea il contenitore con AddDbContextFactory
internal class FabbricaDiProva : IDbContextFactory<OfficinaDbContext>
{
    private readonly DbContextOptions<OfficinaDbContext> _opzioni;

    public FabbricaDiProva(string percorso)
    {
        // Pooling=False: SQLite chiude davvero il file a fine operazione, così Dispose può cancellarlo
        _opzioni = new DbContextOptionsBuilder<OfficinaDbContext>()
            .UseSqlite($"Data Source={percorso};Pooling=False")
            .Options;
    }

    public OfficinaDbContext CreateDbContext() => new(_opzioni);
}

// Un database SQLite temporaneo per ogni test (i test girano in parallelo), cancellato alla fine
public class ArchivioDatabaseTests : IDisposable
{
    private readonly string _percorso = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.db");
    private readonly FabbricaDiProva _fabbrica;
    private readonly ArchivioDatabase _archivio;

    public ArchivioDatabaseTests()
    {
        _fabbrica = new FabbricaDiProva(_percorso);
        using (var db = _fabbrica.CreateDbContext())
        {
            db.Database.EnsureCreated();
        }
        _archivio = new ArchivioDatabase(_fabbrica);
    }

    public void Dispose()
    {
        File.Delete(_percorso);
    }

    private static Proprietario Rossi() =>
        new() { Nome = "Mario", Cognome = "Rossi", CodiceFiscale = "RSSMRA80A01H501U", Telefono = "333" };

    // --- CaricaAsync ---

    [Fact]
    public async Task CaricaAsync_DatabaseVuoto_RestituisceListaVuota()
    {
        Assert.Empty(await _archivio.CaricaAsync());
    }

    // --- Salva e carica ---

    [Fact]
    public async Task SalvaECarica_QuattroTipi_OgniVeicoloTornaDelSuoTipoConISuoiDati()
    {
        List<Veicolo> originali =
        [
            new Auto("A1", "Fiat", 2025, 5, Alimentazione.Diesel),
            new Moto("M1", "Yamaha", 1990, 200, Alimentazione.Benzina),
            new AutoElettrica("AE1", "Tesla", 2030, 4, 30),
            new MotoElettrica("ME1", "E-Yamaha", 2035, 500, 15)
        ];

        await _archivio.SalvaAsync(originali);
        List<Veicolo> caricati = await _archivio.CaricaAsync();

        // Il database non garantisce l'ordine: cerco ogni veicolo per targa
        var auto = Assert.IsType<Auto>(caricati.Single(v => v.Targa == "A1"));
        Assert.Equal(5, auto.NumeroPorte);
        Assert.Equal(Alimentazione.Diesel, auto.Alimentazione);   // salvato come testo, riletto come enum

        var moto = Assert.IsType<Moto>(caricati.Single(v => v.Targa == "M1"));
        Assert.Equal(200, moto.Cilindrata);
        Assert.Equal(1990, moto.Anno);

        var autoElettrica = Assert.IsType<AutoElettrica>(caricati.Single(v => v.Targa == "AE1"));
        Assert.Equal(30, autoElettrica.LivelloBatteria);          // ricostruita tramite il costruttore
        Assert.Equal(4, autoElettrica.NumeroPorte);

        var motoElettrica = Assert.IsType<MotoElettrica>(caricati.Single(v => v.Targa == "ME1"));
        Assert.Equal(15, motoElettrica.LivelloBatteria);          // stessa colonna di AutoElettrica
        Assert.Equal(500, motoElettrica.Cilindrata);
    }

    [Fact]
    public async Task SalvaECarica_RestituisceOggettiNuoviConStessaTarga()
    {
        var originale = new Auto("A1", "Fiat", 2025, 5, Alimentazione.Diesel);

        await _archivio.SalvaAsync([originale]);
        Veicolo caricato = (await _archivio.CaricaAsync()).Single();

        Assert.Equal(originale, caricato);     // Equals: stessa targa
        Assert.NotSame(originale, caricato);   // ma creato da EF Core
    }

    [Fact]
    public async Task SalvaECarica_MantieneIlProprietario()
    {
        var proprietario = Rossi();

        await _archivio.SalvaAsync([new Auto("A1", "Fiat", 2025, 5, Alimentazione.Diesel) { Proprietario = proprietario }]);
        Veicolo caricato = (await _archivio.CaricaAsync()).Single();

        Assert.Equal(proprietario, caricato.Proprietario);   // record: stessi valori
    }

    [Fact]
    public async Task SalvaECarica_ProprietarioCondivisoDaDueVeicoli_FunzionaPerEntrambi()
    {
        // Come in MostraProprietari: lo STESSO oggetto Proprietario su due veicoli
        var rossi = Rossi();
        List<Veicolo> veicoli =
        [
            new Auto("A1", "Fiat", 2025, 5, Alimentazione.Diesel) { Proprietario = rossi },
            new Moto("M1", "Yamaha", 1990, 200, Alimentazione.Benzina) { Proprietario = rossi }
        ];

        await _archivio.SalvaAsync(veicoli);
        List<Veicolo> caricati = await _archivio.CaricaAsync();

        Assert.All(caricati, v => Assert.Equal(rossi, v.Proprietario));
    }

    [Fact]
    public async Task SalvaECarica_SenzaProprietario_RestaNull()
    {
        await _archivio.SalvaAsync([new Auto("A1", "Fiat", 2025, 5, Alimentazione.Diesel)]);

        Assert.Null((await _archivio.CaricaAsync()).Single().Proprietario);
    }

    [Fact]
    public async Task SalvaAsync_SecondaVolta_SostituisceIlContenuto()
    {
        await _archivio.SalvaAsync(
        [
            new Auto("A1", "Fiat", 2025, 5, Alimentazione.Diesel),
            new Auto("A2", "Fiat", 2025, 5, Alimentazione.Diesel)
        ]);

        await _archivio.SalvaAsync([new Moto("M1", "Yamaha", 1990, 200, Alimentazione.Benzina)]);

        Veicolo unico = Assert.Single(await _archivio.CaricaAsync());
        Assert.Equal("M1", unico.Targa);
    }

    [Fact]
    public async Task SalvaAsync_ListaCaricataEModificata_SiPuoRisalvare()
    {
        // È quello che fa Accettazione: carica, aggiunge, salva di nuovo
        await _archivio.SalvaAsync([new Auto("A1", "Fiat", 2025, 5, Alimentazione.Diesel)]);

        List<Veicolo> veicoli = await _archivio.CaricaAsync();
        veicoli.Add(new Moto("M1", "Yamaha", 1990, 200, Alimentazione.Benzina));
        await _archivio.SalvaAsync(veicoli);

        Assert.Equal(["A1", "M1"], (await _archivio.CaricaAsync()).Select(v => v.Targa).Order());
    }

    // --- LINQ tradotto in SQL ---

    [Fact]
    public async Task OfType_Moto_ComprendeAncheLeMotoElettriche()
    {
        await _archivio.SalvaAsync(
        [
            new Auto("A1", "Fiat", 2025, 5, Alimentazione.Diesel),
            new Moto("M1", "Yamaha", 1990, 200, Alimentazione.Benzina),
            new MotoElettrica("ME1", "E-Yamaha", 2035, 500, 15)
        ]);

        using var db = _fabbrica.CreateDbContext();
        var targhe = await db.Veicoli.OfType<Moto>().OrderBy(m => m.Targa).Select(m => m.Targa).ToListAsync();

        Assert.Equal(["M1", "ME1"], targhe);   // WHERE Tipo IN ('moto', 'motoelettrica')
    }

    // --- Accettazione non si accorge del cambio di archivio ---

    [Fact]
    public async Task Accettazione_ConArchivioDatabase_FunzionaComeConIlFile()
    {
        var accettazione = new Accettazione(_archivio, NullLogger<Accettazione>.Instance);

        bool prima = await accettazione.RegistraAsync(new Auto("A1", "Fiat", 2025, 5, Alimentazione.Diesel));
        bool seconda = await accettazione.RegistraAsync(new Auto("A1", "Panda", 2010, 3, Alimentazione.Gpl));

        Assert.True(prima);
        Assert.False(seconda);                                       // stessa targa: rifiutata
        Assert.Equal(200m, await accettazione.TotaleBolloAsync());   // auto diesel
    }
}
