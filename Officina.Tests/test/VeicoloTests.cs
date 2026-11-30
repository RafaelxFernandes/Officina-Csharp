using Officina.Veicoli;

namespace Officina.Tests;

public class VeicoloTests
{
    // --- Validazione della targa nel costruttore ---

    [Theory]
    [InlineData("X")]      // troppo corta
    [InlineData(null)]     // null
    [InlineData("   ")]    // solo spazi
    [InlineData("")]       // vuota
    public void Costruttore_TargaNonValida_LanciaArgumentException(string? targa)
    {
        // "!" = so che può essere null, è proprio il caso che voglio testare
        Assert.Throws<ArgumentException>(() => new Auto(targa!, "Panda", 2010, 5, Alimentazione.Benzina));
    }

    [Fact]
    public void Costruttore_TargaValida_AssegnaLeProprieta()
    {
        var auto = new Auto("AB123CD", "Fiat", 2020, 5, Alimentazione.Diesel);

        Assert.Equal("AB123CD", auto.Targa);
        Assert.Equal("Fiat", auto.Marca);
        Assert.Equal(2020, auto.Anno);
        Assert.Equal(Alimentazione.Diesel, auto.Alimentazione);
    }

    [Theory]
    [InlineData("A1")]         // il minimo: 2 caratteri
    [InlineData("AB123CD")]    // formato auto
    [InlineData("AB12345")]    // formato moto
    public void TargaValida_TargheCorrette_RestituisceTrue(string targa)
    {
        Assert.True(Veicolo.TargaValida(targa));
    }

    [Theory]
    [InlineData("X")]
    [InlineData("")]
    [InlineData("   ")]
    public void TargaValida_TargheSbagliate_RestituisceFalse(string targa)
    {
        Assert.False(Veicolo.TargaValida(targa));
    }

    // --- Proprietà calcolate dalle classi figlie ---

    [Fact]
    public void NumeroRuote_Auto_Restituisce4()
    {
        Veicolo v = new Auto("A1", "Fiat", 2020, 5, Alimentazione.Benzina);   // polimorfismo: tipo Veicolo
        Assert.Equal(4, v.NumeroRuote);
    }

    [Fact]
    public void NumeroRuote_Moto_Restituisce2()
    {
        Veicolo v = new Moto("M1", "Yamaha", 2020, 600, Alimentazione.Benzina);
        Assert.Equal(2, v.NumeroRuote);
    }

    [Fact]
    public void Alimentazione_VeicoliElettrici_SonoSempreElettrici()
    {
        var auto = new AutoElettrica("AE1", "Tesla", 2030, 5, 50);
        var moto = new MotoElettrica("ME1", "E-Yamaha", 2030, 500, 50);

        Assert.Equal(Alimentazione.Elettrica, auto.Alimentazione);
        Assert.Equal(Alimentazione.Elettrica, moto.Alimentazione);
    }

    // --- Uguaglianza (Passo 12) ---

    [Fact]
    public void Equals_StessaTarga_RestituisceTrue()
    {
        var a = new Moto("M1", "Yamaha", 1990, 200, Alimentazione.Benzina);
        var b = new Moto("M1", "Ducati", 2025, 900, Alimentazione.Benzina);

        Assert.True(a.Equals(b));
        Assert.Equal(a.GetHashCode(), b.GetHashCode());   // uguali -> stesso hash, sempre
    }

    [Fact]
    public void Equals_TargheDiverse_RestituisceFalse()
    {
        var a = new Moto("M1", "Yamaha", 1990, 200, Alimentazione.Benzina);
        var b = new Moto("M2", "Yamaha", 1990, 200, Alimentazione.Benzina);

        Assert.False(a.Equals(b));
    }

    [Fact]
    public void OperatoreUguale_StessaTarga_ConfrontaIRiferimenti()
    {
        var a = new Moto("M1", "Yamaha", 1990, 200, Alimentazione.Benzina);
        var b = new Moto("M1", "Yamaha", 1990, 200, Alimentazione.Benzina);

        Assert.False(a == b);   // == non è stato ridefinito: oggetti diversi -> false
    }

    // --- IEquatable<Veicolo> e Proprietario (Passo 25) ---

    [Fact]
    public void IEquatable_StessaTarga_RestituisceTrue()
    {
        IEquatable<Veicolo> a = new Moto("M1", "Yamaha", 1990, 200, Alimentazione.Benzina);
        var b = new Auto("M1", "Fiat", 2020, 5, Alimentazione.Diesel);   // tipo diverso, stessa targa

        Assert.True(a.Equals(b));
    }

    [Fact]
    public void Equals_Null_RestituisceFalse()
    {
        var moto = new Moto("M1", "Yamaha", 1990, 200, Alimentazione.Benzina);

        Assert.False(moto.Equals((Veicolo?)null));   // versione tipizzata
        Assert.False(moto.Equals((object?)null));    // versione object
    }

    [Fact]
    public void Proprietario_NuovoVeicolo_ENull()
    {
        var auto = new Auto("A1", "Fiat", 2020, 5, Alimentazione.Benzina);

        Assert.Null(auto.Proprietario);
    }

    [Fact]
    public void Proprietario_PuoCambiare()
    {
        var auto = new Auto("A1", "Fiat", 2020, 5, Alimentazione.Benzina);
        var primo = new Proprietario { Nome = "Mario", Cognome = "Rossi", CodiceFiscale = "RSSMRA80A01H501U" };
        var secondo = new Proprietario { Nome = "Laura", Cognome = "Bianchi", CodiceFiscale = "BNCLRA85C41F205X" };

        auto.Proprietario = primo;
        auto.Proprietario = secondo;   // set, non init: si può cambiare

        Assert.Same(secondo, auto.Proprietario);
    }
}
