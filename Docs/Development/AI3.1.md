# AI3.1 · Squadre e dipendenze fra pericoli

Un esploratore può essere estratto solo se nel suo segmento c’è anche un Tracker. Il Tracker può invece comparire da solo. Il giocatore può distruggere uno dei due e cambiare l’incontro. Il generatore garantisce la squadra alla partenza e durante il combattimento non rimpiazza i nemici eliminati.

## Installazione su AI3

1. Con Unity chiuso, conserva le modifiche locali. Estrai lo ZIP nella cartella che contiene `Assets`, mantenendo le sottocartelle e i file `.meta`. La base è AI3 con le cariche ripetute. Confronta prima eventuali tue modifiche a `StandardHazards` e `StandardCampaign`.
2. Riapri con Unity 6000.6.0f1 e controlla la Console. La patch usa il grafo `TrackerBehavior` già presente e lascia invariati pacchetti, impostazioni, scena e grafo. Avvia una nuova partita per generare il percorso aggiornato.
3. Per la prima prova usa F12 in partita singola. Invia `run.start 35 1 101`, aspetta che compaia la baia di lancio, quindi usa `run.segment 1`. Cerca 16 punti su 14 e verifica quali presenze sono automatiche. Non servono trenta livelli giocati per collaudarle.

## Come riconoscere e affrontare i cinque ruoli

| Ruolo | Comportamento | Risposta della sfera base |
|---|---|---|
| Esploratore · simbolo a V | Vede la sfera prima del Tracker, se ha visuale libera. Comunica l’ultimo punto osservato per 1,2 s. Ogni nuova osservazione rinnova la segnalazione. | Rompi la linea di vista e cambia posizione, oppure distruggi l’osservatore. |
| Tracker | Indaga la posizione ricevuta. Per mirare deve verificare con i propri sensori dove sei. Può continuare la caccia dopo il sorpasso. | Spostati dopo l’avvistamento e sfrutta il preavviso del tiro. |
| Sentinella | Pattuglia e spara. Con un coordinatore condivide la finestra di attacco con il Tracker. | Osserva il preavviso, schiva e contrattacca. |
| Coordinatore · doppia punta | Favorisce l’alternanza degli attaccanti. Blocca un nuovo attacco mentre il compagno è impegnato o ha colpi ancora attivi. | Distruggilo per rallentare la coppia. Se resta un solo tiratore, questo torna a usare la propria cadenza. |
| Supporto · croce | Ripara il compagno armato ferito più vicino entro il raggio. Perde una carica solo quando ripristina integrità. | Concentrati sul supporto oppure finisci il bersaglio prima che termini la riparazione. |

I tre specialisti sono disarmati e possono infliggere danno da contatto. L’esploratore ha una sagoma a V e un sensore ambra, il coordinatore ha una corona viola con due antenne, il supporto ha due moduli laterali e una croce verde in rilievo. La linea indica il destinatario dell’azione in corso. [Sorgenti e collaudo visivo](SpecialistModels.md).

Il grafo Unity Behavior gestisce le decisioni condivise. Il codice C# locale al segmento gestisce destinatari, turni di fuoco, messaggi e riparazioni. Un gruppo non può comunicare con un’altra strada del grafo.

## Valori iniziali da collaudare

| Regola | Livello minimo | Rischio proprio | Peso iniziale | Requisiti diretti |
|---|---:|---:|---:|---|
| `scout` | 30 | 1 | 13 | `tracker` |
| `support_drone` | 32 | 1 | 11 | `sentry_drone` |
| `coordinator` | 35 | 2 | 16 | `sentry_drone` e `tracker` |

La fascia minima è 1. I tre ingressi sono successivi al Ram Tracker per dare al giocatore il tempo di conoscere prima gli attaccanti. Ogni specialista ha una pausa minima di un segmento prima di poter ricomparire. Per questa prova entra al massimo uno specialista disarmato per segmento e resta il limite di un inseguitore. Il supporto ha due riparazioni da un punto, ciascuna richiede 1,15 s sullo stesso bersaglio. Cariche e durata accettano modificatori di livello.

Per una coppia coordinata, dopo un tiro il passaggio all’altro attaccante richiede almeno 0,25 s. Lo stesso tiratore deve attendere almeno 1,65 s. Senza il coordinatore la coppia deve attendere almeno 1,9 s. Restano validi i tempi delle armi e il vincolo sui proiettili già in volo. Queste tre soglie sono nel codice di `SquadTactics`. Il coordinamento termina quando il giocatore supera il coordinatore o lo distrugge.

## Modificare le combinazioni senza scrivere codice

1. Apri **Tools → Sphere Corridor → Bilanciamento → Elementi**. Seleziona `scout`. In **Requisiti nello stesso segmento** trovi `tracker`.
2. Usa **Nuovo requisito** per aggiungere una voce. Tutte le voci sono obbligatorie. **Rimuovi** elimina solo il legame nella direzione selezionata. Per esempio, un pericolo generico può richiedere una tile. Questo non obbliga la tile a richiedere a sua volta il pericolo.
3. Imposta i due livelli e usa **Verifica entrambi i livelli**. Il controllo esegue la generazione e segnala errori di configurazione. Il sorteggio può non estrarre la voce. Salva con **Salva requisiti e modificatori**.
4. Per cambiare livelli di ingresso, fascia o pesi apri `Assets/_Project/Definitions/Generation/StandardHazards.asset`. La stessa lista è disponibile come `Required Hazards`. I profili dei tre droni sono in `Assets/_Project/Definitions/Combat` e le definizioni per la griglia in `Assets/_Project/Definitions/Segments`.

Il campo esiste per ogni regola del catalogo dei rischi, comprese varianti armate, pareti, ostacoli e tile. Bonus e guardiani d’arena hanno una programmazione separata. I riferimenti usano gli ID delle regole. Uno specialista richiede direttamente almeno un alleato compatibile, l’esploratore un inseguitore e il coordinatore due attaccanti. Gli ID inesistenti, i duplicati diretti e i cicli sono errori di configurazione.

## Come funziona il sorteggio

Il generatore prepara i gruppi prima di avviare il livello. Il costo della voce estratta deve stare nel residuo. I requisiti mancanti entrano automaticamente, anche se il loro peso individuale è zero, e possono portare il costo complessivo oltre il budget. Il generatore segue anche i requisiti indiretti. Se due voci richiedono lo stesso elemento, una singola presenza soddisfa entrambe. Una presenza già pagata resta conteggiata una volta sola.

Continuano a valere sblocco, fascia, restrizioni tematiche, pause, quote, ingombri, preavvisi e verifica di un passaggio. I membri di una squadra possono occupare la stessa zona di preavviso nei casi esplicitamente coordinati. La ricerca delle posizioni ha un limite di tentativi. Se non trova una disposizione valida, scarta l’intera proposta lasciando invariati i piazzamenti precedenti e il budget. Può quindi rinunciare a una disposizione teoricamente possibile.

Il costo effettivo è la somma di ciò che è presente. Con 16 punti spesi su 14, il residuo vale zero e l’eccedenza vale due. Il segmento seguente conserva il proprio budget. Le dipendenze entrano nell’identità della generazione. A parità di tabelle e seed il risultato è riproducibile, anche nei rami.

## Prove ripetibili con F12

Con le tabelle distribuite, esegui un avvio per volta. Dopo il caricamento, nella baia di lancio usa `run.segment 1` per ispezionare la composizione e `squad.approach` per allineare la sfera all’incontro. Chiudi F12, avanza nella zona attiva e frena. Usa `enemy.status` per vedere collegamenti, stato dei tiratori e riparazioni residue. Con `run.retry` ripeti la prova.

| Comando | Cosa verificare in gioco |
|---|---|
| `run.start 30 1 39` | Esploratore e Tracker. Resta davanti all’esploratore, poi cambia corsia. Controlla segnalazione e ricerca. |
| `run.start 32 1 12` | Ferisci la sentinella e interrompi il fuoco. Controlla che il supporto passi da due cariche a una. Ripeti eliminando prima il supporto. |
| `run.start 35 1 34` | Osserva i preavvisi della sentinella e del Tracker. Prova a distruggere per primo il coordinatore e confronta le pause. |
| `run.start 35 1 101` | Verifica coordinatore, sentinella, Tracker e barriera retrattile. Il primo segmento spende 16 su 14. |

## Verifiche e prossima decisione

La compilazione esterna con Roslyn ha coperto il codice di gioco, gli editor interessati, i comandi e i test, con riferimenti di compatibilità e API Unity simulate dove necessario. Sono passati 163 controlli logici esterni, compresa una serie di 500 casi di stress. Il campione di 1.440 primi segmenti ha prodotto 368 specialisti e due sforamenti. Il confronto fra campagna e progressione continua ha dato identità uguali per 48 tappe, 42 con biforcazioni. Nei 1.584 segmenti ordinari di quelle tappe, inclusi i rami, i 468 specialisti avevano tutti i requisiti. I costi e le griglie sono risultati coerenti.

L’Editor Unity non era disponibile. In **Window → General → Test Runner** esegui `ElementStatsTests` e `SegmentComposerTests` in EditMode, quindi `TurretEncounterTests` in PlayMode. Le tre nuove prove di combattimento sono state compilate e restano da eseguire. Controlla anche la leggibilità dei simboli e le collisioni. Prima di fissare costi e frequenze confronta danni subiti e durata degli incontri con e senza specialista. Restano in piano la diagnosi degli scarti, AI3.2 per le tattiche dei guardiani e P3 per il bilanciamento.
