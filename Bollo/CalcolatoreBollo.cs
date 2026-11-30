using Officina.Veicoli;

namespace Officina.Bollo;

public static class CalcolatoreBollo
{
    public static decimal Calcola(Veicolo v) => v switch
    {
        { Alimentazione: Alimentazione.Elettrica } => 0m,

        Moto { Cilindrata: > 500 } => 80m,
        Moto => 40m,

        Auto { Alimentazione: Alimentazione.Diesel } => 200m,
        Auto => 150m,

        _ => throw new ArgumentException("Tipo di veicolo non valido")
    };
}