using Officina.Veicoli;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Officina.Archivio;

public class ArchivioVeicoli : IArchivioVeicoli
{
    public string Percorso { get; }

    private static readonly JsonSerializerOptions Opzioni = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public ArchivioVeicoli(string percorso)
    {
        Percorso = percorso;
    }

    public async Task SalvaAsync(IEnumerable<Veicolo> veicoli)
    {
        string json = JsonSerializer.Serialize(veicoli, Opzioni);
        await File.WriteAllTextAsync(Percorso, json);
    }

    public async Task<List<Veicolo>> CaricaAsync()
    {
        if (!File.Exists(Percorso)) return [];
        
        string testo = await File.ReadAllTextAsync(Percorso);
        List<Veicolo> veicoli = JsonSerializer.Deserialize<List<Veicolo>>(testo, Opzioni) ?? [];
        return veicoli;
    }
}