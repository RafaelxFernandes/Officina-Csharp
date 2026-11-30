namespace Officina.Parcheggio;

public class GaragePienoException : InvalidOperationException
{
    public string Targa { get; }
    public int Capienza { get; }

    public GaragePienoException(string targa, int capienza)
        : base($"Garage pieno (capienza {capienza}): {targa} rifiutato")
    {
        Targa = targa;
        Capienza = capienza;
    }
}