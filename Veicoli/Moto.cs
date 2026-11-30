namespace Officina.Veicoli;

public class Moto : Veicolo
{
    public int Cilindrata { get; set; }
    public override int NumeroRuote => 2;

    public Moto(string targa, string marca, int anno, int cilindrata, Alimentazione alimentazione)
        : base(targa, marca, anno, alimentazione)
    {
        Cilindrata = cilindrata;
    }

    public override string ToString() => $"{base.ToString()} / Cilindrata: {Cilindrata}cc";
}