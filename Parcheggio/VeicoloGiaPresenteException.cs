namespace Officina.Parcheggio;

public class VeicoloGiaPresenteException : InvalidOperationException
{
    public string Targa { get; }

    public VeicoloGiaPresenteException(string targa)
        : base($"Veicolo {targa} è già presente nel garage.")
    {
        Targa = targa;
    }
}