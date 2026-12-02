using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Officina.Servizi;
using Officina.Veicoli;

namespace Officina.Tests;

// Nessun file, nessun Guid, nessun Dispose: Accettazione riceve un archivio in memoria
public class AccettazioneTests
{
    // Logger che scarta tutto: Accettazione lo chiede, ma nei test i messaggi non ci interessano
    private static readonly ILogger<Accettazione> Log = NullLogger<Accettazione>.Instance;

    private static Auto NuovaAuto(string targa, Alimentazione alimentazione = Alimentazione.Benzina) =>
        new(targa, "Fiat", 2020, 5, alimentazione);

    // --- RegistraAsync ---

    [Fact]
    public async Task RegistraAsync_VeicoloNuovo_RestituisceTrueESalva()
    {
        var archivio = new ArchivioInMemoria();
        var accettazione = new Accettazione(archivio, Log);   // la "iniezione": gli passo il finto

        bool registrato = await accettazione.RegistraAsync(NuovaAuto("A1"));

        Assert.True(registrato);
        Assert.Equal(1, archivio.NumeroSalvataggi);
        Assert.Single(archivio.Contenuto);
    }

    [Fact]
    public async Task RegistraAsync_TargaGiaPresente_RestituisceFalseENonSalva()
    {
        var archivio = new ArchivioInMemoria([NuovaAuto("A1")]);   // archivio che contiene già A1
        var accettazione = new Accettazione(archivio, Log);

        bool registrato = await accettazione.RegistraAsync(NuovaAuto("A1"));   // oggetto nuovo, stessa targa

        Assert.False(registrato);
        Assert.Equal(0, archivio.NumeroSalvataggi);   // con un archivio su file questo controllo sarebbe difficile
        Assert.Single(archivio.Contenuto);
    }

    [Fact]
    public async Task RegistraAsync_DueVeicoliDiFila_LiSalvaEntrambi()
    {
        var archivio = new ArchivioInMemoria();
        var accettazione = new Accettazione(archivio, Log);

        await accettazione.RegistraAsync(NuovaAuto("A1"));
        await accettazione.RegistraAsync(NuovaAuto("A2"));

        Assert.Equal(["A1", "A2"], archivio.Contenuto.Select(v => v.Targa));
        Assert.Equal(2, archivio.NumeroSalvataggi);
    }

    // --- TotaleBolloAsync ---

    [Fact]
    public async Task TotaleBolloAsync_ArchivioVuoto_Restituisce0()
    {
        var accettazione = new Accettazione(new ArchivioInMemoria(), Log);

        Assert.Equal(0m, await accettazione.TotaleBolloAsync());
    }

    [Fact]
    public async Task TotaleBolloAsync_AutoDieselEMotoGrossa_Restituisce280()
    {
        var archivio = new ArchivioInMemoria(
        [
            NuovaAuto("A1", Alimentazione.Diesel),                          // 200 €
            new Moto("M1", "Ducati", 2025, 900, Alimentazione.Benzina)      //  80 €
        ]);
        var accettazione = new Accettazione(archivio, Log);

        Assert.Equal(280m, await accettazione.TotaleBolloAsync());
    }

    [Fact]
    public async Task TotaleBolloAsync_DopoUnaRegistrazione_ContaAncheIlNuovo()
    {
        var archivio = new ArchivioInMemoria([NuovaAuto("A1", Alimentazione.Diesel)]);   // 200 €
        var accettazione = new Accettazione(archivio, Log);

        await accettazione.RegistraAsync(NuovaAuto("A2"));                                // +150 €

        Assert.Equal(350m, await accettazione.TotaleBolloAsync());
    }

    // --- ElencoAsync, TrovaAsync, RimuoviAsync (Passo 30) ---

    [Fact]
    public async Task ElencoAsync_RestituisceTuttiIVeicoliRegistrati()
    {
        var accettazione = new Accettazione(new ArchivioInMemoria([NuovaAuto("A1"), NuovaAuto("A2")]), Log);

        List<Veicolo> elenco = await accettazione.ElencoAsync();

        Assert.Equal(["A1", "A2"], elenco.Select(v => v.Targa));
    }

    [Fact]
    public async Task TrovaAsync_TargaRegistrata_RestituisceIlVeicolo()
    {
        var accettazione = new Accettazione(new ArchivioInMemoria([NuovaAuto("A1"), NuovaAuto("A2")]), Log);

        Veicolo? trovato = await accettazione.TrovaAsync("A2");

        Assert.NotNull(trovato);
        Assert.Equal("A2", trovato.Targa);
    }

    [Fact]
    public async Task TrovaAsync_TargaNonRegistrata_RestituisceNull()
    {
        var accettazione = new Accettazione(new ArchivioInMemoria([NuovaAuto("A1")]), Log);

        Assert.Null(await accettazione.TrovaAsync("ZZ9"));
    }

    [Fact]
    public async Task RimuoviAsync_TargaRegistrata_RestituisceTrueESalvaSenzaIlVeicolo()
    {
        var archivio = new ArchivioInMemoria([NuovaAuto("A1"), NuovaAuto("A2")]);
        var accettazione = new Accettazione(archivio, Log);

        bool rimosso = await accettazione.RimuoviAsync("A1");

        Assert.True(rimosso);
        Assert.Equal(1, archivio.NumeroSalvataggi);
        Assert.Equal(["A2"], archivio.Contenuto.Select(v => v.Targa));
    }

    [Fact]
    public async Task RimuoviAsync_TargaNonRegistrata_RestituisceFalseENonSalva()
    {
        var archivio = new ArchivioInMemoria([NuovaAuto("A1")]);
        var accettazione = new Accettazione(archivio, Log);

        bool rimosso = await accettazione.RimuoviAsync("ZZ9");

        Assert.False(rimosso);
        Assert.Equal(0, archivio.NumeroSalvataggi);
        Assert.Single(archivio.Contenuto);
    }
}
