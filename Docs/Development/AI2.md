# AI2 · Inseguimento e attacco d’impatto

Il Tracker ora può seguirti fino all’uscita del suo segmento. Per capire se la carica migliora l’incontro, prova prima il sorpasso con il Tracker armato e poi la schivata con la variante d’impatto. Entrambe sono già nel generatore.

## Applicazione su AI1

1. A Unity chiuso, conserva le modifiche locali e applica lo ZIP nella cartella che contiene `Assets`, mantenendo i percorsi e i nuovi file .meta. Se hai modificato le tabelle o il grafo dopo AI1, confronta i file prima di sostituirli.
2. Riapri in Unity 6000.6.0f1. La base AI1 include Behavior 1.0.17 e AI Navigation 2.0.14. Nessuna installazione aggiuntiva, modifica alla scena o preparazione manuale della NavMesh. La cartella Library resta locale.
3. Controlla la Console e usa Tools → Behavior → Check Assets Integrity. Apri `Assets/_Project/Definitions/Combat/TrackerBehavior.asset`. Sotto Try In Order devono esserci otto uscite. Verifica che il campo Hunt Graph sia assegnato in SentryPatrol, TrackerPatrol e RamTrackerPatrol.
4. In Window → General → Test Runner esegui ElementStatsTests in EditMode. In PlayMode esegui TrackerBehaviorTests, TurretEncounterTests, SentryEncounterTests e FloorContactTests.

## Collaudo in Gameplay

Usa una partita singola. Apri F12, invia il comando di avvio e attendi il caricamento. Riapri F12 nella baia, invia il comando di avvicinamento e richiudi la console. I seed si riferiscono alle tabelle incluse.

| Avvio | Avvicinamento | Prova e risultato atteso |
|---|---|---|
| `run.start 22 1 18` | `tracker.approach` | Parti disassato. Evita il tiro, passa a lato e frena leggermente. Cambia corsia. Il Tracker deve girarsi, seguire la sfera e restare attivo anche oltre il vecchio limite. Non deve sparare da dietro. |
| `run.start 28 1 76` | `tracker.approach` | Parti allineato. Avanza lentamente e osserva le due linee. Alla scritta CARICA spostati di lato di almeno una casella. Le linee restano sulla traiettoria scelta. Se la carica termina a vuoto il nemico viene rimosso senza bonus. |
| `run.start 28 1 76` | `tracker.approach` | Ripeti, frena e resta al centro della traiettoria senza sparare. A scafo pieno e senza protezioni l’urto deve lasciare 3 punti su 5 e consumare il nemico. Ripeti sparando durante il preavviso per provare l’intercettazione. |
| `run.start 22 1 34` | `tile.approach noisy_panel` | Passa sulla tile, poi ripeti saltandola. Il rumore attira il Tracker. L’allarme da solo non autorizza il fuoco. |

Per provare una carica posteriore supera la variante quando non ha potuto caricare frontalmente, rallenta lasciandola in vista e allineati. Servono almeno 2,5 m di distacco, una via di fuga laterale e spazio prima dell’uscita. Una prima carica a vuoto consuma il nemico. Se il Tracker viene superato tardi, il segmento può finire prima che attacchi.

Usa `enemy.status` per leggere la fase del grafo, la memoria residua, lo spostamento longitudinale dalla posizione iniziale (dx), l’inseguimento da dietro (behind), il percorso alternativo (path), il preavviso o la carica (ram) e lo scatto (launched). Con `balance.show tracker` e `balance.show ram_tracker` confronti i valori risolti per il livello.

## Cosa determina l’inseguimento

In AI1 la riserva di 4 m intorno alla posizione iniziale limitava anche il movimento. L’incontro terminava 5,5 m dopo quel punto e la caccia aveva una durata massima. A 4,2 m/s il Tracker perdeva terreno rispetto alla crociera di 7 m/s.

Ora la riserva serve al posizionamento e alla sicurezza del respawn. Il segmento rettilineo misura 40 × 12 m. Il Tracker può muoversi sulla superficie del segmento, può sorvolare i vuoti e termina l’incontro alla sua uscita. Le fasce di raccordo all’ingresso e all’uscita restano protette. Nessun trasferimento tra segmenti o rami. Il sorpasso da solo non interrompe la percezione, anche quando il nemico esce dall’inquadratura dietro la sfera.

La portata iniziale è 13 m. Persa la visuale, il Tracker cerca per 1,2 s nell’ultima posizione nota. Poi può indagare un rumore, tornare alla base o riagganciare il bersaglio. Puoi seminarlo accelerando o usando un ostacolo. Da dietro cerca di mantenere 3,2 m di distanza. L’arma rimane rivolta verso il giocatore in avvicinamento. Un tiro già partito segue la propria traiettoria.

## Variante d’impatto e bilanciamento

| Parametro iniziale | Tracker | Ram Tracker |
|---|---|---|
| ID | tracker | ram_tracker |
| Livello minimo e rischio base | 22 e 5 | 28 e 6 |
| Avvicinamento e inseguimento posteriore | 4,2 e 9 m/s | 4,2 e 9 m/s |
| Danno base da contatto | 1 | 2 |
| Preavviso e velocità della carica | Nessuna carica | 1,35 s e 18 m/s |

La variante usa lo stesso modello. Una linea singola segnala un tiro, due linee delimitano l’ingombro della carica. Tieni conto anche del raggio della sfera e dell’anello. La carica ha priorità se il nemico è visibile, la traiettoria è libera e c’è spazio laterale su pavimento sicuro. La verifica della fascia vicina è locale e non garantisce la sicurezza contro ogni evento mobile. Durante il preavviso posteriore può avanzare lungo la linea senza stringere il distacco di sicurezza. Se esce dall’inquadratura prima dello scatto annulla la manovra. Una volta partito non corregge la mira. Nessun danno ad area. Il contatto fisico resta pericoloso anche durante il preavviso. Senza opportunità di carica rimane disponibile il tiro frontale.

Parametri iniziali da collaudare in `Definitions/Combat` e modificatori per livello in `Definitions/Generation/StandardHazards.asset`, versione contenuti 16. Traversata passa alla versione 11. Il generatore ammette al massimo un inseguitore tra le due varianti per segmento. Le modifiche entrano nell’identità delle regole. Nessuna conversione dei vecchi salvataggi.

## Implementazione e verifiche

Unity Behavior seleziona l’intenzione a ogni passo fisico. Ogni agente ha la sua Blackboard. La sentinella classica usa lo stesso grafo con allerta e memoria a zero e conserva la pattuglia locale. HunterCycle gestisce solo i tempi della percezione. Il vecchio confronto C2.2 è stato rimosso. Movimento, collisioni, sparo, salute e ricompense restano nei componenti di gioco.

Il movimento prova prima un percorso diretto con l’ingombro fisico del drone. Se bloccato, TrackerNavigation costruisce su richiesta una NavMesh locale usando le geometrie statiche della griglia. Ricalcola il percorso al massimo ogni 0,18 s quando serve. Ogni spostamento verifica anche gli ostacoli mobili. Può attendere davanti a un passaggio ostruito. La carica non devia intorno agli ostacoli. La NavMesh viene rilasciata quando l’incontro finisce o il segmento viene disattivato.

Controlli esterni superati sulla copia AI1 ricostruita dai sorgenti disponibili e dalle patch precedenti.

- Compilazione Roslyn delle parti interessate e dei test con riferimenti di compatibilità e API Unity sostitutive dove necessarie.
- 154 controlli logici, inclusa una serie di 500 casi di stress. Campionati separatamente 1.440 primi segmenti su sei livelli per quota e rischio.
- Controllo di riferimenti, collegamenti e ordine dei due grafi serializzati. Verificate 384.000 decisioni con il selettore e il ciclo del pacchetto Behavior, collegamenti ricostruiti dall’asset e ambiente Unity simulato.
- 54 casi isolati di temporizzazione, avanzamento e annullamento della carica con vettori di prova.

Mancano l’importazione reale, il Test Runner, la verifica visiva e il profilo Windows. Prima di ampliare l’uso del grafo, osserva in particolare il primo aggiramento di un ostacolo. Nel Profiler confronta con AI1 il tempo CPU e le allocazioni a parità di incontri. Controlla la rimozione della NavMesh al cambio di segmento e la leggibilità delle linee alla velocità massima. La costruzione della NavMesh è sincrona e potrebbe produrre un picco. I tempi delle simulazioni esterne non misurano il frame rate.
