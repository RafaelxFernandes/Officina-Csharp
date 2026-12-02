using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Officina.Tests;

// Test di INTEGRAZIONE (Passo 30): WebApplicationFactory avvia l'API vera (Officina.Api/Program.cs)
// in memoria, senza porta di rete, e CreateClient() dà un HttpClient che le manda richieste HTTP vere.
// Ogni test ha il suo database SQLite temporaneo, come in ArchivioDatabaseTests.
public class ApiTests : IDisposable
{
    private readonly string _percorso = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.db");
    private readonly List<WebApplicationFactory<Program>> _avviate = [];
    private readonly HttpClient _client;

    public ApiTests()
    {
        _client = AvviaApi().CreateClient();
    }

    // Avvia l'API cambiando due impostazioni di appsettings.json: il database e la capienza del garage
    private WebApplicationFactory<Program> AvviaApi()
    {
        var api = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseSetting("ConnectionStrings:Officina", $"Data Source={_percorso};Pooling=False");
            builder.UseSetting("Officina:CapienzaGarage", "2");
        });
        _avviate.Add(api);
        return api;
    }

    public void Dispose()
    {
        _client.Dispose();
        foreach (var api in _avviate)
        {
            api.Dispose();
        }
        File.Delete(_percorso);
    }

    // --- Funzioni di supporto ---

    private Task<HttpResponseMessage> Registra(string targa, string tipo = "auto") =>
        _client.PostAsJsonAsync("/veicoli", new
        {
            tipo,
            targa,
            marca = "Fiat",
            anno = 2025,
            alimentazione = "Diesel",
            livelloBatteria = 50
        });

    // Manda il JSON così com'è scritto (anche sbagliato)
    private Task<HttpResponseMessage> PostJson(string url, string json) =>
        _client.PostAsync(url, new StringContent(json, Encoding.UTF8, "application/json"));

    private static async Task<JsonElement> Json(HttpResponseMessage risposta) =>
        await risposta.Content.ReadFromJsonAsync<JsonElement>();

    private static async Task<List<string?>> Targhe(HttpResponseMessage risposta) =>
        [.. (await Json(risposta)).EnumerateArray().Select(v => v.GetProperty("targa").GetString())];

    // --- GET /veicoli ---

    [Fact]
    public async Task GetVeicoli_DatabaseVuoto_Restituisce200EListaVuota()
    {
        var risposta = await _client.GetAsync("/veicoli");

        Assert.Equal(HttpStatusCode.OK, risposta.StatusCode);
        Assert.Empty(await Targhe(risposta));
    }

    [Fact]
    public async Task GetVeicoli_DopoDueRegistrazioni_LiRestituisceEntrambi()
    {
        await Registra("A1");
        await Registra("M1", "moto");

        var targhe = await Targhe(await _client.GetAsync("/veicoli"));

        Assert.Equal(["A1", "M1"], targhe.Order());
    }

    // --- POST /veicoli ---

    [Fact]
    public async Task PostVeicoli_AutoValida_Restituisce201ConIndirizzoEVeicolo()
    {
        var risposta = await Registra("A1");

        Assert.Equal(HttpStatusCode.Created, risposta.StatusCode);
        Assert.Equal("/veicoli/A1", risposta.Headers.Location?.ToString());   // dove trovare il nuovo veicolo

        var corpo = await Json(risposta);
        Assert.Equal("auto", corpo.GetProperty("$tipo").GetString());
        Assert.Equal("A1", corpo.GetProperty("targa").GetString());          // camelCase
        Assert.Equal("Diesel", corpo.GetProperty("alimentazione").GetString());   // enum come testo
    }

    [Theory]
    [InlineData("auto")]
    [InlineData("moto")]
    [InlineData("autoelettrica")]
    [InlineData("motoelettrica")]
    [InlineData("AUTO")]   // maiuscole o minuscole non contano
    public async Task PostVeicoli_OgniTipo_CreaIlVeicoloGiusto(string tipo)
    {
        var risposta = await Registra("T1", tipo);

        Assert.Equal(HttpStatusCode.Created, risposta.StatusCode);
        Assert.Equal(tipo.ToLowerInvariant(), (await Json(risposta)).GetProperty("$tipo").GetString());
    }

    [Fact]
    public async Task PostVeicoli_Elettrica_HaAlimentazioneElettricaELivelloBatteria()
    {
        var risposta = await PostJson("/veicoli",
            """{ "tipo": "autoelettrica", "targa": "AE1", "marca": "Tesla", "anno": 2030, "livelloBatteria": 30 }""");

        var corpo = await Json(risposta);
        Assert.Equal("Elettrica", corpo.GetProperty("alimentazione").GetString());
        Assert.Equal(30, corpo.GetProperty("livelloBatteria").GetInt32());
    }

    [Fact]
    public async Task PostVeicoli_TargaGiaRegistrata_Restituisce409()
    {
        await Registra("A1");

        var risposta = await Registra("A1");

        Assert.Equal(HttpStatusCode.Conflict, risposta.StatusCode);
        Assert.Contains("A1", (await Json(risposta)).GetProperty("errore").GetString());
    }

    [Theory]
    [InlineData("""{ "tipo": "auto", "targa": "X", "marca": "Fiat", "anno": 2025, "alimentazione": "Diesel" }""")]      // targa troppo corta
    [InlineData("""{ "tipo": "aereo", "targa": "AA1", "marca": "Boeing", "anno": 2025 }""")]                            // tipo sconosciuto
    [InlineData("""{ "targa": "A1", "marca": "Fiat", "anno": 2025, "alimentazione": "Diesel" }""")]                     // tipo mancante
    [InlineData("""{ "tipo": "moto", "targa": "M1", "marca": "Yamaha", "anno": 2025 }""")]                              // alimentazione mancante
    [InlineData("""{ "tipo": "autoelettrica", "targa": "AE1", "marca": "Tesla", "anno": 2030, "livelloBatteria": 150 }""")]   // batteria > 100
    public async Task PostVeicoli_DatiNonValidi_Restituisce400ConMessaggio(string json)
    {
        var risposta = await PostJson("/veicoli", json);

        Assert.Equal(HttpStatusCode.BadRequest, risposta.StatusCode);
        Assert.False(string.IsNullOrEmpty((await Json(risposta)).GetProperty("errore").GetString()));
    }

    [Theory]
    [InlineData("""{ "tipo": "auto", "targa": "A1", "marca": "Fiat", "anno": 2025, "alimentazione": "Vapore" }""")]   // enum sconosciuto
    [InlineData("""{ rotto""")]                                                                                          // JSON non valido
    public async Task PostVeicoli_JsonIllegibile_Restituisce400DaASPNetCore(string json)
    {
        // Qui l'endpoint non viene nemmeno eseguito: è ASP.NET Core che non riesce a leggere il corpo
        var risposta = await PostJson("/veicoli", json);

        Assert.Equal(HttpStatusCode.BadRequest, risposta.StatusCode);
        Assert.Equal(400, (await Json(risposta)).GetProperty("status").GetInt32());   // problem details
    }

    [Fact]
    public async Task PostVeicoli_DatiNonValidi_NonRegistraNiente()
    {
        await PostJson("/veicoli", """{ "tipo": "auto", "targa": "X", "marca": "Fiat", "anno": 2025, "alimentazione": "Diesel" }""");

        Assert.Empty(await Targhe(await _client.GetAsync("/veicoli")));
    }

    // --- GET /veicoli/{targa} ---

    [Fact]
    public async Task GetVeicolo_Registrato_Restituisce200()
    {
        await Registra("A1");

        var risposta = await _client.GetAsync("/veicoli/A1");

        Assert.Equal(HttpStatusCode.OK, risposta.StatusCode);
        Assert.Equal("A1", (await Json(risposta)).GetProperty("targa").GetString());
    }

    [Fact]
    public async Task GetVeicolo_NonRegistrato_Restituisce404()
    {
        var risposta = await _client.GetAsync("/veicoli/ZZ9");

        Assert.Equal(HttpStatusCode.NotFound, risposta.StatusCode);
    }

    // --- DELETE /veicoli/{targa} ---

    [Fact]
    public async Task DeleteVeicolo_Registrato_Restituisce204EPoiNonCePiu()
    {
        await Registra("A1");

        var risposta = await _client.DeleteAsync("/veicoli/A1");

        Assert.Equal(HttpStatusCode.NoContent, risposta.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync("/veicoli/A1")).StatusCode);
    }

    [Fact]
    public async Task DeleteVeicolo_NonRegistrato_Restituisce404()
    {
        var risposta = await _client.DeleteAsync("/veicoli/ZZ9");

        Assert.Equal(HttpStatusCode.NotFound, risposta.StatusCode);
    }

    [Fact]
    public async Task DeleteVeicolo_Parcheggiato_EsceAncheDalGarage()
    {
        await Registra("A1");
        await _client.PostAsync("/garage/A1", null);

        await _client.DeleteAsync("/veicoli/A1");

        Assert.Empty(await Targhe(await _client.GetAsync("/garage")));
    }

    // --- GET /bollo ---

    [Fact]
    public async Task GetBollo_AutoDieselEMotoDiesel_RestituisceIlTotale()
    {
        await Registra("A1");          // auto diesel: 200 €
        await Registra("M1", "moto");  // moto 125 cc: 40 €

        var risposta = await _client.GetAsync("/bollo");

        Assert.Equal(HttpStatusCode.OK, risposta.StatusCode);
        Assert.Equal(240m, (await Json(risposta)).GetProperty("totale").GetDecimal());
    }

    // --- Garage ---

    [Fact]
    public async Task PostGarage_VeicoloRegistrato_Restituisce200ECompareNelGarage()
    {
        await Registra("A1");

        var risposta = await _client.PostAsync("/garage/A1", null);

        Assert.Equal(HttpStatusCode.OK, risposta.StatusCode);
        Assert.Equal(["A1"], await Targhe(await _client.GetAsync("/garage")));
    }

    [Fact]
    public async Task PostGarage_VeicoloNonRegistrato_Restituisce404()
    {
        var risposta = await _client.PostAsync("/garage/ZZ9", null);

        Assert.Equal(HttpStatusCode.NotFound, risposta.StatusCode);
    }

    [Fact]
    public async Task PostGarage_VeicoloGiaDentro_Restituisce409()
    {
        await Registra("A1");
        await _client.PostAsync("/garage/A1", null);

        var risposta = await _client.PostAsync("/garage/A1", null);

        Assert.Equal(HttpStatusCode.Conflict, risposta.StatusCode);
        Assert.Contains("già presente", (await Json(risposta)).GetProperty("errore").GetString());
    }

    [Fact]
    public async Task PostGarage_GaragePieno_Restituisce409()
    {
        // Capienza 2 (impostata in AvviaApi)
        foreach (var targa in new[] { "A1", "A2", "A3" })
        {
            await Registra(targa);
        }
        await _client.PostAsync("/garage/A1", null);
        await _client.PostAsync("/garage/A2", null);

        var risposta = await _client.PostAsync("/garage/A3", null);

        Assert.Equal(HttpStatusCode.Conflict, risposta.StatusCode);
        Assert.Contains("Garage pieno", (await Json(risposta)).GetProperty("errore").GetString());
    }

    [Fact]
    public async Task DeleteGarage_VeicoloDentro_Restituisce204_AltrimentiFuori404()
    {
        await Registra("A1");
        await _client.PostAsync("/garage/A1", null);

        Assert.Equal(HttpStatusCode.NoContent, (await _client.DeleteAsync("/garage/A1")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.DeleteAsync("/garage/A1")).StatusCode);
    }

    [Fact]
    public async Task PostGarage_DieciRichiesteInsieme_NeEntranoSoloDue()
    {
        // Passo 29 dentro un server web: le richieste arrivano in parallelo e il garage è un singleton
        var targhe = Enumerable.Range(1, 10).Select(i => $"P{i}").ToList();
        foreach (var targa in targhe)
        {
            await Registra(targa);
        }

        var risposte = await Task.WhenAll(targhe.Select(t => _client.PostAsync($"/garage/{t}", null)));

        Assert.Equal(2, risposte.Count(r => r.StatusCode == HttpStatusCode.OK));
        Assert.Equal(8, risposte.Count(r => r.StatusCode == HttpStatusCode.Conflict));
        Assert.Equal(2, (await Targhe(await _client.GetAsync("/garage"))).Count);
    }

    // --- Riavvio ---

    [Fact]
    public async Task Riavvio_IVeicoliRestano_IlGarageSiSvuota()
    {
        await Registra("A1");
        await _client.PostAsync("/garage/A1", null);

        // Una seconda API sullo STESSO file di database: è come riavviare il programma
        using var dopoIlRiavvio = AvviaApi().CreateClient();

        Assert.Equal(["A1"], await Targhe(await dopoIlRiavvio.GetAsync("/veicoli")));   // database: su disco
        Assert.Empty(await Targhe(await dopoIlRiavvio.GetAsync("/garage")));            // garage: in memoria
    }
}
