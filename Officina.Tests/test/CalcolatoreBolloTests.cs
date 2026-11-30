using Officina.Bollo;
using Officina.Veicoli;

namespace Officina.Tests;

public class CalcolatoreBolloTests
{
    // --- Regola 1: qualsiasi veicolo elettrico -> 0 € ---

    [Fact]
    public void Calcola_AutoElettrica_Restituisce0()
    {
        var auto = new AutoElettrica("AE1", "Tesla", 2030, 5, 50);
        Assert.Equal(0m, CalcolatoreBollo.Calcola(auto));
    }

    [Fact]
    public void Calcola_MotoElettricaGrossaCilindrata_Restituisce0()
    {
        // Verifica l'ORDINE dei casi: è una Moto con cilindrata > 500,
        // ma la regola "elettrico" viene prima e deve vincere
        var moto = new MotoElettrica("ME1", "E-Yamaha", 2035, 5000, 50);
        Assert.Equal(0m, CalcolatoreBollo.Calcola(moto));
    }

    // --- Regola 2: moto con cilindrata oltre 500 -> 80 € ---

    [Fact]
    public void Calcola_MotoOltre500_Restituisce80()
    {
        var moto = new Moto("M1", "Ducati", 2025, 900, Alimentazione.Benzina);
        Assert.Equal(80m, CalcolatoreBollo.Calcola(moto));
    }

    // --- Regola 3: altre moto -> 40 € ---

    [Fact]
    public void Calcola_MotoPiccola_Restituisce40()
    {
        var moto = new Moto("M1", "Yamaha", 1990, 200, Alimentazione.Benzina);
        Assert.Equal(40m, CalcolatoreBollo.Calcola(moto));
    }

    [Fact]
    public void Calcola_MotoEsattamente500_Restituisce40()
    {
        // Caso limite: la regola è "> 500", quindi 500 NON paga 80
        var moto = new Moto("M1", "Honda", 2020, 500, Alimentazione.Benzina);
        Assert.Equal(40m, CalcolatoreBollo.Calcola(moto));
    }

    // --- Regola 4: auto diesel -> 200 € ---

    [Fact]
    public void Calcola_AutoDiesel_Restituisce200()
    {
        var auto = new Auto("A1", "Fiat", 2025, 5, Alimentazione.Diesel);
        Assert.Equal(200m, CalcolatoreBollo.Calcola(auto));
    }

    // --- Regola 5: altre auto -> 150 € ---

    [Theory]
    [InlineData(Alimentazione.Benzina)]   // gli enum sono costanti: in InlineData si possono usare
    [InlineData(Alimentazione.Gpl)]
    public void Calcola_AutoNonDiesel_Restituisce150(Alimentazione alimentazione)
    {
        var auto = new Auto("A1", "Fiat", 2025, 5, alimentazione);
        Assert.Equal(150m, CalcolatoreBollo.Calcola(auto));
    }
}
