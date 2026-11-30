namespace Officina.Veicoli;

public class Auto : Veicolo          // Auto eredita da Veicolo
{
    public int NumeroPorte { get; set; }
    public override int NumeroRuote => 4;      // "=>" = proprietà che restituisce sempre 4

    public Auto(string targa, string marca, int anno, int numeroPorte, Alimentazione alimentazione)
        : base(targa, marca, anno, alimentazione)
    {
        NumeroPorte = numeroPorte;
    }

    public override string ToString() => $"{base.ToString()} / Numero porte: {NumeroPorte}";
}