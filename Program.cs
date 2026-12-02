using Officina.Archivio;
using Officina.Bollo;
using Officina.Estensioni;
using Officina.Parcheggio;
using Officina.Ricarica;
using Officina.Servizi;
using Officina.Veicoli;
using Microsoft.Extensions.Configuration;      // GetConnectionString è un metodo di estensione: serve il suo namespace
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.EntityFrameworkCore;
using Officina.Configurazione;
using Officina.Database;


// =====================================================================
// 1. Creazione veicoli
// =====================================================================
// var v = new Veicolo(...);   // ❌ Veicolo è abstract: non si può istanziare

var auto1 = new Auto("A1", "Tuc Tuc", 2025, 2, Alimentazione.Benzina);
var auto2 = new Auto("A2", "Fiat", 2025, 5, Alimentazione.Diesel);
var moto1 = new Moto("M1", "Yamaha", 1990, 200, Alimentazione.Benzina);
var moto2 = new Moto("M2", "Ducati", 2025, 900, Alimentazione.Benzina);
var autoElettrica1 = new AutoElettrica("AE1", "Tesla", 2030, 6, 30);
var motoElettrica1 = new MotoElettrica("ME1", "E-Yamaha", 2035, 5000, 15);

List<Veicolo> veicoli = [auto1, auto2, moto1, moto2, autoElettrica1, motoElettrica1];


// =====================================================================
// 2. Contenitore di dependency injection (Passo 27)
// =====================================================================
var builder = Host.CreateApplicationBuilder(args);   // legge anche appsettings.json e prepara i log

// Fase 1 - REGISTRARE: "quando qualcuno chiede X, ecco come crearlo"
// Passo 30: le registrazioni (opzioni, database, archivio, garage, coda, accettazione) sono in
// Configurazione/ServiziOfficina.cs, condivise con l'API. Prima dei Passi 28-30 erano scritte qui una per una.
// (Passo 27, archivio su file JSON: AddSingleton<IArchivioVeicoli>(sp => new ArchivioVeicoli(...PercorsoArchivio)))
builder.Services.AddOfficina(builder.Configuration);

// Fase 2 - COSTRUIRE: da qui le registrazioni sono chiuse
using var host = builder.Build();

// Fase 3 - CHIEDERE: le sezioni ricevono "servizi" e chiedono quello che serve con GetRequiredService<X>()
IServiceProvider servizi = host.Services;

// Crea il database (il file officina.db e la tabella Veicoli) se non esiste ancora
var fabbricaDb = servizi.GetRequiredService<IDbContextFactory<OfficinaDbContext>>();
await using (var db = await fabbricaDb.CreateDbContextAsync())
{
    await db.Database.EnsureCreatedAsync();
}


// =====================================================================
// 3. Sezioni da eseguire (commenta quelle che non ti servono)
// =====================================================================
MostraRicarica(veicoli);                        // Passi 3-5: polimorfismo e interfacce
await MostraRicaricaAsync();                    // Passo 15:  async
MostraGarage(veicoli, moto1, motoElettrica1);   // Passo 10:  generics
MostraLinq(veicoli);                            // Passo 11:  LINQ
MostraEsecuzioneDifferita();                    // Passo 11:  esecuzione differita
MostraUguaglianza();                            // Passo 12:  Equals, ==, record
MostraBollo(veicoli);                           // Passo 13:  enum e pattern matching
MostraDizionario(veicoli);                      // Passo 18:  Dictionary
await MostraArchivio(veicoli);                  // Passo 19:  JSON su file
await MostraAccettazione(veicoli, servizi);     // Passo 20:  interfacce e dependency injection
MostraEventi();                                 // Passo 21:  delegati, Func/Action ed eventi
MostraEstensioni(veicoli);                      // Passo 22:  metodi di estensione e yield return
await MostraAnnullamento();                     // Passo 23:  CancellationToken
await MostraRicaricaProgressiva();              // Passo 24:  IAsyncEnumerable e await foreach
MostraProprietari(veicoli);                     // Passo 25:  record avanzati, IEquatable, IComparable
MostraHost(servizi);                            // Passo 27:  Generic Host
await MostraDatabase(servizi);                  // Passo 28:  EF Core e SQLite
await MostraConcorrenza(servizi);               // Passo 29:  lock, thread-safety e Channel

// =====================================================================
// 4. Sezioni
// =====================================================================

// --- Passi 3-5: polimorfismo e interfacce ---
static void MostraRicarica(List<Veicolo> veicoli)
{
    Titolo("Veicoli e ricarica");

    foreach (var v in veicoli)
    {
        Console.WriteLine(v);

        if (v is IRicaricabile r)      // "se v è ricaricabile, chiamalo r"
        {
            Console.WriteLine(r.Ricarica());
            Console.WriteLine(r.Ricarica());   // seconda volta: già carica
        }
    }

    Console.WriteLine($"Totale veicoli creati = {Veicolo.TotaleCreati}");
}


// --- Passo 15: async/await, sequenza e parallelo ---
static async Task MostraRicaricaAsync()
{
    Titolo("Ricarica sequenziale");

    // Creo nuovi veicoli elettrici con batteria scarica
    List<Veicolo> elettriciSequenza =
    [
        new AutoElettrica("AE2", "Tesla", 2025, 5, 30),
        new MotoElettrica("ME2", "E-Yamaha", 2025, 500, 15)
    ];

    var cronometro = System.Diagnostics.Stopwatch.StartNew();

    foreach (var v in elettriciSequenza)
    {
        Console.WriteLine(v);

        if (v is IRicaricabile r)
        {
            Console.WriteLine(await r.RicaricaAsync());
        }
    }

    cronometro.Stop();

    Console.WriteLine($"Tempo sequenziale: {cronometro.ElapsedMilliseconds} ms");

    Titolo("Ricarica parallela");

    // Creo ALTRI veicoli nuovi, sempre con batteria scarica
    List<Veicolo> elettriciParallelo =
    [
        new AutoElettrica("AE3", "Tesla", 2025, 5, 30),
        new MotoElettrica("ME3", "E-Yamaha", 2025, 500, 15)
    ];

    var cronometroParallelo =
        System.Diagnostics.Stopwatch.StartNew();

    // Seleziono tutti i veicoli ricaricabili e avvio le ricariche
    var operazioni = elettriciParallelo
        .OfType<IRicaricabile>()
        .Select(r => r.RicaricaAsync())
        .ToList();

    // Aspetto che tutte le ricariche siano terminate
    var risultati = await Task.WhenAll(operazioni);

    cronometroParallelo.Stop();

    // Stampo i risultati
    foreach (var risultato in risultati)
    {
        Console.WriteLine(risultato);
    }

    Console.WriteLine(
        $"Tempo parallelo: {cronometroParallelo.ElapsedMilliseconds} ms"
    );
}


// --- Passo 10: Garage generico ---
static void MostraGarage(List<Veicolo> veicoli, Moto moto, MotoElettrica motoElettrica)
{
    // Garage<Veicolo>: accetta qualsiasi veicolo. Capienza 5 con 6 veicoli -> l'ultimo viene rifiutato
    Titolo("Garage veicoli");
    var garageVeicoli = new Garage<Veicolo>(5);

    foreach (var v in veicoli)
    {
        ProvaAggiungi(garageVeicoli, v);
    }

    StampaGarage("Garage veicoli", garageVeicoli);

    // Garage<Moto>: accetta solo Moto (e figlie, come MotoElettrica)
    Titolo("Garage moto");
    var garageMoto = new Garage<Moto>(2);

    ProvaAggiungi(garageMoto, moto);
    ProvaAggiungi(garageMoto, new Moto(moto.Targa, "Copia", 2000, 125, Alimentazione.Benzina));   // oggetto nuovo, stessa targa -> rifiutato (Equals)
    ProvaAggiungi(garageMoto, motoElettrica);                                                    // MotoElettrica è una Moto -> ok

    StampaGarage("Garage moto", garageMoto);

    // TrovaPerTarga restituisce T? -> da un Garage<Moto> esce una Moto?, quindi Cilindrata è accessibile
    Titolo("Ricerca per targa");
    foreach (var targa in new[] { "M1", "ZZ" })
    {
        var trovata = garageMoto.TrovaPerTarga(targa);

        if (trovata is null)
        {
            Console.WriteLine($"{targa}: non trovata");
        }
        else
        {
            Console.WriteLine($"{targa}: trovata {trovata.Marca}, {trovata.Cilindrata}cc");
        }
    }

    // Passo 14: TryAggiungi non lancia eccezioni, restituisce true/false
    Titolo("TryAggiungi");
    var garagePiccolo = new Garage<Moto>(1);

    bool primo = garagePiccolo.TryAggiungi(moto);              // garage vuoto -> true
    bool duplicato = garagePiccolo.TryAggiungi(moto);          // già presente -> false
    bool pieno = garagePiccolo.TryAggiungi(motoElettrica);     // garage pieno -> false

    Console.WriteLine($"{moto.Targa} (garage vuoto):       {primo}");
    Console.WriteLine($"{moto.Targa} (di nuovo):           {duplicato}");
    Console.WriteLine($"{motoElettrica.Targa} (garage pieno):      {pieno}");
    StampaGarage("Garage piccolo", garagePiccolo);

    // Passo 14: capienza non valida -> il costruttore lancia ArgumentOutOfRangeException
    Titolo("Capienza non valida");
    foreach (var capienza in new[] { 0, -3 })
    {
        try
        {
            var garageSbagliato = new Garage<Moto>(capienza);
            Console.WriteLine($"[KO] capienza {capienza}: garage creato senza errori");
        }
        catch (ArgumentOutOfRangeException ex)
        {
            Console.WriteLine($"[OK] capienza {capienza}: eccezione catturata -> {ex.Message}");
        }
    }
}

// --- Passo 11: LINQ ---
static void MostraLinq(List<Veicolo> veicoli)
{
    // a) filtro
    Titolo("a) Veicoli successivi al 2020");
    var successiviAl2020 = veicoli.Where(v => v.Anno > 2020);
    StampaTutti(successiviAl2020);

    // b) ordinamento su due criteri
    Titolo("b) Ordinati per anno, poi per marca");
    var ordinati = veicoli
        .OrderBy(v => v.Anno)
        .ThenBy(v => v.Marca);   // nel 2025: Ducati, Fiat, Tuc Tuc
    StampaTutti(ordinati);

    // c) trasformazione
    Titolo("c) Solo le targhe");
    Console.WriteLine(ElencoTarghe(veicoli));

    // d) conteggio per tipo
    Titolo("d) Veicoli ricaricabili");
    int ricaricabili = veicoli.OfType<IRicaricabile>().Count();
    Console.WriteLine(ricaricabili);

    // e) massimo: dopo OfType<Moto>() gli elementi sono Moto -> Cilindrata senza "is"
    Titolo("e) Moto con la cilindrata più alta");
    var motoPiuPotente = veicoli
        .OfType<Moto>()
        .MaxBy(m => m.Cilindrata);
    Console.WriteLine(motoPiuPotente);

    // f) media: Average accetta direttamente la lambda, niente Select/ToList
    Titolo("f) Media degli anni");
    double mediaAnni = veicoli.Average(v => v.Anno);
    Console.WriteLine($"{mediaAnni:F1}");   // F1 = una cifra decimale
}

// --- Passo 11: esecuzione differita ---
static void MostraEsecuzioneDifferita()
{
    Titolo("Esecuzione differita: con e senza ToList()");

    List<Veicolo> lista = [new Auto("V1", "Vecchia", 2000, 3, Alimentazione.Benzina)];

    var ricetta = lista.Where(v => v.Anno > 2020);             // NON eseguita: è solo la "ricetta"
    var fotografia = lista.Where(v => v.Anno > 2020).ToList(); // eseguita SUBITO: lista "congelata"

    lista.Add(new Auto("N1", "Nuova", 2026, 5, Alimentazione.Benzina));   // aggiunta DOPO aver scritto le query

    Console.WriteLine($"Senza ToList: {ElencoTarghe(ricetta)}");     // eseguita adesso -> vede N1
    Console.WriteLine($"Con ToList:   {ElencoTarghe(fotografia)}");  // fotografia di prima -> vuota
}

// --- Passo 12: Equals, == e record ---
static void MostraUguaglianza()
{
    // Classe con Equals ridefinito: Equals confronta la targa, == confronta ancora i riferimenti
    Titolo("Classe: Equals e ==");

    var moto1 = new Moto("M1", "Yamaha", 1990, 200, Alimentazione.Benzina);
    var moto2 = new Moto("M1", "Ducati", 2025, 900, Alimentazione.Benzina);

    Console.WriteLine($"{moto1.Targa} Equals {moto2.Targa}? {moto1.Equals(moto2)}");
    Console.WriteLine($"{moto1.Targa} == {moto2.Targa}? {moto1 == moto2}");

    var insieme = new HashSet<Veicolo> { moto1, moto2 };   // la seconda è "uguale" alla prima -> non viene aggiunta
    Console.WriteLine($"Elementi nell'HashSet dopo aver aggiunto le due moto: {insieme.Count}");

    // Record: Equals e == confrontano i valori, ToString e "with" sono già pronti
    Titolo("Record: Equals, == e with");

    var p1 = new Proprietario { Nome = "Mario", Cognome = "Rossi", CodiceFiscale = "RSSMRA80A01H501U" };
    var p2 = new Proprietario { Nome = "Mario", Cognome = "Rossi", CodiceFiscale = "RSSMRA80A01H501U" };

    Console.WriteLine($"p1 == p2? {p1 == p2}");
    Console.WriteLine($"p1 Equals p2? {p1.Equals(p2)}");

    var p3 = p1 with { Nome = "Pippo" };   // copia di p1 con il Nome cambiato
    Console.WriteLine($"p1: {p1}");
    Console.WriteLine($"p3: {p3}");
}

// --- Passo 13: enum e switch con pattern matching ---
static void MostraBollo(List<Veicolo> veicoli)
{
    // Per ogni veicolo: targa, alimentazione, bollo
    // ",-5" = allinea a sinistra in 5 caratteri, ",4" = allinea a destra in 4 -> colonne ordinate
    Titolo("Bollo per veicolo");
    foreach (var v in veicoli)
    {
        Console.WriteLine($"  {v.Targa,-5} {v.Alimentazione,-10} {CalcolatoreBollo.Calcola(v),4} €");
    }

    // Totale: Sum, come Average, accetta direttamente la lambda
    decimal totale = veicoli.Sum(v => CalcolatoreBollo.Calcola(v));
    Console.WriteLine($"  Totale: {totale} €");

    // Un gruppo per ogni alimentazione PRESENTE nella lista
    Titolo("Veicoli per alimentazione (GroupBy)");
    var gruppi = veicoli
        .GroupBy(v => v.Alimentazione)   // chiave del gruppo = alimentazione
        .OrderBy(g => g.Key);

    foreach (var gruppo in gruppi)
    {
        // un gruppo è a sua volta una sequenza di veicoli: Count() e Select() funzionano anche qui
        var targhe = string.Join(", ", gruppo.Select(v => v.Targa));
        Console.WriteLine($"  {gruppo.Key,-10} {gruppo.Count()} ({targhe})");
    }

    // TUTTI i valori dell'enum, anche quelli senza veicoli
    Titolo("Veicoli per alimentazione (Enum.GetValues)");
    foreach (var alimentazione in Enum.GetValues<Alimentazione>())
    {
        int quanti = veicoli.Count(v => v.Alimentazione == alimentazione);
        Console.WriteLine($"  {alimentazione,-10} {quanti}");
    }
}

// --- Passo 18: Dictionary ---
static void MostraDizionario(List<Veicolo> veicoli)
{
    Titolo("Dizionario: targa -> veicolo");

    // chiave = Targa, valore = il veicolo stesso
    Dictionary<string, Veicolo> dictVeicoli = veicoli.ToDictionary(v => v.Targa);

    // Ricerca di una targa presente
    if (dictVeicoli.TryGetValue("A1", out var veicolo))
    {
        Console.WriteLine($"Trovato: {veicolo}");
    }
    else
    {
        Console.WriteLine("Veicolo non trovato");
    }

    // Ricerca di una targa assente
    if (dictVeicoli.TryGetValue("ZZ", out var veicoloAssente))
    {
        Console.WriteLine($"Trovato: {veicoloAssente}");
    }
    else
    {
        Console.WriteLine("Targa ZZ: non trovata");
    }

    Titolo("Totale bollo per alimentazione");

    // 1. Raggruppo i veicoli per alimentazione
    // 2. Calcolo la somma del bollo per ogni gruppo
    // 3. Converto i risultati in un dizionario
    Dictionary<Alimentazione, decimal> bolliPerAlimentazione = dictVeicoli.Values
        .GroupBy(v => v.Alimentazione)
        .ToDictionary(
            gruppo => gruppo.Key,
            gruppo => gruppo.Sum(v => CalcolatoreBollo.Calcola(v))
        );

    foreach (var (alimentazione, totale) in bolliPerAlimentazione.OrderBy(c => c.Key))
    {
        Console.WriteLine($"  {alimentazione,-10} {totale} €");
    }

    Titolo("Eccezione: chiave inesistente");

    try
    {
        var risultato = dictVeicoli["ZZ"];
        Console.WriteLine(risultato);
    }
    catch (KeyNotFoundException ex)
    {
        Console.WriteLine($"Eccezione catturata: {ex.GetType().Name}");
        Console.WriteLine(ex.Message);
    }


    Titolo("Eccezione: chiave duplicata");

    try
    {
        dictVeicoli.Add("A1", new Auto("A1", "Duplicata", 2025, 2, Alimentazione.Benzina));
    }
    catch (ArgumentException ex)
    {
        Console.WriteLine($"Eccezione catturata: {ex.GetType().Name}");
        Console.WriteLine(ex.Message);
    }
}


// --- Passo 19: salvare e caricare in JSON ---
static async Task MostraArchivio(List<Veicolo> veicoli)
{
    var archivio = new ArchivioVeicoli("veicoli.json");   // relativo: finisce nella cartella da cui lanci dotnet run

    Titolo("Archivio: salvataggio");
    await archivio.SalvaAsync(veicoli);
    Console.WriteLine(await File.ReadAllTextAsync(archivio.Percorso));

    // Ogni oggetto torna del suo tipo grazie al campo "$tipo"
    Titolo("Archivio: caricamento");
    List<Veicolo> caricati = await archivio.CaricaAsync();
    Console.WriteLine($"Caricati {caricati.Count} veicoli:");

    foreach (var v in caricati)
    {
        Console.WriteLine($"  {v.GetType().Name,-14} {v}");
    }

    // Stessa targa (Equals) ma oggetto nuovo: la deserializzazione chiama il costruttore
    Titolo("Originale e caricato");
    var originale = veicoli[0];
    var caricato = caricati.FirstOrDefault(v => v.Targa == originale.Targa);

    if (caricato is null)
    {
        Console.WriteLine($"{originale.Targa}: non trovato tra i veicoli caricati");
        return;
    }

    Console.WriteLine($"Equals:          {originale.Equals(caricato)}");
    Console.WriteLine($"ReferenceEquals: {ReferenceEquals(originale, caricato)}");
}

// --- Passo 20: interfacce e dependency injection (dal Passo 27 è il contenitore a creare Accettazione) ---
static async Task MostraAccettazione(List<Veicolo> veicoli, IServiceProvider servizi)
{
    Titolo("Accettazione");
    var accettazione = servizi.GetRequiredService<Accettazione>();   // archivio e logger li mette il contenitore

    foreach (var v in veicoli)
    {
        bool registrato = await accettazione.RegistraAsync(v);
        Console.WriteLine($"  {v.Targa,-5} {(registrato ? "registrato" : "già presente")}");
    }

    Console.WriteLine($"  Totale bollo in archivio: {await accettazione.TotaleBolloAsync()} €");
}

// --- Passo 21: delegati, Func/Action ed eventi ---
static void MostraEventi()
{
    Titolo("Eventi del garage");

    var garagePiccolo = new Garage<Moto>(2);
    garagePiccolo.VeicoloEntrato += v => Console.WriteLine($"Entrata: {v.Targa}");
    garagePiccolo.VeicoloRifiutato += (v, motivo) => Console.WriteLine($"Rifiutata: {v.Targa} - {motivo}");
    garagePiccolo.VeicoloUscito += v => Console.WriteLine($"Uscita: {v.Targa}");

    // Closure: la lambda modifica la variabile "rifiutati" che sta FUORI da lei
    int rifiutati = 0;
    garagePiccolo.VeicoloRifiutato += (v, motivo) => rifiutati++;   // due parametri, anche se non li uso

    var moto1 = new Moto("M1", "Test1", 1990, 200, Alimentazione.Benzina);
    var moto2 = new Moto("M2", "Test2", 2025, 900, Alimentazione.Benzina);
    var moto3 = new Moto("M3", "Test3", 2025, 900, Alimentazione.Benzina);

    garagePiccolo.TryAggiungi(moto1);
    garagePiccolo.TryAggiungi(moto2);
    garagePiccolo.TryAggiungi(moto3);   // capienza 2 -> rifiutata: garage pieno

    garagePiccolo.TryAggiungi(moto1);   // rifiutata: già presente

    garagePiccolo.Rimuovi(moto1.Targa);
    garagePiccolo.Rimuovi("ZZ");        // non c'è -> VeicoloUscito NON viene lanciato

    Console.WriteLine($"Rifiutati in totale: {rifiutati}");

    // Cerca riceve una Func<Moto, bool>: la condizione la decide chi chiama
    Titolo("Cerca: moto successive al 2020");
    StampaTutti(garagePiccolo.Cerca(v => v.Anno > 2020));

    // Prova: disiscriversi
    Titolo("Disiscriversi con -=");
    var garageProva = new Garage<Moto>(5);

    // a) lambda "uguale": è un oggetto DIVERSO, il -= non trova niente da togliere
    garageProva.VeicoloEntrato += v => Console.WriteLine($"  [lambda]    entrata {v.Targa}");
    garageProva.VeicoloEntrato -= v => Console.WriteLine($"  [lambda]    entrata {v.Targa}");

    // b) lambda in una variabile: += e -= usano lo STESSO oggetto
    Action<Moto> stampaEntrata = v => Console.WriteLine($"  [variabile] entrata {v.Targa}");
    garageProva.VeicoloEntrato += stampaEntrata;

    Console.WriteLine("P1 (prima del -=):");
    garageProva.TryAggiungi(new Moto("P1", "Prova", 2020, 125, Alimentazione.Benzina));   // stampano tutte e due

    garageProva.VeicoloEntrato -= stampaEntrata;

    Console.WriteLine("P2 (dopo il -=):");
    garageProva.TryAggiungi(new Moto("P2", "Prova", 2020, 125, Alimentazione.Benzina));   // solo [lambda]
}

// --- Passo 22: metodi di estensione e yield return ---
static void MostraEstensioni(List<Veicolo> veicoli)
{
    // Estensioni sul singolo veicolo: si chiamano come metodi dell'oggetto, CON le parentesi
    Titolo("Estensioni sul veicolo");
    foreach (var veicolo in veicoli)
    {
        Console.WriteLine($"  {veicolo.Targa,-5} elettrico: {veicolo.EElettrico(),-5}  bollo: {veicolo.Bollo(),4} €  storico: {veicolo.EStorico(2026)}");
    }

    // Estensioni sulla sequenza
    Titolo("Estensioni sulla sequenza");
    Console.WriteLine($"  Solo elettrici: {ElencoTarghe(veicoli.SoloElettrici())}");
    Console.WriteLine($"  Totale bollo:   {veicoli.TotaleBollo()} €");

    // Le mie estensioni e quelle di LINQ sono la stessa cosa: si concatenano liberamente
    var elettriciPerAnno = veicoli
        .SoloElettrici()           // mia
        .OrderBy(v => v.Anno)      // LINQ
        .Select(v => $"{v.Targa} ({v.Anno})");
    Console.WriteLine($"  Elettrici per anno: {string.Join(", ", elettriciPerAnno)}");

    // Pigrizia di yield return: il Select stampa ogni veicolo nel momento in cui viene CONTROLLATO
    Titolo("yield return è pigro");
    var elettrici = veicoli
        .Select(v => { Console.WriteLine($"  (controllo {v.Targa})"); return v; })
        .SoloElettrici();
    Console.WriteLine("  Query scritta: nessun controllo è ancora partito");

    var primo = elettrici.First();   // chiede UN elemento: controlla solo fino al primo elettrico, poi si ferma
    Console.WriteLine($"  Primo elettrico: {primo.Targa} (ME1 non è mai stata controllata)");
}

// --- Passo 23: annullare le operazioni async ---
static async Task MostraAnnullamento()
{
    // a) Timeout: il "telecomando" annulla da solo dopo 500 ms
    Titolo("a) Timeout dopo 500 ms");
    var autoTimeout = new AutoElettrica("AE10", "Tesla", 2020, 4, 10);

    using (var telecomando = new CancellationTokenSource())
    {
        telecomando.CancelAfter(500);   // PRIMA di far partire l'operazione

        try
        {
            await autoTimeout.RicaricaAsync(telecomando.Token);
            Console.WriteLine("  Ricarica completata (non dovrebbe succedere)");
        }
        catch (OperationCanceledException ex)   // la madre: prende anche TaskCanceledException
        {
            Console.WriteLine($"  Annullata: {ex.GetType().Name}");
            Console.WriteLine($"  {autoTimeout.Targa}: da 10% a {autoTimeout.LivelloBatteria}% (la carica parziale resta)");
        }
    }

    // b) Un solo token ferma più operazioni insieme.
    // Telecomando NUOVO: quello di a) è già scattato, e un token annullato resta annullato per sempre
    Titolo("b) Due ricariche in parallelo, stesso token, annullate dopo 700 ms");
    var auto = new AutoElettrica("AE11", "Tesla", 2022, 4, 25);
    var moto = new MotoElettrica("ME11", "E-Yamaha", 2025, 500, 35);

    using (var telecomando = new CancellationTokenSource())
    {
        telecomando.CancelAfter(700);

        try
        {
            // UN solo WhenAll con entrambe le operazioni: partono insieme e si fermano insieme
            await Task.WhenAll(
                auto.RicaricaAsync(telecomando.Token),
                moto.RicaricaAsync(telecomando.Token));
            Console.WriteLine("  Ricariche completate (non dovrebbe succedere)");
        }
        catch (OperationCanceledException)
        {
            Console.WriteLine("  Annullate entrambe");
        }
    }

    Console.WriteLine($"  {auto.Targa}: da 25% a {auto.LivelloBatteria}%");
    Console.WriteLine($"  {moto.Targa}: da 35% a {moto.LivelloBatteria}%");

    // c) Senza token: "= default" -> nessuno annulla, il codice vecchio funziona come prima
    Titolo("c) Senza token: ricarica completa");
    var autoSenzaToken = new AutoElettrica("AE12", "Tesla", 2027, 4, 70);
    Console.WriteLine(await autoSenzaToken.RicaricaAsync());
}

// --- Passo 24: sequenze asincrone (IAsyncEnumerable e await foreach) ---
static async Task MostraRicaricaProgressiva()
{
    // a) Ogni giro del ciclo arriva appena la batteria ha fatto uno scatto (ogni 200 ms)
    Titolo("a) Barra di avanzamento");
    var auto = new AutoElettrica("AE20", "Tesla", 2030, 5, 20);
    Console.WriteLine($"  {Barra(auto.LivelloBatteria)}  partenza");

    await foreach (var livello in auto.RicaricaProgressivaAsync())
    {
        Console.WriteLine($"  {Barra(livello)}");
    }

    // b) break: chi consuma smette di chiedere -> chi produce si ferma (niente token)
    Titolo("b) Uscire con break al 50%");
    var moto = new MotoElettrica("ME20", "E-Yamaha", 2030, 500, 10);

    await foreach (var livello in moto.RicaricaProgressivaAsync())
    {
        Console.WriteLine($"  {Barra(livello)}");
        if (livello >= 50)
        {
            Console.WriteLine("  break: il cliente ha fretta");
            break;
        }
    }

    await Task.Delay(600);   // aspetto 3 scatti: se la ricarica continuasse da sola, lo vedrei
    Console.WriteLine($"  {moto.Targa} dopo 600 ms: {moto.LivelloBatteria}% (ferma: nessuno ha chiesto altri scatti)");

    // c) Token passato "da fuori" alla sequenza: funziona grazie a [EnumeratorCancellation]
    Titolo("c) WithCancellation: timeout dopo 500 ms");
    var auto2 = new AutoElettrica("AE21", "Tesla", 2030, 5, 10);

    using (var telecomando = new CancellationTokenSource(500))   // il costruttore accetta già il timeout
    {
        try
        {
            await foreach (var livello in auto2.RicaricaProgressivaAsync().WithCancellation(telecomando.Token))
            {
                Console.WriteLine($"  {Barra(livello)}");
            }
        }
        catch (OperationCanceledException)
        {
            Console.WriteLine($"  Annullata: {auto2.Targa} fermo al {auto2.LivelloBatteria}%");
        }
    }

    // d) Stazione: lista in ordine 90 - 10 - 60, risultati nell'ordine in cui FINISCONO
    Titolo("d) Stazione di ricarica (Task.WhenEach)");
    List<IRicaricabile> inCoda =
    [
        new AutoElettrica("AE22", "Tesla", 2030, 5, 90),
        new MotoElettrica("ME22", "E-Yamaha", 2030, 500, 10),
        new AutoElettrica("AE23", "Tesla", 2030, 5, 60)
    ];

    var stazione = new StazioneRicarica();
    await foreach (var messaggio in stazione.RicaricaTuttiAsync(inCoda))
    {
        Console.WriteLine($"  Finita: {messaggio}");
    }
}

// --- Passo 25: record avanzati, IEquatable, IComparable ---
static void MostraProprietari(List<Veicolo> veicoli)
{
    // Creazione con le graffe: i nomi sono espliciti, l'ordine non conta, required obbliga a non dimenticare nulla
    Titolo("Proprietari: uguaglianza per valore");
    var rossi = new Proprietario { Nome = "Mario", Cognome = "Rossi", CodiceFiscale = "RSSMRA80A01H501U", Telefono = "333 111 2222" };
    var bianchi = new Proprietario { Nome = "Laura", Cognome = "Bianchi", CodiceFiscale = "BNCLRA85C41F205X" };
    var verdi = new Proprietario { Nome = "Giulia", Cognome = "Verdi", CodiceFiscale = "VRDGLI90D50L219K" };

    // Stessi dati di "rossi", codice fiscale in minuscolo, oggetto creato a parte
    var rossiBis = new Proprietario { Nome = "Mario", Cognome = "Rossi", CodiceFiscale = "rssmra80a01h501u", Telefono = "333 111 2222" };

    Console.WriteLine($"  rossiBis.CodiceFiscale: {rossiBis.CodiceFiscale}   (l'init l'ha messo in maiuscolo)");
    Console.WriteLine($"  rossi == rossiBis:      {rossi == rossiBis}");
    Console.WriteLine($"  stesso oggetto?         {ReferenceEquals(rossi, rossiBis)}");

    // Zip: abbina gli elementi di due sequenze a coppie (1° con 1°, 2° con 2°, ...)
    Proprietario[] assegnazioni = [rossi, bianchi, rossiBis, verdi, bianchi, rossi];
    foreach (var (veicolo, proprietario) in veicoli.Zip(assegnazioni))
    {
        veicolo.Proprietario = proprietario;
    }

    // GroupBy usa Equals/GetHashCode del record: M1 (rossiBis) finisce nel gruppo di Rossi.
    // OrderBy(g => g.Key) usa CompareTo: cognome, poi nome
    Titolo("Veicoli per proprietario (GroupBy + OrderBy)");
    var perProprietario = veicoli
        .GroupBy(v => v.Proprietario)
        .OrderBy(g => g.Key);

    foreach (var gruppo in perProprietario)
    {
        string nome = gruppo.Key is null ? "(nessuno)" : $"{gruppo.Key.Cognome} {gruppo.Key.Nome}";
        Console.WriteLine($"  {nome,-15} {ElencoTarghe(gruppo)}");
    }

    // with: copia con un valore cambiato, l'originale non si tocca
    Titolo("with: nuovo numero di telefono");
    var rossiNuovoTelefono = rossi with { Telefono = "347 999 0000" };
    Console.WriteLine($"  prima: {rossi}");
    Console.WriteLine($"  dopo:  {rossiNuovoTelefono}");
    Console.WriteLine($"  uguali? {rossi == rossiNuovoTelefono}");

    // La validazione sta nell'init: vale per new { ... } e anche per with
    Titolo("Codice fiscale non valido");
    try
    {
        _ = new Proprietario { Nome = "Anna", Cognome = "Neri", CodiceFiscale = "ABC123" };
        Console.WriteLine("  [KO] creato senza errori");
    }
    catch (ArgumentException ex)
    {
        Console.WriteLine($"  [OK] new:  {ex.Message}");
    }

    try
    {
        _ = rossi with { CodiceFiscale = "RSSMRA80A01H50!U" };
        Console.WriteLine("  [KO] copia creata senza errori");
    }
    catch (ArgumentException ex)
    {
        Console.WriteLine($"  [OK] with: {ex.Message}");
    }

    // Prove (togli il commento per vedere l'errore del compilatore):
    // _ = new Proprietario { Nome = "Anna", CodiceFiscale = "NRENNA95E45F205Z" };   // ❌ CS9035: manca 'Cognome' (required)
    // rossi.Telefono = "000";                                                      // ❌ CS8852: init solo alla creazione
}

// --- Passo 27: Generic Host ---
static void MostraHost(IServiceProvider servizi)
{
    Titolo("Configurazione letta da appsettings.json");
    var opzioni = servizi.GetRequiredService<IOptions<OpzioniOfficina>>().Value;
    Console.WriteLine($"  PercorsoArchivio: {opzioni.PercorsoArchivio}");
    Console.WriteLine($"  CapienzaGarage:   {opzioni.CapienzaGarage}");

    Titolo("Durata dei servizi");
    var garage1 = servizi.GetRequiredService<Garage<Veicolo>>();
    var garage2 = servizi.GetRequiredService<Garage<Veicolo>>();
    Console.WriteLine($"  Garage (singleton), stesso oggetto? {ReferenceEquals(garage1, garage2)}");

    var accettazione1 = servizi.GetRequiredService<Accettazione>();
    var accettazione2 = servizi.GetRequiredService<Accettazione>();
    Console.WriteLine($"  Accettazione (transient), stesso oggetto? {ReferenceEquals(accettazione1, accettazione2)}");
}

// --- Passo 28: database con EF Core e SQLite ---
static async Task MostraDatabase(IServiceProvider servizi)
{
    var fabbrica = servizi.GetRequiredService<IDbContextFactory<OfficinaDbContext>>();
    await using var db = await fabbrica.CreateDbContextAsync();   // una "sessione" con il database

    // La tabella che EF Core ha ricavato dalle classi (una sola per tutti i tipi di veicolo)
    Titolo("La tabella creata da EF Core");
    Console.WriteLine(db.Database.GenerateCreateScript().Trim());   // Trim: toglie le righe vuote in fondo

    // LINQ sul DbSet: non scorre una lista in memoria, diventa una query SQL eseguita dal database
    var motoRecenti = db.Veicoli
        .OfType<Moto>()                 // solo le Moto (e figlie): condizione sulla colonna Tipo
        .Where(m => m.Anno > 2000)
        .OrderBy(m => m.Targa);         // il database non garantisce l'ordine: se serve, lo chiedo

    Titolo("L'SQL generato dalla query LINQ");
    Console.WriteLine(motoRecenti.ToQueryString());   // mostra l'SQL SENZA eseguirlo

    Titolo("Moto dopo il 2000, lette dal database");
    List<Moto> risultato = await motoRecenti.AsNoTracking().ToListAsync();   // QUI la query parte
    foreach (var moto in risultato)
    {
        Console.WriteLine($"  {moto.GetType().Name,-14} {moto}");
    }
}

// --- Passo 29: concorrenza (lock, thread-safety e Channel) ---
static async Task MostraConcorrenza(IServiceProvider servizi)
{
    // a) 8 thread incrementano lo stesso contatore 100.000 volte ciascuno: il risultato giusto è 800.000
    Titolo("a) Race condition su un contatore (8 thread x 100.000)");
    const int thread = 8;
    const int giri = 100_000;

    int senzaProtezione = 0;
    await Task.WhenAll(Enumerable.Range(0, thread).Select(_ => Task.Run(() =>
    {
        for (int i = 0; i < giri; i++)
        {
            senzaProtezione++;   // leggi + aggiungi 1 + riscrivi: due thread possono leggere lo stesso valore
        }
    })));

    int conInterlocked = 0;
    await Task.WhenAll(Enumerable.Range(0, thread).Select(_ => Task.Run(() =>
    {
        for (int i = 0; i < giri; i++)
        {
            Interlocked.Increment(ref conInterlocked);   // le tre operazioni in un colpo solo
        }
    })));

    int conLock = 0;
    var blocco = new Lock();
    await Task.WhenAll(Enumerable.Range(0, thread).Select(_ => Task.Run(() =>
    {
        for (int i = 0; i < giri; i++)
        {
            lock (blocco)   // un thread alla volta
            {
                conLock++;
            }
        }
    })));

    Console.WriteLine($"  ++ senza protezione:   {senzaProtezione,9:N0}");
    Console.WriteLine($"  Interlocked.Increment: {conInterlocked,9:N0}");
    Console.WriteLine($"  lock:                  {conLock,9:N0}");

    // b) 2000 thread provano a entrare in un garage da 500 posti.
    // Con il lock in Garage: esattamente 500 entrati, 500 "true", nessuna eccezione
    Titolo("b) 2000 TryAggiungi in parallelo su un garage da 500");
    var garage = new Garage<Veicolo>(500);
    int accettati = 0;
    int eccezioni = 0;

    await Task.WhenAll(Enumerable.Range(0, 2000).Select(i => Task.Run(() =>
    {
        try
        {
            if (garage.TryAggiungi(new Auto($"T{i}", "Prova", 2020, 5, Alimentazione.Benzina)))
            {
                Interlocked.Increment(ref accettati);   // anche i contatori del test devono essere sicuri!
            }
        }
        catch (Exception)
        {
            Interlocked.Increment(ref eccezioni);
        }
    })));

    Console.WriteLine($"  Veicoli nel garage: {garage.Numero}");
    Console.WriteLine($"  TryAggiungi = true: {accettati}");
    Console.WriteLine($"  Eccezioni:          {eccezioni}");

    // c) Coda di ricarica: il produttore accoda 6 auto, 2 colonnine le ricaricano.
    // Con capienza 2 il produttore deve ASPETTARE quando la coda è piena: guarda i millisecondi
    var coda = servizi.GetRequiredService<CodaRicarica>();
    Titolo($"c) Coda di ricarica: capienza {coda.Capienza}, 2 colonnine");

    var cronometro = System.Diagnostics.Stopwatch.StartNew();
    Task<List<string>> colonnine = coda.AvviaColonnineAsync(2);   // SENZA await: devono lavorare mentre accodo

    foreach (var livello in new[] { 80, 60, 90, 40, 70, 90 })
    {
        await coda.AccodaAsync(new AutoElettrica($"C{livello}", "Tesla", 2030, 5, livello));   // aspetta se la coda è piena
        Console.WriteLine($"  {cronometro.ElapsedMilliseconds,5} ms  accodata un'auto al {livello}%");
    }

    coda.Chiudi();                                // non arriva più nessuno
    List<string> messaggi = await colonnine;      // aspetto che le colonnine svuotino la coda

    Console.WriteLine($"  {cronometro.ElapsedMilliseconds,5} ms  coda svuotata. Riepilogo, in ordine di completamento:");
    foreach (var messaggio in messaggi)
    {
        Console.WriteLine($"    {messaggio}");
    }
}


// [████████░░]  80%  -> 10 caselle, una ogni 10%
static string Barra(int livello)
{
    int piene = livello / 10;
    return $"[{new string('█', piene)}{new string('░', 10 - piene)}] {livello,3}%";
}


// =====================================================================
// 5. Funzioni di supporto
// =====================================================================

static void Titolo(string testo)
{
    Console.WriteLine();
    Console.WriteLine($"--- {testo} ---");
}

static void StampaTutti(IEnumerable<Veicolo> veicoli)
{
    foreach (var v in veicoli)
    {
        Console.WriteLine($"  {v}");
    }
}

static string ElencoTarghe(IEnumerable<Veicolo> veicoli)
{
    var targhe = veicoli.Select(v => v.Targa);
    return targhe.Any() ? string.Join(", ", targhe) : "(nessuno)";
}

// Metodo GENERICO: funziona con qualsiasi Garage<T>, purché T sia un Veicolo
static void ProvaAggiungi<T>(Garage<T> garage, T veicolo) where T : Veicolo
{
    try
    {
        garage.Aggiungi(veicolo);
        Console.WriteLine($"Aggiunto {veicolo.Targa} ({garage.Numero}/{garage.CapienzaMassima})");
    }
    catch (GaragePienoException ex)
    {
        // reazione specifica: uso i dati dell'eccezione, non il suo messaggio
        Console.WriteLine($"Rifiutato {ex.Targa}: tutti i {ex.Capienza} posti sono occupati");
    }
    catch (VeicoloGiaPresenteException ex)
    {
        Console.WriteLine($"Rifiutato {ex.Targa}: è già parcheggiato qui");
    }
}

static void StampaGarage<T>(string nome, Garage<T> garage) where T : Veicolo
{
    Console.WriteLine($"{nome} ({garage.Numero}/{garage.CapienzaMassima}):");
    StampaTutti(garage.Veicoli);
}
