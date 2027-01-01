# Sphere Corridor · Piano di sviluppo dopo C1.6

31 dicembre 2026 · Stato del codice e ordine di lavoro proposto

**Aggiornamento [C2.1](C2.1.md)** · Tre nemici mobili e due superfici seguono [varchi](C3.1.md), [Vespa](C3.2.md) e [pericoli in curva](G6.md). Collaudare prima in partita singola, poi in serie e campagna. C1.7 resta aperta per attribuire il rischio inutilizzato e programmare le arene intermedie. Conservare anche le prove su schiacciamento e progressione.

## Stato di partenza in C1.6, catalogo 10

| Area | Stato in C1.6 | Da completare |
|---|---|---|
| Movimento e combattimento | Sfera, anello, movimento ibrido, salto, freno, tiro frontale, laser e tiro obliquo | Prove di leggibilità e manovra con i nuovi pericoli |
| Generazione | Matrici dinamiche prima del via, rischio, pesi, quote, pause, controlli delle manovre e seed | Diagnostica degli scarti e progressione lunga |
| Grafo | Bivi in sequenza, rami con lunghezza e costo indipendenti, fino a sei uscite nel classico, raccordi per arrivo | Verificare leggibilità delle confluenze, camera, costi e recupero |
| P1 e P2 | Campagna e serie continua, vite, checkpoint, tentativi e trasferimento dei bonus | La serie è progressiva ma ha ancora un limite tecnico. P3 rimane aperta |
| C1.1–C1.4 | Sei superfici speciali, due sentinelle, due torrette, pareti mobili, sette armi in tabella, quattro bonus | Rilevare frequenza, reazione, efficacia dei bonus e danni in gioco |
| C1.5 e C1.6 | 24 voci configurabili. Otto curve attive su sette voci. Tutti i pericoli estratti usano il profilo della tappa | Le altre voci mantengono i valori di partenza e le precedenti regole di estrazione |
| Pareti | Chiusura totale, danno da impatto, schiacciamento letale e percorso con attesa | Collaudo fisico in Unity. I pannelli a filo e le finestre hanno ancora peso zero e sono assenti da Traversata |
| Arene | Guardiano finale ogni cinque livelli, prima del traguardo | Il guardiano intermedio è implementato. Il profilo standard lo tiene spento. Oggi il selettore lo inserirebbe in ogni livello |
| Temi | Quattro tabelle per tema. Le tre atmosfere usano tutte Traversata. La missione è raggiungere il traguardo | Gli altri sei temi sono proposte di contenuto. Non esiste ancora un comportamento stealth o fuga in partita |
| Tratto a S | Tratto aggiuntivo sgombro prima dell’ultimo tratto ordinario, in presenza di bivio. Dal livello 15, probabilità configurata 65% | Nessuna matrice di pericoli sulla S. In G6 deve poter comparire anche senza bivi |
| Pericoli esterni | Finestra con guida fisica per il veicolo e passaggio dei colpi, senza filtro direzionale | Varchi direzionali, uscita letale, nemici esterni, postazioni e armi laterali |

Le voci del catalogo comprendono 18 regole di pericolo, due guardiani e quattro bonus. Nei campioni standard sono apparse 16 delle 18 regole. La probabilità di rilascio dei guardiani è zero. Il giocatore deve poter superare ogni situazione con la sfera di partenza.

## Ordine di lavoro e criteri di completamento

### 1 · C1.6 e C1.7 · Collaudo e disponibilità dei contenuti

- Verificare centro, lati, più collider, frenata a 11 m/s, riapertura, morte con scudo e rientro. Il solo contatto in movimento infligge danno. Lo schiacciamento è letale e conta una sola morte.
- Verificare i modificatori a cavallo dei livelli di scatto. La serie deve riprendere senza raddoppiare gli effetti. Confrontare sentinella standard e laser dal livello 19.
- Aggiungere una vista del catalogo per livello e fascia. Distinguere bloccato, peso zero, assente dal tema, troppo costoso, escluso per sicurezza, estraibile ed estratto. Mostrare il rischio rimasto e le cause di esclusione.
- Proporre una cadenza parametrica per le arene intermedie con livello minimo, intervallo o peso, distanza dall’arena finale e pausa. Collaudare prima nel profilo di prova. Per il momento evitare una seconda arena obbligatoria in ogni livello.

### 2 · C3.1 · Pareti e varchi

Separare visibilità, blocco fisico della sfera, passaggio dei colpi nelle due direzioni e possibilità di aggancio. Usare il lato locale della parete e la direzione di attraversamento anche nelle curve. Il filtro del proiettile deve funzionare sia per i colpi in volo sia per il laser istantaneo.

| Stato della parete | Colpi esterno → interno | Colpi interno → esterno | Sfera |
|---|---|---|---|
| Chiusa o pannello integro | Bloccati | Bloccati | Contenuta |
| Apertura protetta a senso unico | Ammessi nel vano | Bloccati | Contenuta |
| Breccia bidirezionale | Ammessi nel vano | Ammessi nel vano | Oltrepassare il bordo causa la perdita di una vita |

Un pannello distrutto passa allo stato definito in tabella. Segnalare le due aperture con sagome diverse, bordo, frecce e suono. La morte laterale deve seguire il recupero da caduta. Usare il corpo della sfera come riferimento, affinché la sola sporgenza dell’anello non comporti una morte. Nessun recupero sopra il vuoto o oltre una biforcazione esclusa.

**Prova di uscita** — Su entrambe le pareti provare i colpi nelle due direzioni, centro del vano, bordo e montante. Verificare tiro obliquo, laser, attraversamento veloce, sfioramento con l’anello e perdita di una sola vita. Poi inserire le varianti con peso positivo nella tabella attiva. Un varco protetto privo di minaccia non deve consumare rischio fittizio.

### 3 · C3.2 · Primo avversario esterno

- Introdurre un drone che percorre l’esterno e spara esclusivamente verso il corridoio, in diagonale o perpendicolarmente alla parete. Escludere il tiro longitudinale. Il primo incontro è di sopravvivenza e non richiede armi laterali.
- Pianificare insieme il passaggio del drone e il varco prima del via. Il fuoco è frequente anche in prossimità delle parti chiuse. Sono le pareti a intercettare i colpi. Vietare danni dietro un pannello integro e riconoscere una reale traiettoria utile attraverso il vano.
- Calcolare il tempo di esposizione dalla larghezza utile e dalla velocità relativa del punto in cui il tiro interseca il muro. Come prima ipotesi, usare un intervallo tra colpi non superiore a metà del tempo utile. Tenere conto di angolo, raggio del colpo, tempo di volo e passo fisico. Se la finestra è troppo breve, cambiare velocità, allineamento o larghezza entro i limiti di progetto.
- Preavvisare l’intera raffica. Separare preavviso, intervallo tra colpi, durata e pausa. Il vincolo attuale delle sentinelle tra preavviso e ciclo di tiro resta valido per loro. Limitare i colpi contemporanei e preservare un intervallo di fuga leggibile.
- Usare i modificatori comuni e la tabella delle armi. Contabilizzare separatamente il rischio intrinseco di caduta e il costo dell’attacco, una sola volta per incontro.

**Prova di uscita** — Variare la fase del primo colpo lungo un intervallo intero. Ogni incontro dichiarato attivo deve poter far entrare almeno un colpo, senza garantire un impatto sul giocatore. Misurare colpi sparati, assorbiti e passati, tempo di reazione e disponibilità di una manovra senza bonus.

### 4 · G6 · Rischio sui tratti a S

Il generatore applica la S a un tratto ordinario. La [scheda G6](G6.md) elenca vincoli, prove e misure. Il controllo geometrico e le simulazioni esterne sono completati. Restano il collaudo fisico e la valutazione visiva in Unity.

- Provare entrambe le direzioni, il rientro, il salto sul vuoto, l’attesa e il tiro in curva.
- In C1.7 separare gli scarti per geometria, peso, costo, intervallo fra pericoli e assenza di una manovra valida. Confrontare S e rettilineo a parità di budget.
- Valutare poi oggetti lunghi, brecce, allarme e pattuglie mobili, mantenendo libero lo spazio per la sfera e l’anello.

### 5 · C2 e C3.3 · Varietà e risposta del giocatore

- **C2.1** · Implementata. [Prove in Unity](C2.1.md) su pattuglia cingolata, intercettazione trasversale, teletrasporto e guardiani.
- **C2.2** — Cacciatore con percezione, allerta, inseguimento limitato, perdita del bersaglio e rientro. Collegarlo al pavimento rumoroso. Verificare che non segua il giocatore su un ramo escluso o compaia a ridosso del respawn.
- **C3.3** — Postazione fissa e mobile, aggancio a parete, tiro laterale a 90° e armi laterali. Tutto rimane nella partita. Nessun minigioco. Definire uno stato di apertura compatibile con il fuoco verso l’esterno e proteggere lo sgancio.
- **C1 successivi** — Altri proiettili, effetti temporanei, moduli, ricompense e sinergie. Un nuovo contenuto deve poter entrare nelle tabelle con ID, costo, modalità di risposta e test, senza aggiungere eccezioni al sorteggio.

### 6 · C4 · Temi, missioni e boss

Conservare il profilo Traversata come riferimento. Specializzare le quattro tabelle di pericoli, nemici, situazioni e grafica quando sono disponibili gli elementi distintivi. Separare le condizioni di successo e fallimento della missione dai pesi di estrazione. Una veste grafica diversa da sola non cambia l’obiettivo.

| Tema | Elemento distintivo proposto | Requisito da verificare |
|---|---|---|
| Traversata | Rischi misti e traguardo | Percorribile con la sfera iniziale |
| Infiltrazione | Pavimento rumoroso, sensori e pattuglie | Percorso silenzioso e stato di allarme leggibile |
| Sabotaggio | Bersagli e pannelli da distruggere | Obiettivi raggiungibili con gli strumenti garantiti |
| Recupero | Oggetti da raccogliere | Quantità sufficiente su ciascun cammino ammesso |
| Intercettazione | Bersaglio mobile | Finestra utile e ripetibile per l’attacco |
| Fuga | Inseguitore e pressione temporale | Attese obbligate e rami lunghi compatibili con il tempo concesso |
| Sopravvivenza | Ondate, ripari e arene | Intervalli di recupero e fine dell’ondata verificabili |

Prima specializzazione proposta, Infiltrazione dopo C2.2. Poi Fuga. Aggiungere varianti di settore e comportamenti dei guardiani oltre all’aumento di integrità. Le condizioni precise restano da collaudare.

### 7 · P3 e M5 · Progressione e prova esterna

Raccogliere i dati fin da C1.6. Separare l’indice progressivo dai limiti di crescita di lunghezza e pressione. Il profilo standard usa 11–13 tratti più uno ogni 10 livelli. Dal livello 40.840 la lunghezza potenziale supera il limite di 4.096. Testare 40.839 e 40.840 senza alterare la cadenza dei boss. Rimandare la taratura finale finché ci sono abbastanza pericoli utili.

| Livello | Segmenti osservati | Rischio speso in C1.6 | Quota |
|---|---:|---:|---:|
| 1 | 572 | 3.096 / 3.096 | 100,00% |
| 9 | 584 | 5.126 / 5.160 | 99,34% |
| 20 | 667 | 7.452 / 8.004 | 93,10% |
| 50 | 822 | 11.293 / 15.744 | 71,73% |
| 100 | 1.050 | 14.414 / 28.644 | 50,32% |

Estratto del banco esterno. Per ogni livello, 4 fasce × 12 seed con atmosfera balanced, solo tratti ordinari principali. La percentuale confronta punti assegnati e disponibili. Non misura la difficoltà percepita. A livello 100 C1.5 spendeva il 48,79%. Controllare cause di scarto, costo delle varianti e densità. Evitare di forzare l’intero budget quando mancano spazio o tempo per una risposta sicura.

Per M5 predisporre una build Windows x64, misurare fluidità a 1080p, tempi di preparazione, memoria e ritiri dei segmenti. Verificare segnali leggibili senza affidarsi al solo colore, tastiera e gamepad. Raccogliere prove esterne su tre livelli consecutivi prima di decidere le curve definitive.
