using Officina.Bollo;
using Officina.Veicoli;

namespace Officina.Estensioni;

// Metodi di estensione: classe static, metodi static, "this" sul primo parametro
public static class VeicoloEstensioni
{
    // --- Sul singolo veicolo ---

    public static bool EElettrico(this Veicolo v) => v.Alimentazione == Alimentazione.Elettrica;

    public static decimal Bollo(this Veicolo v) => CalcolatoreBollo.Calcola(v);

    // L'anno arriva da fuori (non DateTime.Now): stesso risultato oggi e fra dieci anni -> test stabili
    public static bool EStorico(this Veicolo v, int annoCorrente) => (annoCorrente - v.Anno) >= 30;

    // --- Sulle sequenze ---

    // Generico: da una List<Moto> escono Moto, non Veicolo.
    // yield return: ogni veicolo viene controllato solo quando qualcuno chiede il prossimo
    public static IEnumerable<T> SoloElettrici<T>(this IEnumerable<T> veicoli) where T : Veicolo
    {
        foreach (var veicolo in veicoli)
        {
            if (veicolo.EElettrico())
            {
                yield return veicolo;
            }
        }
    }

    public static decimal TotaleBollo(this IEnumerable<Veicolo> veicoli)
    {
        decimal totale = 0;
        foreach (var veicolo in veicoli)
        {
            totale += veicolo.Bollo();
        }

        return totale;
    }
}
