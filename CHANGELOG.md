# Modifiche

## 2027-01-01 · H1.2 e VFX1

Ripristinate le animazioni dei pericoli indipendentemente dal timer. Aggiunti il comando `hazard.hints animations`, i tre livelli di potenza di sonica e impulso laser, shader URP, particelle di impatto, comandi, test e laboratorio offline. Nessun cambio a scene, pacchetti o righe della tabella armi.

[Avvisi](Docs/Development/H1.1.md) · [Laboratorio e prove](Docs/Art/Sphere-Corridor-VFX1-Pipeline.md)

## 2027-01-01 · H1.1 · Avvisi e tempi di attivazione

Corretto il riferimento importato della breccia e sostituite dodici direttive obsolete. Aggiunti aiuti per difficoltà, comando di debug, tempi per fase, distanze di attivazione configurabili e test. Documentate quindici tavole e una proposta per la libreria VFX. [Guida](Docs/Development/H1.1.md) · [Atlante](Docs/Art/Atlas.md) · [VFX](Docs/Art/VFX.md).

## 2027-01-01 · H1 · Pericoli del corridoio

Il catalogo standard passa da 30 a 41 regole. Aggiunti sette sorgenti Blender con FBX, materiale e shader per il fumo, segnalazioni di prossimità, rimando dei colpi e comando `tile.approach` esteso ai meccanismi. Aggiornati anteprima del generatore, impronte di livello, README, test e seed di collaudo. Nessun aggiornamento dei pacchetti o delle scene. [Guida e prove](Docs/Development/H1.md).

## 2027-01-01 · W1 · Anello e armamenti

Aggiunti profilo ceramico completo, quattro sorgenti Blender e modelli Unity, equipaggiamento in pausa, preset, comando di debug, onda con collisione larga, missile guidato della sfera e tracce visive riutilizzabili. Aggiornati Gameplay, strumento di installazione, bilanciamento, test e catalogo del README. [Prove W1](Docs/Development/W1.md).

## 2026-12-31 · C3.4 · Visibilità dei nemici e Vespa Raider

I nemici superati rimangono in campo fino all’uscita completa. Aggiornata la pattuglia esterna e aggiunta la Vespa Raider con modello dedicato, transito continuo, configurazione, anteprima di livello, diagnostica F12 e test. [Prove e parametri](Docs/Development/C3.4.md).

## 2026-12-31 · AI3.1 · Modelli degli specialisti

Aggiunti tre modelli Blender e FBX, materiali emissivi e verifiche EditMode. Rimossi la riduzione al 64% e i simboli sospesi. Conservati i collegamenti di squadra. [Sorgenti e prove](Docs/Development/SpecialistModels.md).

## 2026-12-31 · AI3.1 · Squadre e dipendenze

Aggiunti esploratore, supporto e coordinatore. Sentinella e Tracker collaborano con i nuovi ruoli. Il catalogo permette di scegliere requisiti multipli dal pannello Elementi. Generazione, anteprima e F12 distinguono il costo effettivo dall’eccedenza. Aggiunti test sulle dipendenze e sugli incontri. [Prove e parametri](Docs/Development/AI3.1.md).

## 2026-12-31 · AI3, cariche ripetute e scelte tattiche

- Il Ram Tracker recupera dopo una schivata o una traiettoria ostruita. Aggiunti budget di cariche e recupero al sistema di modificatori. StandardHazards passa alla versione 17.
- Aggiornato TrackerBehavior con recupero e segnalazioni locali. Aggiunta la fase II parametrica ai guardiani intermedi e finali.
- Aggiunti il comando tracker.report, i contatori in enemy.status e i test su schivate successive, cancellazione, segnalazioni, progressione e arena. [Guida e collaudo](Docs/Development/AI3.md).

## 2026-12-31 · AI2, inseguimento e attacco d’impatto

- Esteso l’inseguimento al segmento, aggiunta la navigazione locale e mantenuta la protezione dei raccordi.
- Condiviso TrackerBehavior con la sentinella. Rimosso il vecchio ciclo di confronto.
- Aggiunta la variante ram_tracker con preavviso visivo, rischio distinto e modificatori. Aggiornati StandardHazards e Traversata.
- Aggiunti tracker.approach, diagnosi in enemy.status e test per decisioni, sorpasso, impatto e schivata. [Guida AI2](Docs/Development/AI2.md).

## 2026-12-31 · AI1, Unity Behavior per Tracker

- Aggiunta la dipendenza Unity Behavior 1.0.17. TrackerPatrol collega il grafo modificabile TrackerBehavior, con Blackboard per istanza e selettore Try In Order.
- Aggiornati i dettagli in `enemy.status` e aggiunte prove PlayMode di equivalenza e isolamento. Invariati rischio, seed e tabelle. [Installazione, prove e piano di adozione](Docs/Development/AI1.md).

## 2026-12-31 · C3.3, postazioni di tiro esterno

- Postazione fissa, guida mobile e laser laterale. Aggiunti quattro sorgenti Blender e relativi FBX, avvisi in gioco e comando `station.approach`.
- Generazione deterministica con verifica delle corsie, parametri del tiro e trasferimento del bonus da tabella. Catalogo 15, Traversata 10. Avviare una nuova partita.
- Aggiunti test di aggancio, sgancio, interruzione, tiro e cariche. [Collaudo C3.3](Docs/Development/C3.3.md).

## 2026-12-31 · C2.2, Tracker

- Tracker, modello Blender e FBX, impulso dedicato e modificatori di caccia. Segnali HUD e stato in `enemy.status`.
- Generatore e validatore riservano l’intero spazio di inseguimento. Catalogo 14, Traversata 9. Avviare una nuova partita.
- Aggiunti test di memoria, perdita della mira, rientro, allarme, respawn e scelta del ramo. [Prove C2.2](Docs/Development/C2.2.md).

## 2026-12-31 · C2.1, nemici mobili e superfici

- Weaver, Bulwark e Phase Core nel generatore e nelle arene. Sorgenti Blender separati e modelli FBX. Tre armi in tabella, intercettazione dei missili, segnali di attacco e diagnostica.
- Freno e lancio verticale, modificatori e test. Catalogo 13 e Traversata 8. Avviare una nuova partita. [Collaudo C2.1](Docs/Development/C2.1.md).

## 2026-12-30 · G6, pericoli sui tratti a S

- Matrice 20 × 6 sulla S anche senza biforcazione. Guida, camera, recupero, supporti, simboli e direzione del tiro usano lo stesso profilo.
- Geometria 2 e grafo 4. Avviare una nuova partita. Aggiunti test e comandi di verifica [G6](Docs/Development/G6.md).

## 2026-12-30 · C3.2, drone esterno

- Vespa con sorgente Blender, FBX, avviso direzionale e due passaggi attraverso una finestra protetta.
- Attivato il nemico in Traversata 7 con arma in tabella, costo e modificatori di livello. Catalogo 12, nuova partita.
- Aggiunti test e comandi di sviluppo `drone.approach` e `drone.status`. [Prove con i nuovi seed](Docs/Development/C3.2.md).

## 2026-12-30 · C3.1, varchi laterali

- Aggiunti filtro direzionale per proiettili e laser, brecce letali, avviso di bordo e recupero da caduta laterale.
- Attivate le tre varianti in Traversata. Catalogo 11, nuova partita richiesta.
- Aggiunti test e comando F12 `wall.probe`. [Prove con i nuovi seed](Docs/Development/C3.1.md).

## 2026-12-30 · C1.6, trappola e progressione attiva

- Pareti estese fino alla mezzeria con manovra Wait. Separati impatto e schiacciamento. Aggiornati segnali, diagnostica e test.
- Attivate le otto regole di crescita. L’anteprima del rischio degli oggetti usa valore di livello e costo dell’arma.
- Catalogo 10. Avviare una nuova partita senza conversioni. [Guida e seed](Docs/Development/C1.6.md) e [piano di sviluppo](Docs/Development/Piano-sviluppo-C1.6.md).

## 2026-12-30 · C1.5, modificatori per livello

- Aggiunta la scheda Elementi per 18 voci del catalogo pericoli, due guardiani e quattro bonus. Confronto di due livelli, verifica e comando di console `balance.show`.
- Unificati calcolo, controlli e applicazione dei valori per livello. Le varianti con lo stesso modello possono crescere in modo indipendente. Aggiunti test Edit Mode e Play Mode.
- Catalogo pericoli aggiornato alla versione 9. Applicare sopra C1.4 e iniziare una nuova partita. [Guida](Docs/Development/C1.5.md).

## 2026-12-30 · C1.4, tabelle di bilanciamento

- Centralizzati i parametri di sette armi. Aggiunta la finestra Tools → Sphere Corridor → Bilanciamento.
- Aggiunti il laser del giocatore e della sentinella, il rischio per arma e quattro bonus con sorgenti Blender e modelli FBX.
- Integrati rilascio alla morte, raccolta, trasferimento a tabella, comandi di prova e controlli automatici. Nuova partita richiesta. [Guida e seed](Docs/Development/C1.4.md).

## 2026-12-30 · C1.3, pareti mobili

- Aggiunta la coppia di pareti mobili alle partite singole, alle campagne e alle serie continue. L’anteprima mostra i due lati con lo stesso numero di estrazione.
- Aggiunti test di generazione, frenata e collisione, avviso a schermo, frecce a terra e comandi F12 trap.approach e trap.status.
- Inclusi tre sorgenti Blender e i corrispondenti modelli FBX. Salvataggi separati nel catalogo 7. [Guida al collaudo](Docs/Development/C1.3.md).

## 2026-12-30 · C1.2, torrette e campo antiscudo

- Aggiunte due torrette procedurali con modelli Blender e FBX, indicatori geometrici, armi configurabili e punteggi separati. Nuovi comandi F12 turret.approach e turret.status.
- Riattivato il campo antiscudo in campagna e serie continua. Corretto il messaggio di fine effetto quando lo scudo è scarico.
- Catalogo 6, prove EditMode e PlayMode e [guida ai seed di collaudo](Docs/Development/C1.2.md).

## 2026-12-30 · C1.1, superfici attive

- Aggiunte sei definizioni di superficie, segnali geometrici, preavviso in corsia, reazioni del motore e delle sentinelle, gestione degli scudi e protezione del rientro.
- Integrati prezzi, pesi, vincoli e anteprima nel catalogo 5. Nuovi comandi F12, prove EditMode e PlayMode, confronto con P2. [Istruzioni e seed](Docs/Development/C1.1.md).

## 2026-12-29 · P2

- Integrate Campagna e Serie continua nel menu con scelta dei parametri, salvataggi separati, ripresa, pausa, sconfitta e fine della campagna. Conservata la partita singola.
- Collegata la gestione delle vite alla difficoltà. Aggiunto il metodo per accreditare bonus e il controllo del saldo al traguardo.
- Aggiunti il recupero della copia precedente, la diagnostica in campaign.status, nove test EditMode e una prova PlayMode. [Installazione e collaudo](Docs/Development/P2.md).

## 2026-12-29 · P1

- Aggiunti StandardCampaign, piano deterministico di N tappe e calcolo di una tappa della serie continua. Attivato il catalogo classico con quattro tabelle e profili di difficoltà.
- Introdotti Campaign Preview, esportazione e verifica JSON, diagnostica F12 e test di riproducibilità. [Guida e configurazione](Docs/Development/P1.md).

## 2026-12-29 · G5

- Aggiunti bivi in sequenza, uscite multiple, rientri a confluenza, ponti e curva a S. Aggiornati guida, camera, recupero, cache, HUD e Level Preview.
- Introdotto il grafo v3 con caricamento delle registrazioni precedenti. Nuovi comandi di collaudo e prove EditMode e PlayMode. [Guida e seed](Docs/Development/G5.md).

## 2026-12-29 · G4

- Abilitati discesa, ponte rialzato, porta scorrevole e portale laterale. Aggiunto BridgeProjection per il passaggio superiore. Il livello iniziale usa la discesa prevista dal piano.
- Adeguati guida, camera, recupero, rientri, HUD, comandi diagnostici e caricamento dei grafi v2. Aggiunte quattro prove EditMode e otto PlayMode. [Installazione, seed ed esiti](Docs/Development/G4.md).
- Registrati nel [backlog](Docs/Development/Backlog-grafo.md) i tratti curvi e il ritocco visivo del Join principale.

## 2026-12-29 · G3

- Integrato il bivio classico nella partita. Preparati i due rientri, il passaggio guidato, la nuova posizione della camera, la ripresa sul ramo e la progressione fino al traguardo.
- Aggiunti fork.approach, fork.status, lettura v2 per Split, quattro test EditMode, due prove PlayMode ed estensione della prova console. [Installazione, comandi ed esiti](Docs/Development/G3.md).

## 2026-12-29 · G2 e GDD 0.6

- Aggiunti grafo binario, profilo StandardJunctions, ricette per ingresso, costo aggiuntivo e registrazioni v2 per Level Preview. G1 resta attivo in Play.
- Aggiunti otto test EditMode, cinque esempi JSON e il [visualizzatore dei raccordi](Docs/Development/Sphere-Corridor-G2-Raccordi.html). [Istruzioni ed esiti](Docs/Development/G2.md).
- Aggiornati [GDD 0.6](Docs/Sphere_Corridor_Game_Design_Document_v0.6.docx), [piano](Docs/Development/Piano-grafo-e-missioni.md) e [backlog](Docs/Development/Backlog-grafo.md).

## 2026-12-29 · G1 e GDD 0.5

- Aggiunto LevelGraph alla generazione e alla ricarica v1. GeneratedRoute conserva gli archi di arrivo. ArenaEncounter legge il ruolo del nodo. Level Preview e run.info mostrano nodi e archi.
- Aggiunte tre prove EditMode ed estese le verifiche PlayMode per streaming e console. [Esiti e collaudo](Docs/Development/G1.md).
- Aggiornati [GDD](Docs/Sphere_Corridor_Game_Design_Document_v0.5.docx), [piano e simulatore](Docs/Development/Sphere-Corridor-Piano-Grafo-v0.5.html) e [backlog](Docs/Development/Backlog-grafo.md). Accessi, Join con più varianti e campagne restano in progettazione.

## 2026-12-29 · GDD 0.4 e rischio per segmento

- Aggiornati [GDD](Docs/Sphere_Corridor_Game_Design_Document_v0.5.docx), [piano](Docs/Development/Piano-grafo-e-missioni.md), [backlog](Docs/Development/Backlog-grafo.md) e [simulatore](Docs/Development/Sphere-Corridor-Piano-Grafo-v0.5.html) con rami indipendenti e contabilità di grafo e percorsi.
- Aggiunti [sette profili con 28 tabelle illustrative](Docs/Development/ThemeProfiles.design.json). I dati sono destinati alla progettazione. Nessuna modifica al progetto Unity o al generatore M4.6.
- Verificata la logica JavaScript in Node con interfaccia simulata su 18.180 configurazioni. Le quote lineari coincidono con 6.060 riferimenti C# M4.6. Restano da verificare la resa nel browser e, dopo l’implementazione, il comportamento in Unity.

## 2026-12-29 · GDD 0.3 e piano del grafo

- Aggiornati visione, ciclo di gioco, vite, combattimento e generazione nel GDD. Aggiunto il catalogo approvato in appendice E.
- Aggiunti il [piano in italiano](Docs/Development/Piano-grafo-e-missioni.md), il backlog dedicato e il [simulatore offline](Docs/Development/Sphere-Corridor-Piano-Grafo-v0.5.html). L'esempio F01 → J01 confronta rami di 4 e 7 tratti con budget lineare virtuale.
- Aggiornamento di progettazione. Il codice, i dati di gioco, le scene e le impostazioni Unity restano quelli di M4.6.

## 2026-12-29 · M4.6

- Aggiunti incontri intermedi e finali, varchi, guida manuale, camera d’arena, recupero locale, indicatori e comandi arena.approach e arena.status. Conservati i parametri del generatore e la partita predefinita. Aggiunti test di stato e di scena. [Collaudo](Docs/Development/M4.6.md).

## 2026-12-29 · M4.5

- Collegati piano M4.4, streamer, riproduzione JSON, HUD e console. Aggiunti il cambio di seed e cinque test EditMode. Aggiornate le prove della finestra, del recupero e della console. [Dati e collaudo](Docs/Development/M4.5.md).

## 2026-12-28 · M4.4

- Aggiunti GeneratedLevel, impronte SHA-256, esportazione e verifica JSON in Level Preview, due registrazioni di esempio e nove prove EditMode. La partita e il bilanciamento restano invariati. [Dati e collaudo](Docs/Development/M4.4.md).

## 2026-12-28 · M4.3

- Aggiunti StandardTraversal, verifica temporale dei percorsi, raccordi, alternative di salto e tiro, diagnostica in Level Preview e otto prove EditMode. La partita in Play resta invariata. [Dati e collaudo](Docs/Development/M4.3.md).

## 2026-12-28 · M4.2

- Aggiunti StandardLayout, composizione dei tratti, conversione in matrici utilizzabili dall’assemblatore, cursore in Level Preview e otto prove EditMode. Il percorso in Play resta invariato. [Dati e collaudo](Docs/Development/M4.2.md).

## 2026-12-28 · M4.1

- Aggiunti StandardLevel, StandardHazards, calcolo dei budget per tratto, selezione pesata deterministica, Level Preview e nove test EditMode. Le scene e il profilo StandardRun rimangono invariati. [Dati e collaudo](Docs/Development/M4.1.md).

## 2026-12-28 · ART6

- Aggiornati sorgente Blender e FBX della sentinella, rimappati i materiali e aggiunti AmberCircuit, tre mappe PBR e prove EditMode. Nessuna modifica a scene, fisica, armi o generazione del percorso. [Guida e verifiche](Docs/Development/ART6.md).

## 2026-12-28 · M3.5.3 e M3.5.4

- Aggiunti Launch Bay e Arrival Bay, due tile, paratie, sorgenti Blender, studio collegato, avanzamento, vittoria e ripetizione del seed. Aggiornati catalogo, profilo, pianificatore, gestione dei segmenti, console, prove EditMode e PlayMode. Il percorso standard finisce alla dodicesima sezione. [Installazione e collaudo](Docs/Development/M3.5.3-4.md).

## 2026-12-28 · M3.5.1 e M3.5.2

- Aggiunti vite per tentativo, recupero locale dopo colpo o caduta, protezione, riepilogo di sconfitta e ripetizione gratuita. Gestiti danni modificabili e array di effetti su colpi e impatti, due asset di esempio, comandi diagnostici e test. Scene e catalogo invariati. [Installazione, regolazioni e collaudo](Docs/Development/M3.5.1-2.md).

## 2026-12-28 · M3.4

- Aggiunti sentinella, modello e studio Blender, tratto di prova, comandi Editor, indicazione di costo e fascia, protezione del giocatore di 0,60 s, test e verifica del pianificatore su 5.000 combinazioni. [Installazione e collaudo](Docs/Development/M3.4.md).

## 2026-12-28 · ART5

- Aggiunti otto moduli Blender e FBX, due studi, bordo del vuoto, cassa, barriera, paratia, anteprima della matrice, comandi Install Modular Obstacles e Place Obstacle Range Ahead e test EditMode e PlayMode. [Installazione, regolazioni e prove](Docs/Development/ART5.md).

## 2026-12-28 · ART4.2

- Aggiunti quattro modelli, studio collegato, materiale SafetyOchre, pannelli a filo, comando Install Modular Walls, anteprima degli ingombri, controllo del supporto e comando di sviluppo weapon.spread. Aggiornati i test delle pareti e della console. [Installazione, comandi e prove](Docs/Development/ART4.2.md).

## 2026-12-27 · ART4.1

- Aggiunti finestre, pannelli distruttibili con bersaglio frontale, validazione degli ingombri, comando Place Wall Range Ahead, test di costruzione e interazione. [Guida e verifiche](Docs/Development/ART4.1.md).

## 2026-12-27 · ART3

- Aggiunti i modelli SatinDeck e ServiceDeck, il materiale per ciascun modello, lo studio Blender, il comando Install Modular Floor e i test della griglia e dello streaming. [Guida e verifiche](Docs/Development/ART3.md).

## 2026-12-27 · ART2.2.2

- Aggiornato Install Modular Sphere per le scene nuove e già installate. Aggiunti il modello fisico dell’anello, la gestione del contatto iniziale e le prove di collisione e riutilizzo del proiettile. [Guida e verifiche](Docs/Development/ART3.md).

## 2026-12-27 · ART2.2.1

- Corretta la deriva dell’apertura del core durante gli spostamenti laterali. Aggiunti il parametro Maximum Shell Lean, il valore Lean nella diagnostica, quattro casi EditMode e una prova PlayMode con le frecce. La patch non sostituisce la scena. [Verifica della rotazione](Docs/Development/ART2.2.1.md).

## 2026-12-27 · ART2.2

- Aggiunti il modello dell’anello, lo studio Blender con tre configurazioni, i materiali URP, i profili, il feedback di sparo e i test. Il comando Install Modular Sphere aggiorna il giocatore nella scena attiva su richiesta. [Installazione e collaudo](Docs/Development/ART2.2.md).

## 2026-12-27 · ART1

- Aggiunti quattro file Blender collegati, due esportazioni FBX, sette materiali URP e due casi di test EditMode. Nessuna modifica alle scene, alla fisica o alla generazione del pavimento. [Procedura e verifiche](Docs/Development/ART1.md).

## 2026-12-26 · OSS5

- Passaggio al pool nativo Unity per i proiettili, pulizia dello stato a ogni rientro e protezione dai rientri duplicati o provenienti da altri pool.
- Aggiunti il comando pool.status, controlli SaintsField, sei test PlayMode e un test EditMode. Esteso il test della console tra le scene. [Guida e verifiche](Docs/Development/OSS5-Projectile-Pool.md).

## 2026-12-26 · OSS4

- Integrato SaintsField con 20 collegamenti obbligatori, validazione delle definizioni e del catalogo, controllo della fabbrica dei proiettili e campi di raffica condizionali.
- Riorganizzati i pannelli di configurazione. Aggiunti il profilo GameplayValidation, sei test EditMode, la licenza e la guida al collaudo.

## 2026-12-26 · OSS3

- Aggiunta console di sviluppo persistente con sette comandi di lettura, ricerca dei log e pausa con ripristino degli input.
- Integrati pacchetto locale 1.9.1, licenza MIT, controllo TMP, preparazione temporanea delle scene, filtro di release e destinazioni distinte per le build Windows.
- Aggiunte quattro verifiche EditMode e tre PlayMode. [Installazione, comandi e collaudo](Docs/Development/OSS3-Console.md).

## 2026-12-26 · OSS2

- Corretto il blocco all'avvio dello streaming. Validazione dei collegamenti, ricostruzione delle anteprime obsolete, verifica della costruzione prima del ritiro e arresto con diagnosi in caso di errore.
- Riorganizzati Gameplay, definizioni, griglie e materiali. Rimossi i setup automatici concorrenti e aggiornati menu e diagnostica.
- Configurate le priorità Roslyn, corretti tre avvisi Unity, memorizzato il riferimento alla camera e aggiunta l'ispezione dei riferimenti agli analizzatori.
- Aggiunti test EditMode per i collegamenti e il seed distribuito e un test PlayMode sulle giunzioni reali. Istruzioni in [OSS2 e Gameplay](Docs/Development/OSS2-Gameplay.md).
