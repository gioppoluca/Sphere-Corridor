# AI1 · Il Tracker con Unity Behavior

## Installazione su C3.3

La patch è preparata per Unity 6000.6.0f1 e per la base con le postazioni di tiro di C3.3. Contiene il grafo, le relative connessioni e la dipendenza ufficiale [Behavior 1.0.17](https://docs.unity.com/en-us/engine/6000.6/manual/packages-list/packages-all/pack-safe/com-unity-behavior). Non richiede un account per servizi di IA, l’importazione di esempi o la creazione di una NavMesh.

1. Chiudi Unity e conserva le modifiche locali. Estrai lo ZIP alla radice del progetto conservando i file .meta.
2. Il file `Packages/manifest.json` incluso aggiunge la sola voce `"com.unity.behavior": "1.0.17"`. Se hai personalizzato il manifest dopo C3.3, escludilo dall’estrazione e aggiungi la voce alle dependencies locali. In alternativa installa prima il pacchetto da Window → Package Management → Package Manager → + → Install package by name, con nome `com.unity.behavior` e versione `1.0.17`. Basta una delle due modalità.
3. Riapri il progetto con accesso allo Unity Registry. Attendi che il Package Manager risolva le dipendenze e ricompili gli script. Verifica Behavior 1.0.17 in In Project. Mantieni nel repository anche il file `Packages/packages-lock.json` aggiornato da Unity. AI Navigation 2.0.14 resta invariato. Il pacchetto ufficiale Behavior è distribuito secondo i termini Unity.
4. Controlla la Console. Dal menu Tools → Behavior → Check Assets Integrity controlla eventuali nodi mancanti. Se il pacchetto ha completato la compilazione dopo l’import degli asset, reimporta il grafo. Non ignorare errori di tipi mancanti.
5. Cerca **TrackerBehavior** nella finestra Project e apri il grafo con doppio clic. È in Assets/_Project/Definitions/Combat. Verifica il collegamento al campo Hunt Graph di **TrackerPatrol** nella stessa cartella. Non occorre aggiungere componenti alla scena Gameplay.

## Primo test

In Window → General → Test Runner seleziona PlayMode. Esegui `TrackerBehaviorTests`. La prima prova confronta 4.800 campioni con la specifica eseguibile C2.2, inclusi i passaggi tra sei fasi. La seconda controlla due agenti indipendenti, inizializzazione con segmento inattivo, reset e intervalli tra frame. Esegui poi `TurretEncounterTests` e `FloorContactTests` per tiro, perdita della visuale, rientro, allarmi e respawn. In EditMode esegui `ElementStatsTests` per la generazione e i modificatori.

Per la prova manuale usa una partita singola. Ogni riga è una nuova partita. Invia il comando di avvio in F12, attendi il caricamento e riapri la console nella baia per l’avvicinamento. Chiudi F12 per muoverti. I seed si riferiscono alle tabelle distribuite.

| Avvio | Cosa fare | Cosa osservare |
|---|---|---|
| `run.start 22 1 34` | `tile.approach noisy_panel`, attraversa il pannello e frena | Il rumore attira Tracker verso il punto di contatto. Solo con vista continua e posizione valida può preparare un tiro. |
| `run.start 22 1 34` | Ripeti saltando il pannello | Nessun allarme dal contatto. Rimane possibile l’avvistamento diretto. |
| `run.start 22 1 18` | Avvicinati lentamente. Quando Tracker inizia la caccia esci dalla sua portata. | Cerca nell’ultima posizione, poi rientra. Superato l’emettitore non deve spararti alle spalle. |
| `run.start 22 1 77` | `fork.approach`, ripeti scegliendo prima A e poi B | Il Tracker del segmento 4 appartiene al ramo B. Verifica che il suo stato non si trasferisca ad altri incontri. |

In F12 usa `enemy.status` per fase, tempo restante e posizione relativa e `balance.show tracker` per i parametri del livello. Confronta la stessa partita usando lo stesso seed e gli stessi comandi. I sensori dipendono anche da posizione e visibilità nel momento del passaggio.

### Osservare la scelta in diretta

Per il debug visuale facoltativo apri Edit → Project Settings → Behavior → Asset Settings e abilita **Allow Disabled Agent Debugging** nella sezione Debug. Questo cambia un’impostazione del progetto, lasciata invariata dalla patch. Apri TrackerBehavior, avvia la partita e scegli **Tracker Decisions** dal selettore Debug Agent quando il segmento è presente. Se ci sono più Tracker, controlla il segmento genitore nella Hierarchy. Osserva il valore Decision nella Blackboard. Le scelte sono istantanee, quindi un nodo può risultare già completato al momento della pausa.

È normale che Behavior Graph Agent appaia disabilitato. Lascialo così. Il grafo viene eseguito dal controllore nel passo della fisica. Riattivare l’aggiornamento automatico aggiungerebbe una seconda esecuzione legata al rendering. L’impostazione facoltativa permette solo di ispezionare l’agente.

## Come leggere e modificare il grafo

On Start porta a **Try In Order**. Unity esamina i rami da sinistra a destra e sceglie il primo che riesce. Il nodo di progetto **Choose Hunt Response** è riutilizzato sette volte. Legge un segnale e, se vero, scrive una risposta nella Blackboard, la memoria locale del singolo Tracker. La settima regola è il rientro predefinito. Il ripetersi di Return in due rami è intenzionale.

| Priorità | Segnale | Risposta | Motivo |
|---|---|---|---|
| 1 | AtRest | Patrol | Nessuno stimolo iniziale o rientro completato con le condizioni di ripartenza soddisfatte. |
| 2 | ReturnRequired | Return | Il tempo è esaurito oppure il nemico sta ancora rientrando. |
| 3 | Confirmed | Pursue | La sfera è visibile da abbastanza tempo. |
| 4 | Visible | Alert | Primo avvistamento. La mira resta bloccata. |
| 5 | LastSeen | Search | Il contatto visivo è perso e la memoria è ancora valida. |
| 6 | Alarm | Investigate | Il rumore rivela la sorgente. |
| 7 | Vero | Return | Nessuna delle condizioni precedenti è soddisfatta. |

Per sperimentare, su un ramo di lavoro scambia orizzontalmente LastSeen e Alarm e salva il grafo. Ora, se il nemico perde di vista la sfera e sente un rumore, privilegia il rumore. Il test di confronto deve segnalare la divergenza. Ripristina l’ordine per tornare al comportamento approvato. Mantieni Confirmed prima di Visible e il ramo sempre vero per ultimo. On Start deve avere Repeat disattivato. Non aggiungere attese o movimenti asincroni a questo selettore, che deve rispondere nello stesso passo.

La risposta Pending è una sentinella tecnica. All’inizio di ogni decisione cancella la precedente. Se nessun ramo restituisce una risposta viene segnalato un errore, evitando di riutilizzare l’autorizzazione al tiro del passo precedente.

## Divisione delle responsabilità

- `SentryController` e `SentryDrone` forniscono vista, rumore, posizione, regole di tiro, movimento e protezione al respawn. Il generatore conserva la zona libera di 5 × 2 celle e il rischio della tabella.
- `TrackerBrain` crea un agente per Tracker. Gestisce memoria, tempo massimo dal primo stimolo, durata dell’avvistamento e collegamento alla Blackboard. Usa i valori risolti per il livello. Il rumore non prolunga il limite di caccia. La posizione nascosta del giocatore non sostituisce l’ultimo avvistamento.
- `TrackerBehavior` decide le priorità attraverso il selettore Unity. Il nodo `ChooseHuntAction` trasferisce l’intenzione scelta. Il movimento e lo sparo usano il sistema comune del gioco.
- `HunterCycle` rimane compilato solo in Editor come riferimento per i test. La build usa esclusivamente il grafo per il Tracker. Le altre famiglie mantengono i propri comportamenti.

Per cambiare la velocità o il tempo di memoria usa TrackerPatrol e i modificatori di livello. Per cambiare la priorità di un segnale usa il grafo. L’ordine delle scelte è parte del gameplay. AI1 conserva l’ordine di C2.2. Eventuali modifiche permanenti richiedono aggiornamento dei test e valutazione della versione del profilo procedurale.

## Esito delle prove esterne

Il controllo strutturale confronta nodi, porte, riferimenti, tipi e ordine nel grafo modificabile e nel corrispondente grafo runtime. Il confronto eseguito fuori da Unity usa i sorgenti del selettore, dei nodi e del ciclo di esecuzione di Behavior 1.0.17, ricostruendo i collegamenti dall’asset. Ambiente motore, gestione dell’agente e caricamento della Blackboard sono simulati. Su nove combinazioni di tempi e soglie, 288.000 campioni coincidono con C2.2 per fase, bersaglio, permesso di mira e tempo residuo. Invertendo LastSeen e Alarm su una copia, il confronto rileva la differenza al campione 46 contando da zero.

Superati anche 153 controlli logici esterni. Compilazione Roslyn su riferimenti di compatibilità con firme sostitutive per le API Unity mancanti. L’importazione, il generatore di codice delle proprietà, le prove Test Runner, il debug visuale e la build Windows vanno ancora verificati in Unity. I tempi delle simulazioni esterne non misurano il costo in gioco.

## Piano di adozione

| Fase | Lavoro | Condizione per procedere |
|---|---|---|
| AI1 | Tracker pilota e prove di equivalenza | Importazione e PlayMode puliti, sei fasi riconoscibili, nessuna regressione su allarme e rientro. |
| AI2 | Provare la condivisione di percezione e allerta con la sentinella. Eliminare il riferimento C2.2 dopo aver fissato le prove di regressione. | Due famiglie usano gli stessi nodi senza duplicare i controlli in C#. Confrontare CPU e allocazioni in una build Windows a parità di seed e nemici. |
| AI3 | Usare grafi per avversari con scelte tattiche, coordinamento, furtività e fasi dei boss. | Ogni nuova scelta deve essere leggibile e contrastabile con la sfera base. Tenere tiro, movimento e rischio nei sistemi comuni. |
| Navigazione | Valutare AI Navigation se un nemico deve aggirare ostacoli o attraversare zone collegate. | Prova in un segmento con ostacolo reale, percorso alternativo e scaricamento del segmento senza agenti residui. |

La prima integrazione aggiunge codice di collegamento. Il beneficio da dimostrare in AI2 è il riuso e la facilità di modifica. Evitare di convertire automaticamente torrette fisse, trappole o traiettorie semplici. Restano nel piano C1.7 per diagnosi degli scarti e calendario dei boss, C4 per i tematismi, P3 per il bilanciamento e M5 per la build.
