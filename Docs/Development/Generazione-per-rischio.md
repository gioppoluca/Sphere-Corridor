# Sphere Corridor · Generazione per rischio

28 dicembre 2026 · Verifica del pianificatore e proposta da collaudare.

## 4. Dal livello manuale alla generazione per rischio

### Verifica del pianificatore attuale · 28 dicembre 2026

Il seed 2201 con generatore 1, contenuti 2 e difficoltà 0 produce il seguente piano di dieci elementi, confermato anche da CorridorSegmentCatalogTests.

| Posizione nel piano | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 |
|---|---|---|---|---|---|---|---|---|---|---|
| Griglia | Bersagli | Slalom | Libera | Bersagli | Libera | Slalom | Libera | Slalom | Libera | Salto e combattimento |

Oggi si parte a metà della seconda posizione. Il comando di sviluppo `run.plan` mostra il piano completo. Con `repeatForDevelopment` attivo lo streamer riparte dall’indice zero dopo la decima posizione. Le griglie di collaudo di muri, ostacoli e sentinella sostituiscono temporaneamente una geometria. Non fanno parte delle quattro alternative estratte.

`CorridorRunPlanner` filtra i tipi di segmento per difficoltà, sblocchi, compatibilità, ripetizioni, limiti e intervallo prima del riuso. Estrae un candidato in base al peso. Tutti e quattro ammettono attualmente le fasce 0–3. Cambiare fascia cambia la sequenza pseudocasuale, senza garantire un aumento della difficoltà. I quattro elenchi di punti di inserimento sono vuoti. I vettori di pressione esistono sui segmenti, ma non guidano l’estrazione. Il costo dei singoli elementi non guida il posizionamento. Le matrici sono già compilate quando arrivano all’assemblatore.

**Prova riproducibile.** Esecuzione esterna del codice C# originale del pianificatore con i dati di StandardRun e CorridorCatalog e sostituti minimi delle API Unity. Per ogni lunghezza, seed interi da 1 a 1.000, generatore 1, contenuti 2, fascia 0, nessuno sblocco. Conta solo la costruzione del piano di ID. I risultati non certificano la percorribilità fisica.

| Segmenti | Piani prodotti | Sequenze distinte | Piani falliti |
|---:|---:|---:|---:|
| 10 | 997 | 959 | 3 |
| 11 | 964 | 939 | 36 |
| 12 | 832 | 816 | 168 |
| 13 | 476 | 471 | 524 |
| 14 | 0 | 0 | 1.000 |

A dieci segmenti i seed 65, 156 e 207 esauriscono le scelte nell’ultima posizione. Con 14 la somma delle occorrenze massime è 4 + 3 + 3 + 3 = 13, quindi nessuna scelta di seed basta. Anche sotto 13, le scelte locali possono lasciare un vicolo cieco. Archiviare questi casi come regressioni e distinguere l’impossibilità del catalogo da un tentativo fallito.

### M4.0 · Stabilire i dati prima di ampliare il catalogo

- [x] Verificare ripetizione, seed, limiti, posizioni di partenza e metadati esistenti. Distinguere il piano logico dalla finestra di tre segmenti fisici.
- [x] M3.4 introduce su SegmentPlaceableDefinition la fascia minima e il vettore di pressione, riutilizza DifficultyCost e mostra nell’Inspector il costo dei soli oggetti ancorati. I due riquadri riservati dalla sentinella costano una volta sola. Il conto esclude pavimenti e pareti.
- [ ] Prima di abilitare la scelta automatica di nuovi seed, verificare la capacità del catalogo, gli sblocchi, i connettori e la disponibilità di ingresso e uscita. Se un limite è zero nel formato attuale, significa nessun massimo. Rifiutare subito configurazioni dimostrabilmente impossibili e spiegare il motivo.
- [ ] Definire un profilo di livello versionato con numero totale di segmenti, fascia 0–3, rischio iniziale e finale, funzione, ritmo e limiti. Tenere separati livello di campagna, fascia di difficoltà, posizione nel corridoio e costo. La fascia minima è il primo filtro. Un eventuale sblocco al livello di campagna 5 è un vincolo ulteriore.
- [ ] Estendere il profilo di rischio a ostacoli, nemici, trappole, aperture e gruppi di celle. Un modulo occupa una o più celle, ma si paga per incontro o ancoraggio. Un vuoto a tutta larghezza richiede un salto e si valuta una volta. La superficie normale, il rivestimento e i segnali costano zero e restano fuori dal ciclo di spesa.
- [ ] Provare con 12 segmenti come livello breve di confronto. Ogni segmento di 40 m dura circa 5,7 s a 7 m/s. Dodici segmenti durano circa 69 s senza soste. Per il target del GDD di 4–7 minuti misurare la velocità media reale con frenate e combattimenti. A crociera costante servirebbero circa 42–74 segmenti. Evitare di aumentare la densità senza limite quando si allunga il livello.

**Ipotesi iniziali per i dati.** La sentinella usa costo 3 e fascia minima 1 in M3.4. Il laboratorio può provarla direttamente. Gli altri costi sono quelli degli asset correnti. Le fasce suggerite per la generazione restano da collaudare. Nessuna riscrittura delle matrici installate.

| Elemento | Costo | Fascia proposta | Pressione prevalente |
|---|---:|---:|---|
| Blocco tecnico | 1 | 0 | Movimento |
| Cassa di servizio | 1 | 0 | Movimento o risorse secondo il percorso |
| Capsula del poligono | 1 | 0 | Tiro introduttivo, facoltativo |
| Barriera bassa doppia | 2 | 0 | Movimento o combattimento |
| Paratia doppia | 2 | 1 | Ambiente e tempo |
| Sentinella interna | 3 | 1 | Combattimento |
| Vuoto da 2 m su tutta la larghezza | 2 da provare | 0 | Movimento, con rincorsa e atterraggio riservati |

### M4.1 · Curva di rischio e ritmo

Con N segmenti totali, riservare il primo per l’ingresso e l’ultimo per l’uscita. Restano M = N − 2 sfide, recuperi inclusi. Per la sfida j da 0 a M − 1, usare t = j / (M − 1). Quando M = 1 usare il rischio iniziale. Scartare N inferiore a 3.

**Rischio base** = arrotonda(Rinizio + (Rfine − Rinizio) × f(t)). Per riproducibilità arrotondare i mezzi verso l’alto su valori non negativi e fissare la precisione nel formato del piano. In alternativa il designer imposta un incremento k e il profilo ricava Rfine = Rinizio + k × (M − 1). Evitare due valori in conflitto.

| Funzione | f(t) | Uso di prova |
|---|---|---|
| Lineare | t | Con k = 1 il rischio base sale di un punto per sfida. Prima scelta per misurare l’effetto dei singoli elementi. |
| Quadratica | t² | Più tempo per imparare, accelerazione finale. |
| Radice | √t | Primi incrementi rapidi, poi crescita più lenta. |
| A S | t²(3 − 2t) | Accelerazione centrale e arrivo graduale al limite. |

**Rischio spendibile** = minimo fra limite locale e rischio base modulato dal ruolo del tratto. L’ingresso e l’uscita hanno budget ostile zero. Esempio iniziale con N = 12, rischio da 1 a 10, curva lineare e una pausa al 40% sulla quinta sfida.

| Segmento | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 | 11 | 12 |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| Base | 0 | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 | 0 |
| Spendibile | 0 | 1 | 2 | 3 | 4 | 2 | 6 | 7 | 8 | 9 | 10 | 0 |

Il recupero abbassa la spesa per una sfida. La progressione di fondo continua. Misurare il passaggio da 2 a 6 e contenere i salti bruschi se il gioco li rende punitivi. La soglia del 40% e la posizione del recupero sono ipotesi. La versione di gioco rispetterà anche il limite di pressione consecutiva del GDD.

### M4.2 · Composizione casuale vincolata

1. Approvare una famiglia iniziale di 10–12 schemi verificati, con connettori, posizioni o aree ammesse, spazi di sicurezza e ruoli. Ogni schema può avere una matrice diversa a ogni occorrenza. Variare il modello del corridoio, poi scegliere cosa inserire, quante istanze, quali posizioni e rotazioni. Conservare le regole specifiche di ciascun elemento.
2. Generare prima della partita un piano finito e riproducibile. Derivare flussi pseudocasuali indipendenti per struttura, selezione, ostacoli, avversari e bonus a partire dall’identità completa, dall’indice e dal tentativo. Conservare seed, versioni, profilo, fascia, sblocchi e modificatori. La creazione delle istanze resta progressiva. Tornare indietro o ricaricare un tratto non deve rigenerare una combinazione diversa.
3. Detrarre una volta i rischi fissi dello schema. Valutare coppie di elemento e posizione. Filtrare prima per fascia, costo residuo, disponibilità, intervalli di riuso, ingombro dopo rotazione e pressione. Quindi estrarre con pesi fra le soluzioni valide, penalizzando ripetizioni dello stesso schema, della stessa disposizione e della stessa famiglia.
4. Usare il totale come tetto e il vettore del GDD come vincolo. Movimento, combattimento, velocità, ambiente e risorse vanno controllati anche per finestra temporale. In fascia 0 una dimostrazione per volta, in 1 una pressione attiva, in 2 alternanza, in 3 fino a due pressioni compatibili. Mai richiedere equipaggiamenti facoltativi. Massimo di tre droni simultanei per l’MVP, anche fra segmenti contigui, con un limite locale inferiore quando serve.
5. Con 5 punti si possono spendere 3 per una sentinella e 2 per una barriera. In fascia 1 separarli nel tempo. Se la barriera copre lo sparo, obbliga a saltare nel momento del colpo o elimina la schivata, scegliere un’altra posizione. Due casse da un punto sono una possibilità solo se compatibili. Lasciare un residuo è valido. Non trasferirlo automaticamente alla sfida successiva.
6. Verificare ingresso e uscita reali tra segmenti, spazio di frenata, salto con rincorsa e atterraggio, visibilità, aggiramento, traiettorie e tempi di reazione. Il controllo discreto odierno consente di superare una cella bloccata entro il limite di salto senza distinguerne altezza o tempo. Estenderlo prima di considerare un layout giocabile. Un passaggio laterale sempre libero può annullare il rischio percepito. Misurare sia il costo collocato sia la minaccia lungo la via più semplice.
7. Cercare una spesa vicina al tetto con un numero finito di tentativi. Se mancano candidati validi, accettare lo sfrido, rivedere le ultime scelte oppure usare uno schema sicuro verificato. Se il livello è impossibile riportare un errore chiaro prima dell’avvio. Vietati cicli illimitati e riempimenti che violano gli spazi di sicurezza.
8. Salvare per segmento ruolo, schema, costo fisso, budget, spesa, residuo, pressioni, ID, posizione e rotazione di ogni elemento, rifiuti e tentativi. Esporre il risultato in debug con il piano. Cambiare versione quando cambiano le regole di generazione e conservare la riproducibilità del piano di riferimento.

### M4.3 · Prova di accettazione

- [ ] Almeno 1.000 seed per ciascuna fascia MVP 0–3. Richiedere zero errori su profili validi, ingressi e uscite raggiungibili, nessuna sovrapposizione e spesa entro i limiti. Provare anche cataloghi impossibili, pesi zero, celle esaurite e profili con una sola sfida.
- [ ] Rieseguire i seed critici e confrontare il report completo, compresi contenuti e coordinate, dopo riavvio e ricambio dei segmenti. Verificare che un cambio ai soli bonus lasci invariati ostacoli e avversari.
- [ ] Misurare tasso di ripetizione, distribuzione degli sfridi, recuperi, sostituzioni di sicurezza, durata, danni subiti e cause di morte. Provare a mano i casi estremi. La somma dei costi rimane un’ipotesi sul rischio percepito.

### M4.4 · Bonus da progettare in seguito

Budget distinto da quello ostile, inizialmente zero, con crescita più lenta e incrementi casuali riproducibili. Riservare il flusso casuale dedicato. Definire più avanti frequenze, capienza, valore, posizione ed eventuale accumulo. Un bonus non giustifica una configurazione altrimenti impossibile.

