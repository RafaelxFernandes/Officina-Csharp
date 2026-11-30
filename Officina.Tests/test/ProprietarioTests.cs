using Officina.Veicoli;

namespace Officina.Tests;

// Nota: required e init si verificano in COMPILAZIONE (CS9035, CS8852): non servono test per quelli
public class ProprietarioTests
{
    private static Proprietario Nuovo(string nome = "Mario", string cognome = "Rossi", string cf = "RSSMRA80A01H501U") =>
        new() { Nome = nome, Cognome = cognome, CodiceFiscale = cf };

    // --- Validazione del codice fiscale ---

    [Fact]
    public void CodiceFiscale_InMinuscolo_SalvatoInMaiuscolo()
    {
        var p = Nuovo(cf: "rssmra80a01h501u");

        Assert.Equal("RSSMRA80A01H501U", p.CodiceFiscale);
    }

    [Theory]
    [InlineData("ABC123")]              // troppo corto
    [InlineData("RSSMRA80A01H501UX")]   // 17 caratteri
    [InlineData("RSSMRA80A01H50!U")]    // carattere non valido
    [InlineData("RSSMRA80A01H50 U")]    // spazio
    [InlineData("")]
    public void CodiceFiscale_NonValido_LanciaArgumentException(string cf)
    {
        Assert.Throws<ArgumentException>(() => Nuovo(cf: cf));
    }

    [Fact]
    public void With_CodiceFiscaleNonValido_LanciaArgumentException()
    {
        var p = Nuovo();

        // with passa dall'init: la validazione vale anche per le copie
        Assert.Throws<ArgumentException>(() => p with { CodiceFiscale = "ABC123" });
    }

    [Fact]
    public void Telefono_NonImpostato_ENull()
    {
        Assert.Null(Nuovo().Telefono);
    }

    // --- Uguaglianza per valore ---

    [Fact]
    public void Equals_StessiDatiCodiceFiscaleInMinuscolo_SonoUguali()
    {
        var a = Nuovo(cf: "RSSMRA80A01H501U");
        var b = Nuovo(cf: "rssmra80a01h501u");

        Assert.Equal(a, b);
        Assert.True(a == b);
        Assert.Equal(a.GetHashCode(), b.GetHashCode());
        Assert.NotSame(a, b);
    }

    [Fact]
    public void With_TelefonoDiverso_CopiaDiversaOriginaleInvariato()
    {
        var originale = Nuovo() with { Telefono = "333" };

        var copia = originale with { Telefono = "347" };

        Assert.NotEqual(originale, copia);
        Assert.Equal("333", originale.Telefono);   // l'originale non è cambiato
        Assert.Equal("347", copia.Telefono);
    }

    [Fact]
    public void GroupBy_ProprietariUgualiMaOggettiDiversi_UnSoloGruppo()
    {
        List<Proprietario> proprietari = [Nuovo(), Nuovo(cf: "rssmra80a01h501u"), Nuovo()];

        Assert.Single(proprietari.GroupBy(p => p));
    }

    // --- Ordinamento: CompareTo ---

    [Fact]
    public void CompareTo_CognomiDiversi_OrdinaPerCognome()
    {
        var bianchi = Nuovo(cognome: "Bianchi");
        var rossi = Nuovo(cognome: "Rossi");

        Assert.True(bianchi.CompareTo(rossi) < 0);   // Bianchi viene prima
        Assert.True(rossi.CompareTo(bianchi) > 0);
    }

    [Fact]
    public void CompareTo_StessoCognome_OrdinaPerNome()
    {
        var anna = Nuovo(nome: "Anna");
        var mario = Nuovo(nome: "Mario");

        Assert.True(anna.CompareTo(mario) < 0);
    }

    [Fact]
    public void CompareTo_StessoNomeECognome_Restituisce0()
    {
        Assert.Equal(0, Nuovo().CompareTo(Nuovo()));
    }

    [Fact]
    public void CompareTo_Null_RestituiscePositivo()
    {
        Assert.True(Nuovo().CompareTo(null) > 0);
    }

    [Fact]
    public void Order_ListaDiProprietari_UsaCompareTo()
    {
        List<Proprietario> proprietari =
        [
            Nuovo(nome: "Mario", cognome: "Rossi"),
            Nuovo(nome: "Laura", cognome: "Bianchi"),
            Nuovo(nome: "Anna", cognome: "Rossi"),
            Nuovo(nome: "Giulia", cognome: "verdi")   // minuscolo: OrdinalIgnoreCase lo mette comunque dopo Rossi
        ];

        var ordinati = proprietari.Order().Select(p => $"{p.Cognome} {p.Nome}");

        Assert.Equal(["Bianchi Laura", "Rossi Anna", "Rossi Mario", "verdi Giulia"], ordinati);
    }
}
