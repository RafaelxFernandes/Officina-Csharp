using System.Runtime.CompilerServices;

namespace Officina.Ricarica;

public class Batteria
{
    public int Livello { get; private set; }

    public Batteria(int livelloIniziale)
    {
        // Passo 30: le prove con l'API hanno trovato una batteria al 150%. Guard clause (Passo 9):
        // ArgumentOutOfRangeException è una ArgumentException, quindi l'API risponde 400
        if (livelloIniziale is < 0 or > 100)
        {
            throw new ArgumentOutOfRangeException(
                nameof(livelloIniziale),
                livelloIniziale,
                "Il livello della batteria deve essere tra 0 e 100.");
        }

        Livello = livelloIniziale;
    }

    public string Ricarica()
    {
        var precedente = Livello;
        if (precedente == 100) return " > Già carica!";

        Livello = 100;
        return RicaricaMessaggio(precedente);
    }

    // Async + yield: aspetta uno scatto, consegna il nuovo livello, aspetta il prossimo...
    // [EnumeratorCancellation] fa arrivare qui anche il token passato con .WithCancellation(...)
    public async IAsyncEnumerable<int> RicaricaProgressivaAsync(
        [EnumeratorCancellation] CancellationToken token = default)
    {
        // L'UNICO ciclo di ricarica del programma. Se è già a 100 non entra: sequenza vuota
        while (Livello < 100)
        {
            await Task.Delay(200, token);
            Livello = Math.Min(Livello + 10, 100);
            yield return Livello;
        }
    }

    // Stessa ricarica, ma chi chiama vuole solo il risultato finale: scorro tutti gli scatti senza guardarli
    public async Task<string> RicaricaAsync(CancellationToken token = default)
    {
        var precedente = Livello;
        if (precedente == 100) return " > Già carica!";

        await foreach (var _ in RicaricaProgressivaAsync(token))
        {
            // niente da fare: mi interessa solo arrivare in fondo
        }

        return RicaricaMessaggio(precedente);
    }

    private string RicaricaMessaggio(int precedente)
    {
        return $" > Livello batteria attuale = {precedente}%. Ricaricando...\n > Ricarica completata: {Livello}%";
    }
}
