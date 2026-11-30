using System.Text.Json.Serialization;

namespace Officina.Veicoli;

[JsonPolymorphic(TypeDiscriminatorPropertyName = "$tipo")]
[JsonDerivedType(typeof(Auto), "auto")]
[JsonDerivedType(typeof(Moto), "moto")]
[JsonDerivedType(typeof(AutoElettrica), "autoelettrica")]
[JsonDerivedType(typeof(MotoElettrica), "motoelettrica")]
public abstract class Veicolo : IEquatable<Veicolo>
{
    // Proprietà immutabile: leggibile dall'esterno, modificabile solo nel costruttore
    public string Targa { get; }

    public string Marca { get; set; }

    public int Anno { get; private set; }

    public abstract int NumeroRuote { get; }

    public static int TotaleCreati { get; private set; }

    public Alimentazione Alimentazione { get; }

    // set (non init): un veicolo può cambiare proprietario. Stesso nome del tipo: C# lo permette
    public Proprietario? Proprietario { get; set; }

    // Costruttore
    public Veicolo(string targa, string marca, int anno, Alimentazione alimentazione)
    {
        if (!TargaValida(targa))
        {
            throw new ArgumentException($"Targa non valida: '{targa}'");
        }

        Targa = targa;
        Marca = marca;
        Anno = anno;
        Alimentazione = alimentazione;

        TotaleCreati++;
    }

    // Metodo
    public override string ToString()
    {
        return $"{Marca} ({Anno}) - targa '{Targa}' - numero ruote = {NumeroRuote}";
    }

    public static bool TargaValida(string targa)
    {
        return !string.IsNullOrWhiteSpace(targa)
            && targa.Length >= 2;
    }

    // IEquatable<Veicolo>: la versione TIPIZZATA, preferita da HashSet, Dictionary, List.Contains...
    public bool Equals(Veicolo? altro)
    {
        return altro is not null && Targa == altro.Targa;
    }

    // La versione per object delega a quella tipizzata: la regola sta in un posto solo
    public override bool Equals(object? obj)
    {
        return Equals(obj as Veicolo);
    }

    public override int GetHashCode()
    {
        return Targa.GetHashCode();
    }
}