using Officina.Estensioni;
using Officina.Veicoli;

namespace Officina.Tests;

public class VeicoloEstensioniTests
{
    private static Auto NuovaAuto(string targa, Alimentazione alimentazione = Alimentazione.Benzina, int anno = 2020) =>
        new(targa, "Fiat", anno, 5, alimentazione);

    // --- EElettrico ---

    [Fact]
    public void EElettrico_VeicoliElettrici_RestituisceTrue()
    {
        Assert.True(new AutoElettrica("AE1", "Tesla", 2030, 5, 50).EElettrico());
        Assert.True(new MotoElettrica("ME1", "E-Yamaha", 2030, 500, 50).EElettrico());
    }

    [Theory]
    [InlineData(Alimentazione.Benzina)]
    [InlineData(Alimentazione.Diesel)]
    [InlineData(Alimentazione.Gpl)]
    public void EElettrico_NonElettrici_RestituisceFalse(Alimentazione alimentazione)
    {
        Assert.False(NuovaAuto("A1", alimentazione).EElettrico());
    }

    // --- Bollo ---

    [Fact]
    public void Bollo_DelegaACalcolatoreBollo()
    {
        Assert.Equal(200m, NuovaAuto("A1", Alimentazione.Diesel).Bollo());
    }

    // --- EStorico: il confine dei 30 anni ---

    [Theory]
    [InlineData(1990, true)]    // 36 anni
    [InlineData(1996, true)]    // esattamente 30: già storico
    [InlineData(1997, false)]   // 29 anni
    [InlineData(2026, false)]   // nuovo
    public void EStorico_ConfineDei30Anni(int anno, bool atteso)
    {
        var auto = NuovaAuto("A1", anno: anno);   // argomento con nome: salto "alimentazione"

        Assert.Equal(atteso, auto.EStorico(2026));
    }

    // --- SoloElettrici ---

    [Fact]
    public void SoloElettrici_ListaMista_RestituisceSoloElettriciNellOrdineOriginale()
    {
        List<Veicolo> veicoli =
        [
            new MotoElettrica("ME1", "E-Yamaha", 2030, 500, 50),
            NuovaAuto("A1"),
            new AutoElettrica("AE1", "Tesla", 2030, 5, 50),
            NuovaAuto("A2", Alimentazione.Diesel)
        ];

        var targhe = veicoli.SoloElettrici().Select(v => v.Targa);

        Assert.Equal(["ME1", "AE1"], targhe);
    }

    [Fact]
    public void SoloElettrici_ListaDiMoto_RestituisceMoto()
    {
        List<Moto> moto =
        [
            new Moto("M1", "Yamaha", 2020, 200, Alimentazione.Benzina),
            new MotoElettrica("ME1", "E-Yamaha", 2030, 500, 50)
        ];

        IEnumerable<Moto> elettriche = moto.SoloElettrici();   // T = Moto: niente cast

        Assert.Equal(500, Assert.Single(elettriche).Cilindrata);   // Cilindrata accessibile direttamente
    }

    [Fact]
    public void SoloElettrici_NessunElettrico_RestituisceSequenzaVuota()
    {
        List<Veicolo> veicoli = [NuovaAuto("A1"), NuovaAuto("A2")];

        Assert.Empty(veicoli.SoloElettrici());
    }

    [Fact]
    public void SoloElettrici_EPigro_NonControllaNullaFinoAlForeach()
    {
        int controllati = 0;
        List<Veicolo> veicoli = [NuovaAuto("A1"), new AutoElettrica("AE1", "Tesla", 2030, 5, 50), NuovaAuto("A2")];
        var conContatore = veicoli.Select(v => { controllati++; return v; });   // conta ogni elemento richiesto

        var elettrici = conContatore.SoloElettrici();
        Assert.Equal(0, controllati);   // query scritta, ma non eseguita

        elettrici.First();
        Assert.Equal(2, controllati);   // A1 (scartata) + AE1 (trovata): A2 non è mai stata guardata
    }

    // --- TotaleBollo ---

    [Fact]
    public void TotaleBollo_ListaVuota_Restituisce0()
    {
        List<Veicolo> vuota = [];

        Assert.Equal(0m, vuota.TotaleBollo());
    }

    [Fact]
    public void TotaleBollo_ListaNota_RestituisceLaSomma()
    {
        List<Veicolo> veicoli =
        [
            NuovaAuto("A1", Alimentazione.Diesel),                       // 200
            new Moto("M1", "Ducati", 2025, 900, Alimentazione.Benzina),  //  80
            new AutoElettrica("AE1", "Tesla", 2030, 5, 50)               //   0
        ];

        Assert.Equal(280m, veicoli.TotaleBollo());
    }
}
