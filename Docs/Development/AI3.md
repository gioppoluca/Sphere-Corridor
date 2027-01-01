# AI3 · Cosa fa il nemico dopo una schivata

**Il Ram Tracker sopravvive quando manca la sfera.** Dopo una breve pausa verifica di nuovo dove sei. Può seguirti, cercarti dietro una copertura, preparare una seconda carica oppure riprendere il tiro frontale. Se lo colpisci conserva i danni già subiti. Ogni tentativo richiede un nuovo preavviso.

## Installazione su AI2

1. A Unity chiuso, conserva le modifiche locali. Estrai la patch nella cartella che contiene `Assets`. Mantieni i file .meta. Se hai modificato grafo o tabelle dopo AI2, confrontali prima di sostituirli.
2. Riapri in Unity 6000.6.0f1. Behavior 1.0.17 e AI Navigation 2.0.14 sono già nella base. La patch lascia invariati i pacchetti, la scena e le impostazioni del progetto.
3. Controlla la Console e Tools → Behavior → Check Assets Integrity. Apri `Assets/_Project/Definitions/Combat/TrackerBehavior.asset`. Sotto Try In Order si trovano dieci scelte, comprese Recovering e AllyReport. Il grafo è condiviso da sentinella, Tracker, Ram Tracker e quattro profili di guardiano.
4. In Window → General → Test Runner esegui ElementStatsTests in EditMode. In PlayMode esegui TrackerBehaviorTests, TurretEncounterTests, ArenaEncounterTests, SentryEncounterTests e FloorContactTests.

## Primo collaudo con F12

Scegli una partita singola. Invia il comando di avvio, attendi il caricamento, riapri la console nella baia e invia il secondo comando. Chiudi F12. Usa le tabelle distribuite per ritrovare gli incontri indicati.

| Obiettivo | Avvio | Secondo comando | Cosa osservare |
|---|---|---|---|
| Due cariche | `run.start 28 1 76` | `tracker.approach` | Frena e resta allineato. Quando appaiono le due linee cambia corsia di circa 3 m verso il centro. Resta nel segmento e tieni il drone in vista. Dopo il passaggio deve girarsi e riallinearsi. Schiva di nuovo. |
| Impatto | `run.start 28 1 76` | `tracker.approach` | Ripeti da fermo senza sparare né schivare. A scafo pieno e senza protezioni, verifica il passaggio da 5 a 3 punti e la distruzione dell’attaccante. |
| Segnalazione simulata | `run.start 22 1 18` | `tracker.report` | Frena subito. Il Tracker riceve una posizione inizialmente fuori portata. Deve muoversi in verifica senza agganciare il tiro finché non vede la sfera. |
| Rumore | `run.start 22 1 34` | `tile.approach noisy_panel` | Attraversa la tile, poi ripeti saltandola. Confronta la reazione al rumore con quella all’avvistamento diretto. |
| Cambio di fase | `run.start 5 1 2201` | `arena.approach` | Colpisci gradualmente il guardiano. A 7 punti su 15 compare II. Per circa un secondo si ricentra e non prepara attacchi. Verifica il nuovo movimento e il successivo preavviso completo. |

Con `enemy.status` controlla la voce attempts. Al livello 28 vedrai 0/2 durante il primo avviso, 1/2 al primo scatto e 2/2 al secondo. Recovery indica i secondi di recupero. Behind indica se l’inseguitore ti segue da dietro. Con `arena.status` controlla fase e integrità del guardiano. Con `balance.show ram_tracker` leggi i parametri risolti per il livello.

**Come interpretare il risultato.** Il limite è un massimo. Il Tracker può perdere la visuale o arrivare all’uscita prima della seconda carica. Da dietro deve essere visibile durante il preavviso, avere almeno 2,5 m di distacco, allinearsi e trovare una via di schivata. Se la seconda carica manca anche con il giocatore fermo, controlla prima la fase in enemy.status, la visibilità del drone e la posizione delle due linee.

## Cosa cambia nella decisione

In AI1 Unity Behavior sceglieva l’azione del Tracker. In AI2 abbiamo condiviso il grafo con la sentinella e dato al Tracker la possibilità di inseguire per l’intero segmento. AI3 introduce decisioni che dipendono anche da cosa è appena successo. Ogni nemico conserva i propri tentativi, le proprie osservazioni e l’eventuale cambio di fase.

### Ram Tracker

| Evento | Risposta |
|---|---|
| La sfera esce dalla vista prima dello scatto | Annulla il preavviso. Nessun tentativo consumato. |
| Inizia lo scatto | Consuma un tentativo e mantiene la linea annunciata. |
| La sfera schiva | Il drone interrompe la corsa dopo aver superato la sfera di circa 3,2 m o al termine della traiettoria. Recupera per 0,55 s e torna a decidere. |
| Un ostacolo blocca lo scatto | Interrompe la corsa e recupera. Conserva l’integrità. |
| Esaurisce le cariche | Prosegue l’inseguimento e può usare l’arma quando si trova davanti alla sfera. Il contatto fisico resta pericoloso. |
| Impatto con la sfera | Applica il danno attraverso il sistema esistente e consuma il drone. Gli scudi e le immunità mantengono le proprie regole. |

Una schivata non assegna bonus e non ricrea il nemico. Restano valide la rimozione all’uscita del segmento e la protezione del respawn. Una volta persa la visuale, l’inseguitore usa la memoria dell’ultima posizione, poi può rientrare alla base.

**Parametri di prova.** In `Definitions/Combat/RamTrackerPatrol.asset` il numero base è 2. In `Definitions/Generation/StandardHazards.asset`, versione 17, la regola ram_tracker usa il modificatore a gradini RamAttempts. Inizia a 28, sale di 1 ogni 10 livelli e si ferma a 48. Si ottengono 2 cariche ai livelli 28–37, 3 ai livelli 38–47 e 4 dal livello 48. Il recupero RamRecovery è modificabile separatamente. Il rischio base resta 6, da rivedere dopo il collaudo. Il normale Tracker conserva il suo profilo.

### Informazioni tra nemici e furtività

La segnalazione contiene un punto e scade dopo 1,2 s dall’ultima conferma. La condivide soltanto il segmento attivo che l’ha prodotta. Il mittente non legge il proprio messaggio. Il destinatario può indagare ma deve vedere la sfera per autorizzare il fuoco. Una segnalazione ricevuta non viene ritrasmessa come se fosse un avvistamento. La vista diretta, la memoria personale e il rumore hanno precedenza sulla segnalazione.

Questa è la base per missioni furtive. Il generatore conserva gli attuali vincoli di separazione tra pericoli. In 1.440 primi segmenti campionati al grado 1, con 240 seed per ciascuno dei livelli 22, 28, 30, 34, 40 e 55, nessuno conteneva due unità compatibili. Il comando tracker.report immette un singolo avvistamento nel canale reale. La frequenza e il comportamento delle squadre in partite generate restano da verificare.

### Guardiani intermedi e finali

A metà integrità il guardiano annulla la mira corrente, avvisa del passaggio alla fase II e torna verso il centro. Rimane vulnerabile. Dopo un secondo riprende la propria tattica entro il 65% del raggio iniziale. Il cambio avviene una sola volta per incontro e non viene annullato dalla perdita di una vita. I proiettili già emessi restano attivi. Per ogni nuovo attacco serve il preavviso previsto dall’arma.

La sentinella e il carro pattugliano una fascia più stretta. L’aracnide intercetta entro quella fascia e il nucleo usa destinazioni di teletrasporto più vicine al centro. Danni, cadenza, punti vita e rischio restano invariati. In StandardRun → Arena si regolano Phase Threshold, Phase Pause e Phase Radius. I modificatori dei guardiani intermedi e finali possono variarli per livello. Il primo e il terzo valore sono frazioni.

## Piano proposto dopo AI3

| Passo | Cosa implementare | Come valutarlo |
|---|---|---|
| AI3.1 · Collaudo e generazione | Registrare perché un tentativo viene annullato. Collegare la diagnosi agli scarti del generatore previsti in C1.7. Provare una coppia con un osservatore e un attaccante, evitando il doppio tiro simultaneo. | Confrontare a parità di seed la durata degli incontri e i danni. Confermare che la sfera base abbia sempre spazio e tempo per reagire. Verificare anche la CPU della navigazione in una build Windows. |
| AI3.2 · Comportamenti distinti | Usare il grafo per differenziare le scelte di aracnide, carro e nucleo nelle arene. Definire per ciascuno quando attaccare e quando riposizionarsi. | Ogni fase deve essere riconoscibile e offrire una risposta con l’equipaggiamento base. |
| C4 · Temi | Definire profili separati per classico, furtività e fuga. Usare tabelle diverse per avversari, rumori, situazioni e aspetto. | Un percorso furtivo deve offrire un modo praticabile di evitare l’allarme. In fuga la pressione deve lasciare una traiettoria sicura. |
| P3 · Bilanciamento | Ricalibrare rischio, frequenze, cariche, ricompense e progressione tra livelli. | Misurare quante cariche vengono davvero eseguite prima di aumentare il rischio. Confrontare campagna e progressione continua. |
| M5 · Build | Verificare stabilità, prestazioni e input nella build Windows. | Misurare 1080p e obiettivo di 60 fps sul player, compresi caricamento e rilascio del segmento. |

## Verifiche svolte e limiti

La base di lavoro riproduce i file della patch AI2. La compilazione esterna Roslyn ha usato riferimenti di compatibilità e API Unity sostitutive dove necessarie. Sono stati compilati anche i test interessati.

- 158 controlli logici esterni superati, inclusa una serie di 500 casi di stress.
- 486 cariche simulate su un asse con diversi limiti, preavvisi, velocità e passi temporali, compresi recupero ed esaurimento dei tentativi.
- 384.000 decisioni verificate con selettore e ciclo di Unity Behavior 1.0.17, collegamenti ricostruiti dall’asset e ambiente Unity simulato. Controllati i riferimenti e l’ordine dei nodi nel grafo modificabile e nel grafo di esecuzione.
- 1.440 primi segmenti campionati. Ricontrollati gli avvii di prova per Tracker e Ram Tracker.

L’Editor Unity non era disponibile. Importazione, Test Runner, visuale della camera, collisioni con sfera e anello, comportamento in arena e prestazioni della build richiedono ancora la prova in Unity.
