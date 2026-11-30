namespace Officina.Veicoli;

// Record con proprietà: required = obbligatoria alla creazione, init = modificabile SOLO alla creazione (o con "with").
// Il record genera da solo Equals tipizzato (IEquatable<Proprietario>), GetHashCode, ==, != e ToString.
// IComparable invece no: l'ordine lo decido io.
public record Proprietario : IComparable<Proprietario>
{
    public required string Nome { get; init; }
    public required string Cognome { get; init; }
    public string? Telefono { get; init; }   // facoltativo: niente required

    // Proprietà con init "a mano": serve un campo dove salvare il valore validato
    private readonly string _codiceFiscale = "";

    public required string CodiceFiscale
    {
        get => _codiceFiscale;
        init => _codiceFiscale = CodiceFiscaleValido(value)
            ? value.ToUpperInvariant()   // "rssmra..." e "RSSMRA..." diventano lo stesso valore
            : throw new ArgumentException($"Codice fiscale non valido: '{value}'");
    }

    // 16 caratteri, solo lettere e cifre
    public static bool CodiceFiscaleValido(string codice) =>
        codice is { Length: 16 } && codice.All(char.IsLetterOrDigit);

    // < 0: io vengo prima; 0: pari; > 0: io vengo dopo
    public int CompareTo(Proprietario? altro)
    {
        if (altro is null) return 1;   // convenzione: null viene prima di tutto

        int perCognome = string.Compare(Cognome, altro.Cognome, StringComparison.OrdinalIgnoreCase);
        return perCognome != 0
            ? perCognome
            : string.Compare(Nome, altro.Nome, StringComparison.OrdinalIgnoreCase);   // a parità di cognome
    }
}
