using Officina.Parcheggio;
using Officina.Veicoli;

namespace Officina.Tests;

public class GarageTests
{
    // Metodi di supporto: creano veicoli "qualsiasi" per non ripetere i costruttori in ogni test
    private static Moto NuovaMoto(string targa) => new(targa, "Yamaha", 2020, 600, Alimentazione.Benzina);
    private static Auto NuovaAuto(string targa) => new(targa, "Fiat", 2020, 5, Alimentazione.Benzina);

    // --- Costruttore ---

    [Fact]
    public void Costruttore_NuovoGarage_EVuoto()
    {
        var garage = new Garage<Veicolo>(3);

        Assert.Equal(0, garage.Numero);
        Assert.Empty(garage.Veicoli);
        Assert.Equal(3, garage.CapienzaMassima);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public void Costruttore_CapienzaNonValida_LanciaArgumentOutOfRangeException(int capienza)
    {
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() => new Garage<Veicolo>(capienza));

        Assert.Equal("capienzaMassima", ex.ParamName);   // il nome del parametro, grazie a nameof
        Assert.Equal(capienza, ex.ActualValue);
    }

    // --- Aggiungi ---

    [Fact]
    public void Aggiungi_VeicoloNuovo_AumentaNumero()
    {
        var garage = new Garage<Veicolo>(3);

        garage.Aggiungi(NuovaAuto("A1"));
        garage.Aggiungi(NuovaMoto("M1"));

        Assert.Equal(2, garage.Numero);
    }

    [Fact]
    public void Aggiungi_StessoOggettoDueVolte_LanciaVeicoloGiaPresenteException()
    {
        var garage = new Garage<Veicolo>(3);
        var moto = NuovaMoto("M1");
        garage.Aggiungi(moto);

        var ex = Assert.Throws<VeicoloGiaPresenteException>(() => garage.Aggiungi(moto));

        Assert.Equal("M1", ex.Targa);
        Assert.Equal(1, garage.Numero);   // il garage non è cambiato
    }

    [Fact]
    public void Aggiungi_OggettoNuovoConStessaTarga_LanciaVeicoloGiaPresenteException()
    {
        var garage = new Garage<Veicolo>(3);
        garage.Aggiungi(NuovaMoto("M1"));

        // oggetto diverso, stessa targa -> rifiutato grazie a Equals
        Assert.Throws<VeicoloGiaPresenteException>(() => garage.Aggiungi(NuovaMoto("M1")));
    }

    [Fact]
    public void Aggiungi_GaragePieno_LanciaGaragePienoException()
    {
        var garage = new Garage<Veicolo>(2);
        garage.Aggiungi(NuovaAuto("A1"));
        garage.Aggiungi(NuovaAuto("A2"));

        var ex = Assert.Throws<GaragePienoException>(() => garage.Aggiungi(NuovaAuto("A3")));

        Assert.Equal("A3", ex.Targa);
        Assert.Equal(2, ex.Capienza);
        Assert.Equal(2, garage.Numero);
    }

    [Fact]
    public void Aggiungi_GaragePienoEDuplicato_VinceIlDuplicato()
    {
        // L'ordine dei controlli in Verifica: prima il duplicato, poi la capienza
        var garage = new Garage<Veicolo>(1);
        var moto = NuovaMoto("M1");
        garage.Aggiungi(moto);

        Assert.Throws<VeicoloGiaPresenteException>(() => garage.Aggiungi(moto));
    }

    [Fact]
    public void Aggiungi_EccezioniDelGarage_SonoInvalidOperationException()
    {
        // Entrambe ereditano da InvalidOperationException: un solo catch può prenderle tutte e due
        var garage = new Garage<Veicolo>(1);
        var moto = NuovaMoto("M1");
        garage.Aggiungi(moto);

        Assert.ThrowsAny<InvalidOperationException>(() => garage.Aggiungi(moto));              // duplicato
        Assert.ThrowsAny<InvalidOperationException>(() => garage.Aggiungi(NuovaMoto("M2")));   // pieno
    }

    // --- TryAggiungi ---

    [Fact]
    public void TryAggiungi_VeicoloNuovo_RestituisceTrue()
    {
        var garage = new Garage<Veicolo>(2);

        Assert.True(garage.TryAggiungi(NuovaAuto("A1")));
        Assert.Equal(1, garage.Numero);
    }

    [Fact]
    public void TryAggiungi_Duplicato_RestituisceFalse()
    {
        var garage = new Garage<Veicolo>(2);
        var auto = NuovaAuto("A1");
        garage.TryAggiungi(auto);

        Assert.False(garage.TryAggiungi(auto));
        Assert.Equal(1, garage.Numero);
    }

    [Fact]
    public void TryAggiungi_GaragePieno_RestituisceFalse()
    {
        var garage = new Garage<Veicolo>(1);
        garage.TryAggiungi(NuovaAuto("A1"));

        Assert.False(garage.TryAggiungi(NuovaAuto("A2")));
        Assert.Equal(1, garage.Numero);
    }

    // --- TrovaPerTarga ---

    [Fact]
    public void TrovaPerTarga_TargaPresente_RestituisceIlVeicolo()
    {
        var garage = new Garage<Moto>(2);
        var moto = NuovaMoto("M1");
        garage.Aggiungi(moto);

        Moto? trovata = garage.TrovaPerTarga("M1");   // da un Garage<Moto> esce una Moto?

        Assert.Same(moto, trovata);   // Same = proprio lo stesso oggetto (riferimento)
    }

    [Fact]
    public void TrovaPerTarga_TargaAssente_RestituisceNull()
    {
        var garage = new Garage<Moto>(2);
        garage.Aggiungi(NuovaMoto("M1"));

        Assert.Null(garage.TrovaPerTarga("ZZ"));
    }

    // --- Generics ---

    [Fact]
    public void GarageMoto_AccettaMotoElettrica()
    {
        var garage = new Garage<Moto>(2);

        garage.Aggiungi(new MotoElettrica("ME1", "E-Yamaha", 2030, 500, 50));   // MotoElettrica è una Moto

        Assert.Equal(1, garage.Numero);
    }

    [Fact]
    public void Rimuovi_TargaPresente_RestituisceTrueEDiminuisceNumero()
    {
        var garage = new Garage<Auto>(2);

        garage.Aggiungi(NuovaAuto("AB123CD"));

        var risultato = garage.Rimuovi("AB123CD");

        Assert.True(risultato);
        Assert.Equal(0, garage.Numero);
    }

    [Fact]
    public void Rimuovi_TargaAssente_RestituisceFalse()
    {
        var garage = new Garage<Auto>(2);

        var risultato = garage.Rimuovi("AB123CD");

        Assert.False(risultato);
    }

    [Fact]
    public void Rimuovi_DaGaragePieno_PermetteNuovaAggiunta()
    {
        var garage = new Garage<Auto>(1);
        var primaAuto = NuovaAuto("AB123CD");
        var secondaAuto = NuovaAuto("EF456GH");

        garage.Aggiungi(primaAuto);

        garage.Rimuovi("AB123CD");

        garage.Aggiungi(secondaAuto);

        Assert.Equal(1, garage.Numero);
        Assert.Same(secondaAuto, garage.TrovaPerTarga("EF456GH"));
    }

    // --- Cerca (Passo 21) ---

    [Fact]
    public void Cerca_RestituisceSoloIVeicoliCheRispettanoLaCondizione()
    {
        var garage = new Garage<Moto>(3);
        garage.Aggiungi(new Moto("M1", "Yamaha", 2020, 200, Alimentazione.Benzina));
        garage.Aggiungi(new Moto("M2", "Ducati", 2020, 900, Alimentazione.Benzina));
        garage.Aggiungi(new Moto("M3", "Honda", 2020, 750, Alimentazione.Benzina));

        var grosse = garage.Cerca(m => m.Cilindrata > 500);   // la condizione la passa il test

        Assert.Equal(["M2", "M3"], grosse.Select(m => m.Targa).Order());
    }

    // --- Eventi (Passo 21) ---
    // Schema: mi iscrivo con una lambda che SALVA quello che riceve, poi controllo cosa ha salvato

    [Fact]
    public void VeicoloEntrato_Aggiungi_LanciatoUnaVoltaConLoStessoVeicolo()
    {
        var garage = new Garage<Moto>(2);
        var moto = NuovaMoto("M1");
        var ricevute = new List<Moto>();
        garage.VeicoloEntrato += v => ricevute.Add(v);

        garage.Aggiungi(moto);

        var ricevuta = Assert.Single(ricevute);   // una sola volta
        Assert.Same(moto, ricevuta);              // proprio quell'oggetto
    }

    [Fact]
    public void VeicoloEntrato_TryAggiungi_LanciatoAncheDaQui()
    {
        var garage = new Garage<Moto>(2);
        var moto = NuovaMoto("M1");
        Moto? ricevuta = null;
        garage.VeicoloEntrato += v => ricevuta = v;

        garage.TryAggiungi(moto);

        Assert.Same(moto, ricevuta);
    }

    [Fact]
    public void VeicoloEntrato_VeicoloRifiutato_NonVieneLanciato()
    {
        var garage = new Garage<Moto>(1);
        garage.Aggiungi(NuovaMoto("M1"));
        int entrate = 0;
        garage.VeicoloEntrato += v => entrate++;   // iscritto DOPO il primo: conta solo i successivi

        garage.TryAggiungi(NuovaMoto("M2"));   // pieno
        garage.TryAggiungi(NuovaMoto("M1"));   // duplicato

        Assert.Equal(0, entrate);
    }

    [Fact]
    public void VeicoloRifiutato_TryAggiungiGaragePieno_LanciatoConMotivoCheContieneLaTarga()
    {
        var garage = new Garage<Moto>(1);
        garage.Aggiungi(NuovaMoto("M1"));
        var moto = NuovaMoto("M2");
        Moto? rifiutata = null;
        string? motivo = null;
        garage.VeicoloRifiutato += (v, m) => { rifiutata = v; motivo = m; };   // lambda con più istruzioni: { ... }

        garage.TryAggiungi(moto);

        Assert.Same(moto, rifiutata);
        Assert.NotNull(motivo);
        Assert.Contains("M2", motivo);
    }

    [Fact]
    public void VeicoloRifiutato_Aggiungi_LanciatoPrimaDellEccezione()
    {
        var garage = new Garage<Moto>(1);
        var moto = NuovaMoto("M1");
        garage.Aggiungi(moto);
        int rifiuti = 0;
        garage.VeicoloRifiutato += (v, m) => rifiuti++;

        Assert.Throws<VeicoloGiaPresenteException>(() => garage.Aggiungi(moto));
        Assert.Equal(1, rifiuti);   // l'evento è partito anche se poi è stata lanciata l'eccezione
    }

    [Fact]
    public void VeicoloUscito_Rimuovi_LanciatoConIlVeicoloGiusto()
    {
        var garage = new Garage<Moto>(2);
        var moto = NuovaMoto("M1");
        garage.Aggiungi(moto);
        Moto? uscita = null;
        garage.VeicoloUscito += v => uscita = v;

        garage.Rimuovi("M1");

        Assert.Same(moto, uscita);
    }

    [Fact]
    public void VeicoloUscito_TargaAssente_NonVieneLanciato()
    {
        var garage = new Garage<Moto>(2);
        bool lanciato = false;
        garage.VeicoloUscito += v => lanciato = true;

        garage.Rimuovi("ZZ");

        Assert.False(lanciato);
    }

    // --- Thread-safety (Passo 29) ---

    [Fact]
    public async Task TryAggiungi_2000InParallelo_EntranoEsattamenteICapienzaMassima()
    {
        var garage = new Garage<Veicolo>(500);
        int accettati = 0;
        int eccezioni = 0;

        await Task.WhenAll(Enumerable.Range(0, 2000).Select(i => Task.Run(() =>
        {
            try
            {
                if (garage.TryAggiungi(NuovaAuto($"T{i}")))
                {
                    Interlocked.Increment(ref accettati);
                }
            }
            catch (Exception)
            {
                Interlocked.Increment(ref eccezioni);
            }
        })));

        Assert.Equal(500, garage.Numero);
        Assert.Equal(500, accettati);   // nessun "true" a vuoto
        Assert.Equal(0, eccezioni);     // nessun dizionario rovinato
    }

    [Fact]
    public async Task Aggiungi_StessaTargaInParallelo_EntraUnoSolo()
    {
        var garage = new Garage<Veicolo>(10);
        int entrati = 0;
        int giaPresenti = 0;

        await Task.WhenAll(Enumerable.Range(0, 100).Select(_ => Task.Run(() =>
        {
            try
            {
                garage.Aggiungi(NuovaAuto("A1"));
                Interlocked.Increment(ref entrati);
            }
            catch (VeicoloGiaPresenteException)
            {
                Interlocked.Increment(ref giaPresenti);
            }
        })));

        Assert.Equal(1, entrati);
        Assert.Equal(99, giaPresenti);
        Assert.Equal(1, garage.Numero);
    }

    [Fact]
    public async Task Rimuovi_InParallelo_OgniVeicoloEsceUnaVoltaSola()
    {
        var garage = new Garage<Veicolo>(100);
        for (int i = 0; i < 100; i++)
        {
            garage.Aggiungi(NuovaAuto($"T{i}"));
        }
        int uscite = 0;
        garage.VeicoloUscito += v => Interlocked.Increment(ref uscite);

        // Ogni targa viene rimossa da DUE thread: solo uno dei due deve riuscirci
        await Task.WhenAll(Enumerable.Range(0, 200).Select(i => Task.Run(() => garage.Rimuovi($"T{i % 100}"))));

        Assert.Equal(0, garage.Numero);
        Assert.Equal(100, uscite);
    }

    [Fact]
    public void Veicoli_RestituisceUnaCopia_NonCambiaSeIlGarageCambia()
    {
        var garage = new Garage<Veicolo>(3);
        garage.Aggiungi(NuovaAuto("A1"));

        var fotografia = garage.Veicoli;
        garage.Aggiungi(NuovaAuto("A2"));

        Assert.Single(fotografia);   // la copia è stata fatta prima della seconda aggiunta
        Assert.Equal(2, garage.Numero);
    }

    [Fact]
    public void Eventi_LanciatiFuoriDalLock_UnIscrittoPuoUsareIlGarageDaUnAltroThread()
    {
        // Se l'evento partisse DENTRO il lock, l'altro thread resterebbe bloccato ad aspettare
        // il lock tenuto da questo thread, che a sua volta aspetta l'altro: un "deadlock"
        var garage = new Garage<Veicolo>(3);
        bool altroThreadHaRisposto = false;

        garage.VeicoloEntrato += v =>
        {
            var lettura = Task.Run(() => garage.Numero);    // un ALTRO thread usa il garage
            altroThreadHaRisposto = lettura.Wait(1000);     // aspetto al massimo 1 secondo
        };

        garage.Aggiungi(NuovaAuto("A1"));

        Assert.True(altroThreadHaRisposto);
    }

    [Fact]
    public void Eventi_NessunIscritto_IlGarageFunzionaLoStesso()
    {
        // Nessun +=: gli eventi valgono null. Senza "?.Invoke" qui ci sarebbe una NullReferenceException
        var garage = new Garage<Moto>(1);

        garage.Aggiungi(NuovaMoto("M1"));        // VeicoloEntrato
        garage.TryAggiungi(NuovaMoto("M2"));     // VeicoloRifiutato
        garage.Rimuovi("M1");                    // VeicoloUscito

        Assert.Equal(0, garage.Numero);
    }
}
