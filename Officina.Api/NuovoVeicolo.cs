using Officina.Veicoli;

namespace Officina.Api;

// Il CONTRATTO di POST /veicoli: quello che il client manda nel corpo della richiesta.
// Un record piatto e semplice, separato dalle classi del dominio (Auto, Moto, ...):
//   { "tipo": "auto", "targa": "A1", "marca": "Fiat", "anno": 2025, "alimentazione": "Diesel", "numeroPorte": 5 }
// Le proprietà int? sono facoltative: ogni tipo usa solo quelle che gli servono.
public record NuovoVeicolo(
    string Tipo,
    string Targa,
    string Marca,
    int Anno,
    Alimentazione? Alimentazione,
    int? NumeroPorte,
    int? Cilindrata,
    int? LivelloBatteria)
{
    // Crea il veicolo giusto in base a "tipo" (switch, Passo 13).
    // Lancia ArgumentException se i dati non vanno bene: l'endpoint la trasforma in 400 Bad Request
    public Veicolo Crea() => Tipo?.ToLowerInvariant() switch
    {
        "auto" => new Auto(Targa, Marca, Anno, NumeroPorte ?? 5, AlimentazioneObbligatoria()),
        "moto" => new Moto(Targa, Marca, Anno, Cilindrata ?? 125, AlimentazioneObbligatoria()),
        "autoelettrica" => new AutoElettrica(Targa, Marca, Anno, NumeroPorte ?? 5, LivelloBatteria ?? 0),
        "motoelettrica" => new MotoElettrica(Targa, Marca, Anno, Cilindrata ?? 125, LivelloBatteria ?? 0),
        _ => throw new ArgumentException(
            $"Tipo sconosciuto: '{Tipo}'. Valori ammessi: auto, moto, autoelettrica, motoelettrica.")
    };

    // Per auto e moto termiche l'alimentazione va indicata (le elettriche sono sempre Elettrica).
    // "?? throw": se il valore a sinistra è null, lancia l'eccezione
    private Alimentazione AlimentazioneObbligatoria() =>
        Alimentazione ?? throw new ArgumentException($"Per il tipo '{Tipo}' serve \"alimentazione\".");
}
