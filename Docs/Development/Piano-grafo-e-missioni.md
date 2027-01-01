# Sphere Corridor · Piano del grafo e delle missioni

29 dicembre 2026 · P1 · GDD 0.6, appendice E

## 01 · Una scelta che cambia la partita

La sfera si avvicina al bivio. Una porta con un simbolo di mirino indica il ponte militare. È corto, scoperto e ospita una postazione. Un'altra porta, contrassegnata da una chiave, conduce alla manutenzione. Offre riparo e una riparazione. Un Hunter segue il giocatore dall'esterno. Il pilota può rischiare la postazione per eliminarlo, oppure ripararsi e ritrovarlo più avanti. Il corridoio comune è lo stesso e l'esito dipende da ciò che è successo.

**G1 implementato.** Ogni livello generato espone un grafo immutabile. GeneratedRoute percorre gli archi dalla partenza al traguardo e conserva l’arco di arrivo per ogni posizione. Le griglie ordinarie sono condivise con il piano. I nodi arena dichiarano il proprio ruolo.

**Perimetro approvato.** Generazione dinamica prima della partita, biforcazioni multiple, corridoi interi a quote diverse, ricongiungimenti comuni, identità visiva per ramo, postazioni fisse e mobili senza minigioco. Sono approvate le famiglie di armi, bonus, avversari e missioni del GDD. Restano da provare soglie, numeri, ordine di consegna e singoli comportamenti. Un divisorio centrale è previsto solo dentro il Fork classico. Entrambe le uscite tornano alla larghezza ordinaria prima di agganciare il segmento successivo.

**Stato.** [G5](G5.md) genera prima del via una sequenza di regioni separate. Il bivio classico ammette da due a sei uscite. Salto, discesa e porte conservano due alternative. Ogni arrivo ha una variante, con strade parziali scenografiche, divisori che terminano nella confluenza e due quote nei passaggi a ponte. I file e il visualizzatore G2 documentano la configurazione storica binaria. Le sezioni successive includono anche obiettivi futuri.

## 02 · Cosa rimane e cosa cambia nel codice

| Modulo attuale | Dipendenza da eliminare | Intervento proposto |
|---|---|---|
| LevelGenerationProfile e LevelBudgetPlan | Un numero di tratti ordinari e un vettore unico di budget | Conservare il vettore principale. Applicare la stessa regola a ogni segmento aggiuntivo o alternativo. Registrare costi per nodo, totale del grafo e intervallo per itinerario. |
| GeneratedLevel e LevelFingerprint | Il formato 1 registra segments in sequenza e le posizioni delle arene | Introdurre nodi, archi, porte e ID canonici nel formato 2. Conservare i campioni v1 con lettura dedicata e verifica delle impronte originali. |
| GeneratedRoute e CorridorRunPlan | G1 risolve i ruoli e conserva gli archi di arrivo. La distanza dipende ancora da Count | G2 espone due uscite nel grafo di anteprima. In G3 SplitJourney conserva la scelta del tentativo e risolve la distanza sul cammino attivo. |
| HazardSelection e SegmentComposer | lastUsed, Index, sorteggi e stato dei raccordi avanzano in un solo senso | Copiare lo stato in ingresso a ogni ramo, isolare i sorteggi e conservare al join tutti i vincoli ancora attivi. Riutilizzare la composizione per griglia. |
| TraversalSolver e TraversalProfile | La verifica considera il predecessore appena composto e il caso particolare dell'arena | Esporre gli stati ammessi in ingresso e le uscite raggiungibili. Provare un raccordo per ogni provenienza, includendo inerzia e pericoli temporizzati. |
| CorridorSegmentStreamer | nextPlanIndex, FinishX e ritiro in ordine di X | Seguire il cammino impegnato, conservare i nodi in vista e precaricare ingressi alternativi. Il ritiro richiede anche assenza di riferimenti attivi. |
| ArenaEncounter e GameBootstrap | Ruoli delle arene già espliciti da G1, ripetizione del piano | Ruoli espliciti MidArena e FinalArena. Il retry ricrea lo stato, riusa l'intero piano e lascia libere le scelte. |
| MovementLabRespawner, RespawnLocator e PlayerRearBoundary | Rientro e limiti ricostruiti da coordinate globali | Memorizzare nodo, arco confermato, coordinata locale, quota e zona sicura. Una transizione già confermata non rimanda al bivio. |
| OverheadFollowCamera, PlayerRunView e ConsoleCommands | Quota del fuoco quasi costante e progresso dal valore X | Separare quota del ponte da altezza del salto. Mostrare tappe, ramo, metri percorsi e intervallo residuo. I comandi di salto non devono bypassare una scelta o un boss. |

Le baie, il prefab generico, i profili dei connettori, la griglia, il plasma base, Health e le riserve di proiettili restano riutilizzabili. Le arene M4.6 sono il primo caso reale di tratto con regole locali. Il loro assetto del motore e della camera va coordinato con le stazioni senza sovrapporre due proprietari degli input.

## 03 · Dati da aggiungere

I nomi indicano contratti proposti. Introduciamo un tipo solo quando una prova lo esercita. Le regole modificabili nell'Inspector risiedono negli ScriptableObject. Il piano generato usa dati C# immutabili. Vite, scelte, nemici e oggetti raccolti vivono nello stato del tentativo.

| Proprietario | Attributi essenziali | Motivo |
|---|---|---|
| Profilo di livello | missionId, themeProfileId, tier, level, seed, topologyProfile, riskProfile, rewardProfile, eligibleSectors, encounterRules | Separa obiettivo, struttura, difficoltà e aspetto. Una fuga può attraversare più settori. |
| Profilo di topologia | minLevel, forkWeightByLevel, minForks, maxForks, maxExits, maxDepth, minGap, maxNodes, maxAttempts | Stabilisce quando compaiono le scelte e ferma l'espansione. Sotto soglia il risultato è lineare anche con un seed favorevole. |
| Regione di scelta | regionId, forkId, joinId, mainStart, mainLength, entryPort, defaultEdgeId, warningDistance, commitPlane, safeExit | Descrive il tratto dalla prima segnalazione fino al ritorno comune. |
| Nodo | nodeId, role, segmentSpec, length, deckId, entryPorts, exitPorts, safety, objectiveIds, encounterIds | Identifica una singola occorrenza. Due pannelli uguali in rami diversi non condividono salute. |
| Forma del segmento, G5 | shapeId, shapeVersion, controlPoints, entryTangent, exitTangent, widthProfile, leadIn, leadOut | Descrive la forma locale di un tratto ordinario, anche quando il nodo ha una sola uscita. Sezione 13. |
| Arco e ramo | edgeId, fromPort, toPort, branchId, connectorProfile, deckDelta, transitionId, previewTags, conditions | Lega le porte e dichiara come raggiungere il tratto successivo. Il ramo contiene una sequenza o una sottoregione. |
| Profilo del ramo | minLength, maxLength, deltaWeights, sectorId, hazardTags, segmentBudgets, bonusCap, pressureCeiling, persistentFlags | Distingue costo, esposizione, ricompensa, estetica e conseguenze oltre il bivio. |
| Profilo tematico | themeId, version, hazards, enemies, situations, visuals | Risolve quattro tabelle distinte per la missione e ne conserva le versioni. |
| Settore | kitId, surfaceSet, wallSet, landmarks, lightingProfile, audioProfile | Manutenzione, danneggiato, energetico e militare. Uno skin conserva le collisioni. Una variazione che cambia il gameplay entra nel catalogo delle regole. |
| Missione | objectives, requiredFlags, failureRules, alertPolicy, clockPolicy, recoveryPolicy, allowedTopology | Determina se una strada è completabile e cosa accade dopo una morte. |
| Incontro | actorId, spawnSlots, weaponId, senses, pursuitLimits, activation, escape, outcomeFlags, reservedRisk | Consente un inseguitore persistente e reazioni agli eventi senza estrarre altri nemici durante la partita. |
| Stato del tentativo | currentNodeId, localPose, committedEdges, distanceTravelled, checkpoint, missionState, actorStates, claimedIds, activeEffects | Distingue rientro, riavvio e riproduzione diagnostica. |

**Regola di identità.** Il seed è l'ingresso ripetibile. L'impronta del piano identifica il risultato completo prima del via. Il registro delle decisioni identifica il cammino scelto. Per riprodurre esattamente il combattimento servono anche revisione delle regole, equipaggiamento e input temporizzati. La sola sequenza di archi riproduce l'itinerario.

## 04 · Come si costruisce il livello prima del via

1. Congelare livello, fascia, profili, cataloghi, modificatori e versione. Risolvere missione e tabelle tematiche, poi porre partenza, obiettivi comuni, eventuale arena intermedia, boss finale ogni cinque livelli e arrivo.
2. Estrarre la lunghezza nominale con la regola di M4.6. Scegliere quante zone di scelta sono ammesse in base a livello, distanze di sicurezza, numero di nodi e disponibilità di transizioni. Riservare lo spazio di decisione e rientro.
3. Espandere una zona alla volta in un fork con K alternative e un solo join. Aprire il bivio successivo solo dopo la chiusura del precedente e un tratto comune. Il limite di sei riguarda le uscite contemporanee. Richiedere che tutte le strade raggiungano il rispettivo join prima di uscire dalla zona. Vietare cicli, nodi irraggiungibili, incroci tra regioni e vicoli ciechi.
4. Individuare il tratto principale. Per ogni alternativa sorteggiare una variazione di lunghezza ammessa. Assegnare settori e ruoli distinguibili. Tenere un percorso predefinito senza prerequisiti facoltativi. Se due proposte offrono la stessa decisione, differenziarle o togliere il bivio.
5. Calcolare le quote per segmento indipendentemente su ogni ramo con il metodo del paragrafo 06. Per ogni griglia conservare il metodo attuale. Filtrare gli elementi per livello, fascia, peso positivo, costo, quota, compatibilità, ingombro, raffreddamento e spazio di risposta. Estrarre il tipo a pesi interi, poi la posizione legale, e registrare lo sfrido quando non restano inserimenti validi.
6. Disporre separatamente i bonus, gli attacchi esterni, le postazioni e le condizioni degli incontri. Riservare prima del via le finestre in cui un Hunter può ricomparire e gli eventuali rinforzi di un Carrier. Un evento può disattivare un incontro previsto.
7. Validare il piano e i possibili stati di arrivo. In caso di errore tentare nell'ordine coordinate, tipo, composizione del ramo, topologia. Limitare i tentativi e registrare nodo, seed, provenienza e motivo. Semplificare a catena solo se la missione ammette zero scelte. Se un obiettivo richiede il bivio, fermarsi con diagnosi.
8. Serializzare nodi e archi in ordine stabile, calcolare le impronte e congelare il piano. Solo ora avviare la scena giocabile. Creare mesh e collider vicino alla sfera è streaming. La composizione, inclusi i percorsi non scelti, è già terminata.

**Indipendenza dei sorteggi.** Per il nuovo formato derivare i flussi da seed, versione, dominio e ID strutturale stabile. Separare topologia, tipo, posizione, comportamento, premi e aspetto. Nessun indice di visita globale o identificatore Unity. Un ritocco alle ricompense non deve spostare una torretta. Una modifica locale può influire sulla continuazione comune solo quando ne cambia la compatibilità.

## 05 · Lo stesso join dopo 4 o 7 segmenti

**Decisione di prodotto.** Il grafo deve essere logicamente coerente. Non imponiamo mai che due alternative finiscano nella stessa posizione del mondo. La distanza percorsa è una proprietà dell'itinerario. Un nodo comune può avere più distanze di arrivo valide.

| Dato | Ramo A | Ramo B |
|---|---|---|
| Uscita del fork F01 | Porta A | Porta B |
| Tratti attraversati | A1, A2, A3, A4 | B1, B2, B3, B4, B5, B6, B7 |
| Distanza dal termine di F01 | 160 m | 280 m |
| Nodo successivo | J01, ingresso A | J01, ingresso B |
| Coordinata locale all'ingresso del join | 0 m | 0 m |
| Prosecuzione | C01 | C01 |

**Regola per il codice.** A4 e B7 conducono allo stesso J01 dopo 160 e 280 metri. Il piano contiene un solo nodo logico J01 e una ricetta di raccordo per ogni arrivo. Lo streamer aggancia solo la variante dell’arco percorso e la allinea localmente, senza compensare i 120 metri di differenza. L’uscita comune conduce a C01.

**Cosa può verificare il validatore.** Verificare che ogni arco abbia una destinazione, che le porte siano attraversabili e che sia disponibile una continuazione sicura per ciascun arrivo. Non confrontare le coordinate globali delle alternative. La quota visiva e la lunghezza possono differire. Anche gli strumenti di anteprima devono mostrare un diagramma logico e la strada selezionata separatamente.

**Regia e inseguimento.** Mostrare l'imbocco delle strade alternative. Se serve, occultare la parte lontana con una paratia o una svolta scenografica, senza cambiare la topologia. Un Hunter raggiunge una finestra in base alle connessioni e al tempo del cammino effettivo. Non usa la distanza in linea d'aria fra due strade che non coesistono. Le curve restano possibili come scelta estetica.

**Piani sovrapposti.** Ogni ramo conserva 20 × 6 celle da 2 m. All'approccio si vedono porte o raccordi distinti. Un segnale anticipato indica quota, rischio prevalente, lunghezza relativa e opportunità. La posizione laterale o un comando rimappabile sceglie la porta, poi la soglia conferma la scelta. Propongo un ingresso guidato con rampa o elevatore a corsa predeterminata. Il salto ordinario resta indipendente dal cambio ponte. Il motore conserva un riferimento al suolo locale, mentre la camera interpola la quota senza inseguire il salto.

**Tempo per scegliere.** La distanza minima visibile deve coprire lettura, spostamento laterale da una posizione ammessa, assestamento e ingombro dell'anello. Con 11 m/s, 0,75 s di sola lettura richiedono già 8,25 m. Dei 13 m ipotizzati in M4.3 restano 4,75 m prima dei margini. Misurare il caso più sfavorevole. Se non basta, anticipare la segnalazione nel segmento precedente o offrire un selettore diretto. Nessun danno o salto obbligatorio durante la decisione.

## 06 · Rischio, bonus e durata

**Base M4.6.** R(L) = 60 + 5 × (L − 1). N(L) è un intero estratto fra 11 e 13 più la parte intera di L/10. Riguarda i tratti ordinari. Le due baie e le arene hanno regole proprie. La distribuzione standard ripartisce il resto. Il profilo consente anche il resto sull'ultimo segmento.

**Regola aggiornata.** Il calcolo lineare resta il riferimento per il costo del singolo segmento. Il totale iniziale R riguarda la strada principale. Nessuna alternativa riceve una somma prefissata da spartire. Ogni tratto ordinario in più aggiunge la propria quota al grafo. I segmenti comuni esistono una volta sola. Fork e Join hanno un rischio aggiuntivo parametrico da zero al tetto della ricetta, applicato una sola volta per nodo senza ridistribuire il budget ordinario.

**Estrazione.** G2 sceglie un intervallo di lunghezza configurabile e uno scarto fra quelli ammessi. La tabella di scarti per livello e i pesi distinti sono un’estensione proposta. Scegliere sulla via principale un intervallo di M segmenti, distante da baie, arene e obiettivi obbligatori. Il suo contenuto resta quello dell'itinerario principale. Per ognuno degli altri rami estrarre uno scarto intero da una tabella con minLevel, delta e peso, dopo aver eliminato le lunghezze illegali. Esempio iniziale del simulatore con scarti −3, −2, −1, +1, +2, +3 equiprobabili. Il profilo potrà includere anche zero. Un'alternativa lunga M + delta usa ID propri e sorteggi indipendenti di elementi e posizioni. Il bivio e il join sono collegamenti espliciti. Un ramo non eredita celle o avversari dall'altro.

**Quota standard.** Con il profilo Spread si fissano N e R prima di aggiungere alternative. Calcolare q = parte intera di R/N e resto r = R mod N. Salvare al bivio l'accumulatore del resto del piano principale. Su ogni ramo, a partire da tale valore, aggiungere r per ogni segmento e assegnare q più un punto quando l'accumulatore arriva a N, sottraendo N in quel caso. Proseguire per la lunghezza reale. Riutilizzare la fase iniziale garantisce il medesimo criterio di arrotondamento per i rami. I contenuti seguono flussi casuali indipendenti. Al join riprende la coda principale già preparata. Non si ricalcola R diviso il numero di nodi dell'intero grafo.

**Esempio.** Livello 10, fascia 1, seed 2202, profilo Standard. Il codice M4.6 produce 13 quote e 105 punti. Il ramo principale occupa le posizioni da 5 a 8. G2 seleziona la porta ad apertura con costi di raccordo nulli per questo caso e aggiunge tre segmenti al ramo alternativo.

| Voce | Principale A | Secondario B | Intero grafo |
|---|---|---|---|
| Quattro tratti iniziali comuni | 32 | 32 | 32 |
| F01 e J01 | 0 | 0 | 0 |
| A, quattro tratti | 8 + 8 + 9 + 8 = 33 | Escluso | 33 |
| B, sette tratti | Escluso | 8 + 8 + 9 + 8 + 8 + 8 + 8 = 57 | 57 |
| Cinque tratti finali comuni | 40 | 40 | 40 |
| Rischio ordinario pianificato | 105 | 129 | 162 |
| Arena finale comune | 10 | 10 | 10 |
| Totale con arena | 115 | 139 | 172 |
| Metri fra partenza e traguardo | 680 | 800 | Dipendono dal cammino |

**Alternativa più corta.** Con scarto −2 il secondo ramo avrebbe due tratti da 8 punti. Il grafo varrebbe 121 punti ordinari, i percorsi 105 oppure 88. Il costo del grafo aumenta anche quando il percorso alternativo è meno rischioso del principale. Due rami possono avere lo stesso costo per coincidenza o per regole di profilo. L'uguaglianza non è un vincolo.

**Contabilità.** Riferimento lineare, totale dei nodi unici del grafo, costo dell'itinerario scelto e costo effettivamente collocato sono metriche diverse. I tetti di segmento e gli sfridi restano espliciti. Il rischio potenziale non misura i danni effettivamente ricevuti. Un Hunter eliminato non ricompare. Le sue finestre residue si disattivano senza rimpiazzo. Una situazione che comprende un gruppo di nemici paga il costo per pacchetto oppure per componente, mai entrambi.

**Casi generali.** Per più alternative mantenere la quota locale standard, senza compensazioni altrove. Ogni nuovo bivio parte dalla sua posizione sulla dorsale comune. Calcolare minimi e massimi in ordine topologico inverso sommando il costo del nodo al minimo o massimo tra le prosecuzioni ammissibili. Conservare separatamente gli stati di missione incompatibili. Sommare gli ID unici per il totale del grafo. Rispettare i limiti di densità, di quota e di durata per ogni via. Per LastTraversal, tenere il resto solo sull'ultimo segmento ordinario comune e riservarlo fuori dai bivi.

**Vincoli tecnici.** Estrarre da LevelBudgetPlan il calcolo di una quota e lo stato dell'accumulatore, preservando il risultato dei campioni lineari. Registrare in formato 2 lunghezza nominale, intervallo principale, variazione estratta, fase, quote reali e versioni delle tabelle. Ordinare i flussi per ID stabili, senza usare l'ordine di visita. Un ramo in più non deve cambiare il contenuto di un fratello già valido. Validare tutti gli ingressi prima del via. Nei raccordi sospendere anche il fuoco esterno e la pressione degli inseguitori.

**Bonus indipendenti.** Mantenere un budget iniziale nullo e una crescita lenta con estrazioni dedicate. Una possibile regola assegna incrementi interi soltanto ad alcune tappe comuni. Ogni ramo riceve lo stesso saldo in ingresso, spende entro il proprio limite e può avere un premio di esposizione. Al join si conserva solo ciò che è stato raccolto sul percorso seguito. Rendere esplicite regole di accumulo, durata e morte. La vita extra resta una ricompensa di gioco da provare come ripristino di una vita spesa. Per ora restano tre vite totali di partenza e nessuna vendita.

**Durata.** Usare metri, tempo simulato alla crociera, soste e scontri come grandezze diverse. A 7 m/s, 680 e 800 m valgono circa 97 e 114 secondi senza soste. Per valutare l'ipotesi di partite da 4–6 minuti servono tempi di combattimento e manovra misurati. La fuga deve avere margine sul percorso legale più lento, includendo una politica esplicita di rientro.

## 07 · Perché il join è la parte più delicata

Una pista può essere superabile da sola e rendere impossibile la successiva. Pensiamo al ramo alto che termina su pavimento scivoloso e a quello basso che termina con una torretta. Una trappola subito dopo il join può togliere lo spazio di frenata al primo e il tempo di schivata al secondo.

| Stato in ingresso | Regola per la prosecuzione comune |
|---|---|
| Corsia, velocità, quota, salto e aderenza | Per ogni provenienza ammessa esiste almeno una manovra valida. Riservare un tratto di stabilizzazione o allungare il raccordo. |
| Cooldown e pressione | Conservare la pausa residua peggiore per famiglia e controllare i picchi su ogni cammino. Vietare una trappola che si ripeterebbe troppo presto anche su una sola strada. |
| Capacità e obiettivi | Per un requisito comune usare solo capacità garantite da tutti gli arrivi. Se il ramo A distrugge il relè e B lo aggira, entrambi possono produrre il medesimo stato di missione. |
| Hunter, allarme, muro distrutto | Conservare varianti distinte quando cambiano le reazioni. Convalidare il caso peggiore consentito, anche se il giocatore non raccoglie alcun bonus. |
| Bonus, danni e oggetti raccolti | Mantenere il solo stato del tentativo. Una scelta su un ramo non assegna il premio dell'altro. |

**Algoritmo di verifica.** Visitare i nodi in ordine topologico. Propagare insiemi di stati di ingresso rilevanti e i loro successori con prova della manovra. Accorpare soltanto stati equivalenti o dominati con prova conservativa. Non basta unire tutte le corsie raggiungibili e dimostrare che una funziona. Se gli stati superano il limite, inserire un raccordo di recupero o rigenerare la regione. Nei grafi piccoli confrontare con l'esplorazione completa di tutti i cammini.

**Proprietà globali.** Un solo avvio e arrivo, nessun ciclo, nessun ramo orfano. Da ogni nodo è raggiungibile l'arrivo. Ogni join è obbligatorio per chi entra nel fork relativo. Gli obiettivi condivisi e i boss obbligatori compaiono una volta su ogni itinerario. Una missione a tempo controlla tutte le varianti con il mezzo base.

## 08 · Streaming, recupero e diagnostica

1. Prima della soglia mantenere precedente, tratto corrente e ingressi visibili. Precaricare rappresentazioni leggere degli altri portali. Tre istanze costituiscono la base attuale. Stabilire il limite della nuova finestra misurando la build.
2. Alla conferma registrare un solo arco e un punto sicuro sul ramo. Attivare il tratto corretto prima di staccare gli altri. I rami esclusi non sparano, non rilasciano ricompense e non occupano collider accessibili.
3. All'arrivo nel join attivare una sola istanza del tratto comune e trasportare lo stato realmente maturato. Rilasciare il retro soltanto quando è fuori vista e non richiesto da rientro, inquadratura, proiettili o agganci.
4. Una morte prima della soglia lascia disponibile la scelta. Dopo la soglia conserva l'arco. In transizione usa il pianerottolo sicuro già impegnato. In postazione sgancia e ripristina la guida in sicurezza. In arena conserva i danni come M4.6.
5. Mostrare tappe e intervallo dei metri residui fino alla decisione. Usare l'avanzamento fra tappe comuni per evitare che la barra arretri scegliendo una strada lunga. La vittoria richiede condizioni della missione e attraversamento dell'arrivo.
6. Estendere Level Preview e run.plan con nodi, quote, alternative, costo minimo e massimo, percorso convalidato e cause di rifiuto. Proporre graph.inspect, graph.route e graph.audit per i soli strumenti di sviluppo. L'attuale arena.approach deve rifiutare un salto oltre un bivio irrisolto o richiedere un itinerario esplicito.

La ripetizione rigenera lo stato di gioco con lo stesso piano, permette scelte diverse e azzera i premi del tentativo. Il recupero locale conserva danni, oggetti consumati e scelte. Registrare separatamente il percorso per riprodurre un difetto.

## 09 · Come collegare i nuovi sistemi

**Armi e bonus.** Riutilizzare WeaponDefinition, ProjectileTrajectoryDefinition, DamagePacket, Health e DamageModifiers. Separare origine e orientamento, emissione, traiettoria o fascio, danno, effetti e modificatori. Non obbligare un raggio continuo a simulare migliaia di proiettili. La stessa ricetta serve a giocatore, torretta, drone e stazione. Ogni combinazione ammessa ha limiti su rimbalzi, copie e bersagli, un segnale e un costo di rischio proprio. Il costo di una torretta dipende anche da arma, copertura, cadenza e risposte disponibili.

**Prime prove distintive.** Momentum Cannon lega il colpo alla velocità. Brake Capacitor trasforma la frenata in riserva. Bank Shot usa superfici riflettenti. Il GDD E.4–E.6 raccoglie anche Tile Infuser, Resonance Shot, Echo Shot, Magnetic Shot, Gyro Lance, colpi classici, tipi di danno, modificatori e 14 potenziamenti specifici. Ogni bonus dichiara origine, durata, cariche, cumulabilità, effetto della morte e priorità. Tracciare le fonti evita che la scadenza di un bonus cancelli un altro ancora attivo.

**Ambiente.** Portare nel catalogo giocabile una famiglia alla volta dal file HazardCandidates.json. Prima danno al passaggio, aderenza ridotta, soppressione degli scudi, torrette e pareti a trappola. Poi superfici propulsive, fragili, circuiti e campi. Un blocco multicella ha un'unica identità e un costo. Il validatore deve conoscere il volume spazzato dalle pareti, la durata della raffica e lo spazio necessario per frenare dopo una superficie scivolosa.

**Caccia.** Il grafo del livello definisce dove è consentito andare. La griglia locale definisce come un attore ci arriva. Una sentinella può pattugliare con regole semplici. Un cacciatore alterna pattuglia, sospetto, indagine, inseguimento, intercetto, ricerca dell'ultima posizione nota e rinuncia. Vista, rumore, comunicazioni e tempo di memoria sono parametrici. Non legge la scelta del giocatore attraverso un muro. Se perde il contatto può prendere il ramo sbagliato. Conservare un ID, ultima osservazione, scadenza e prossime finestre ammesse anche quando il modello esce dalla scena. Nessun teletrasporto in linea di tiro. Limitare inseguitori simultanei, distanza e durata.

**Postazione fissa.** Avviso del lato e del bersaglio, interazione volontaria, aggancio all'anello, mira esterna a 90°, fuoco esposto oppure riparo senza fuoco, sgancio volontario e ritorno al controllo. Il corridoio, i danni e gli avversari restano nello stesso mondo. Pausa, morte, distruzione del supporto e perdita del bersaglio devono liberare i comandi una sola volta.

**Postazione mobile.** Riutilizzare la sequenza fissa e sostituire il supporto con una guida lungo il bordo. La distanza residua determina la finestra utile. Dichiarare velocità, limite di spostamento, copertura, uscita anticipata e sgancio automatico. Riservare aree di rientro. All'inizio vietare guide che attraversino un bivio, un cambio di quota o un'arena. La stazione può essere ignorata. Se la missione richiede un abbattimento, garantire un'alternativa accessibile o una nuova possibilità.

**Progressione esterna.** Osservazione senza colpi, poi sopravvivenza grazie a pareti e manovre quando il giocatore non ha armi laterali. In seguito contrattacco da postazione fissa, mobile e moduli laterali opzionali. Separare per ogni parete visibilità, blocco dei colpi, passaggio del veicolo, integrità e supporto della postazione. Un vetro integro può mostrare un bersaglio e proteggere il giocatore.

## 10 · Un profilo di contenuti per ogni tema

La missione stabilisce come si vince o si perde. Il profilo tematico seleziona quattro tabelle parametrizzate. Il settore dà un'identità locale al singolo ramo e restringe il catalogo compatibile. Lo stesso obiettivo stealth può svolgersi in un ponte militare con sensori corazzati oppure in un passaggio di manutenzione con droni di ispezione. La regola di allarme rimane comune.

| Tema | Pericoli | Nemici | Situazioni | Grafica |
|---|---|---|---|---|
| Traversata | Varco nel pavimento, Paratia a tempo | Sentinella, Torretta a impulsi | Attraversamento a tempo, Avvicinamento protetto | Baie numerate, Segnaletica a pavimento |
| Infiltrazione | Barriera di rilevamento, Pannello rumoroso | Drone esploratore, Pattuglia mobile | Passaggio fra due pattuglie, Zona cieca, Perdita del contatto | Ottiche e coni di rilevamento, Luci schermate |
| Sabotaggio | Condotta sotto tensione, Porta alimentata | Unità di riparazione, Sentinella | Disattivazione del relè, Sovraccarico | Cablaggi a vista, Quadri di comando |
| Recupero | Pavimento fragile, Botola aperta | Drone di scorta, Drone in agguato | Presa in carico, Consegna protetta | Marcature di carico, Contenitori numerati |
| Intercettazione | Paratia a tempo, Fuoco incrociato | Corriere, Intercettore | Finestra di tiro, Taglio della rotta | Indicatori di distanza, Segnalatori di traiettoria |
| Fuga | Pavimento che cede, Porta pressurizzata | Hunter, Bombardiere | Inseguimento, Decompressione progressiva | Frecce di evacuazione, Paratie di emergenza |
| Sopravvivenza | Zona interdetta, Copertura cedevole | Sciame, Nave portadroni | Ondata limitata, Pausa di recupero | Baia rinforzata, Indicatori delle ondate |

**Struttura.** ThemeProfiles.design.json contiene 7 profili e 28 tabelle di esempio. Le chiavi sono riferimenti progettuali a definizioni condivise. Il file va in Docs e non viene caricato da Unity. La versione giocabile userà profili e tabelle referenziati dall'Inspector. Aggiungere una variante stealth non richiede una nuova classe del generatore. Un nuovo comportamento fisico richiede invece una sua implementazione e la relativa prova.

**Come leggere una tabella.** Ogni riga dichiara ID e peso intero di esempio. Costo, vincoli e capacità provengono dalla definizione di contenuto. Prima del sorteggio applicare tema, livello, fascia, settore, spazio, budget, cooldown ed esclusioni. Il peso riguarda la frequenza e il costo riguarda il rischio. Per uno stesso contenuto il tema può modificare la frequenza. Una variante con pericolosità diversa possiede una propria definizione. Conservare la regola di selezione pesata di M4.6.

**Ordine.** Riservare prima gli obiettivi indispensabili. Scegliere situazioni compatibili con nodi e disponibilità. Una situazione descrive un evento o una relazione, per esempio due pattuglie con una finestra di attraversamento. Non è una matrice precostruita. Riservare spazi, tempi e costi dei componenti. Estrarre poi nemici e pericoli dalle rispettive tabelle, pescando la famiglia con una regola esplicita per evitare che la tabella più lunga prevalga. Riempire la griglia solo con elementi convalidati. Scegliere la veste grafica compatibile con tema e settore in un flusso separato. Gli indizi obbligatori rimangono sempre presenti.

**Errori e varianti.** Se la tabella obbligatoria di un obiettivo rimane vuota, rigenerare la regione entro i limiti o segnalare l'errore. Una tabella opzionale vuota può lasciare sfrido. Non introdurre contenuti estranei al tema per forza. Conservare un set visivo di riserva dichiarato e leggibile. Una modifica puramente estetica non sposta un avversario. Una modifica che cambia visibilità funzionale, collisioni o tempi di reazione rientra nelle regole di gioco e richiede una nuova validazione.

**Prove.** A seed e topologia fissi alternare Traversata, Fuga e Infiltrazione. Verificare che ogni oggetto provenga da una tabella ammessa e che le regole della missione siano soddisfatte. Cambiare solo la grafica e confrontare griglia, pericoli e budget. Disabilitare una voce obbligatoria e verificare una diagnosi precisa. Controllare che eliminare un ramo non assegni premi né attivi nemici di quella via.



La missione stabilisce come si vince o si perde. Il profilo tematico seleziona quattro tabelle parametrizzate. Il settore dà un'identità locale al singolo ramo e restringe il catalogo compatibile. Lo stesso obiettivo stealth può svolgersi in un ponte militare con sensori corazzati oppure in un passaggio di manutenzione con droni di ispezione. La regola di allarme rimane comune.

| Tema | Pericoli | Nemici | Situazioni | Grafica |
|---|---|---|---|---|
| Traversata | Varco nel pavimento, Paratia a tempo | Sentinella, Torretta a impulsi | Attraversamento a tempo, Avvicinamento protetto | Baie numerate, Segnaletica a pavimento |
| Infiltrazione | Barriera di rilevamento, Pannello rumoroso | Drone esploratore, Pattuglia mobile | Passaggio fra due pattuglie, Zona cieca, Perdita del contatto | Ottiche e coni di rilevamento, Luci schermate |
| Sabotaggio | Condotta sotto tensione, Porta alimentata | Unità di riparazione, Sentinella | Disattivazione del relè, Sovraccarico | Cablaggi a vista, Quadri di comando |
| Recupero | Pavimento fragile, Botola aperta | Drone di scorta, Drone in agguato | Presa in carico, Consegna protetta | Marcature di carico, Contenitori numerati |
| Intercettazione | Paratia a tempo, Fuoco incrociato | Corriere, Intercettore | Finestra di tiro, Taglio della rotta | Indicatori di distanza, Segnalatori di traiettoria |
| Fuga | Pavimento che cede, Porta pressurizzata | Hunter, Bombardiere | Inseguimento, Decompressione progressiva | Frecce di evacuazione, Paratie di emergenza |
| Sopravvivenza | Zona interdetta, Copertura cedevole | Sciame, Nave portadroni | Ondata limitata, Pausa di recupero | Baia rinforzata, Indicatori delle ondate |

## 11 · Accessi e varianti del Join

**Modelli approvati per G2.** Il Fork classico si divide localmente con un muro. Un ramo va diritto e l’altro in diagonale. Entrambi si allargano. Nella discesa si salta per restare sopra, con dissolvenza del piano superiore solo dopo aver scelto di scendere. Sul piano rialzato si salta per salire. La porta marcata si apre o trasferisce il giocatore. G3 introduce la regia laterale. G4 coprirà cambi di quota e porte. I rientri privilegiano una relazione leggibile con l’arrivo, senza richiedere coerenza spaziale globale. Ogni ingresso inattivo rimane chiuso anche in frenata.


La scelta iniziale e il rientro sono due momenti distinti. Un ramo può iniziare da una porta a destra, cambiare quota e arrivare dal basso. Il generatore sceglie la variante di rientro in base al connettore finale del ramo. Le indicazioni al bivio descrivono invece come imboccarlo.

| Accesso al ramo | Cosa vede il pilota | Esempio di rientro |
|---|---|---|
| Ponte superiore | Freccia verso l’alto e imbocco in salita | Discesa guidata con zona di frenata e visuale sul ponte inferiore |
| Ponte inferiore | Rampa discendente e segnale di quota | Risalita con uscita libera e arrivo superiore schermato |
| Biforcazione laterale | Deviazione a sinistra o destra, con tracciati a larghezza piena | Convergenza orientata secondo il lato di arrivo |
| Porta nel muro | Portello sul lato vicino o lontano, soglia e percorso predefinito evidenti | Raccordo laterale o verticale secondo l’ultimo tratto effettivo |

**Un nodo, più realizzazioni.** J01 ha un ID, un’unica uscita C01, un costo aggiuntivo unico e un solo stato per obiettivi e raccolte. Prima del via preparare una ricetta di segmento per ogni arco entrante, comprese le provenienze dallo stesso lato. Le ricette possono riusare modelli. Una porzione dell’altra strada rimane visibile oltre una vetrata, una paratia o una protezione. Bloccare anche il ritorno in retromarcia, il salto con l’anello e il passaggio di proiettili. Nessun nemico o oggetto interattivo appartiene alla scenografia.

| Quando | Dati e responsabilità |
|---|---|
| Generazione G2 | Per ogni ingresso registrare ID dell’arco, tipo di accesso, connettore locale, quota, lato, sagoma percorribile, visuale alternativa, area sicura, uscita comune e versione della ricetta. Se un ingresso manca o fallisce il collaudo, scartare la regione prima della partita. |
| Cache del livello | Chiave composta da identità del piano, ID del Join e ID dell’arco entrante. Il piano comprende le versioni delle ricette. Preparare tutte le varianti come dati e condividere i riferimenti agli asset. Conservare separatamente lo stato del tentativo. |
| Impegno sul ramo | Registrare l’arco scelto. Quando l’arrivo è determinato, precaricare la variante prima che la camera veda il Join. Risolvere ogni Join con il suo arco di arrivo. Alla chiusura preparare la cache della regione successiva. Verificare anche la finestra più breve. |
| Aggancio G3–G5 | Allineare il connettore locale al tratto attivo. Attivare una sola istanza, con collisioni, pavimento, guida e camera coerenti. La coda comune si aggancia alla sua uscita. Nessun sorteggio in corsa. |
| Morte, retry e rilascio | Salvare nodo, arco entrante e posizione locale di recupero. Una morte conserva la variante. Un nuovo tentativo può cambiarla. Rilasciare le istanze solo dopo che camera, rientro e interazioni non le richiedono più. Azzerare lo stato prima del riuso. |

**Esempio di prova.** F01 conduce a tre alternative. A4 entra dall’alto, B7 dal basso e C2 da destra. Preparare tre ricette per J01. I tre tentativi devono mostrare tre ingressi differenti, la medesima uscita e lo stesso contenuto C01. Verificare che due differenti ingressi a destra siano distinguibili per ID. Provare morte durante l’approccio, sul raccordo e dopo l’uscita, retromarcia, salto e tiro obliquo. Misurare in build i picchi di memoria e il tempo di aggancio.

## 12 · Campagna e progressione continua

**Stato di P2.** Il [pianificatore](P1.md) calcola le schede e apre una tappa per volta. Le quattro tabelle condividono la sola Traversata classica. I preset di atmosfera regolano il peso dei tratti senza sentinelle e gli accenti visivi. La specializzazione per missione seguirà l’ampliamento del catalogo di avversari e tile. Il [menu e i salvataggi P2](P2.md) collegano le tappe in entrambe le modalità. Normale ripristina il numero di vite iniziali, Difficile conserva il saldo al traguardo compresi i bonus. Si riprende dalla prima tappa non superata con le vite di ingresso. Le regole seguenti comprendono le fasi successive.

Il giocatore sceglie la modalità prima della prima partita. Entrambe usano lo stesso generatore di livelli finiti e gli stessi requisiti di accessibilità, sicurezza e riproducibilità.

| Decisione | Campagna | Progressione continua |
|---|---|---|
| Durata | N livelli scelti all’avvio, con N almeno 1 | Si propone la tappa successiva dopo ogni vittoria |
| Parametri | Difficoltà, atmosfera, lunghezza, seed, versione delle regole | Indice di progressione, seed della serie e profilo di crescita |
| Piano | Calcolare subito N schede ordinate e verificarne la compatibilità | Determinare la prossima scheda dall’indice e dal seed |
| Contenuti | Preparare l’intero grafo della tappa prima del via | Stessa regola per ogni nuovo livello |
| Fine | La vittoria alla tappa N chiude la campagna | Ogni livello ha un traguardo e il giocatore può fermarsi fra le tappe |

**Proposta per la prima versione.** La difficoltà sceglie fascia, curva di pressione e limiti di complessità. L’atmosfera orienta la sequenza di temi e settori. Una campagna tesa può favorire Infiltrazione e Fuga, alternandole con un Recupero. Il tema seleziona le quattro tabelle. La missione stabilisce le condizioni di riuscita. Separare le estrazioni visive dai sorteggi di gioco. Un cambio estetico non deve spostare un pericolo.

**Dati persistenti.** Ogni scheda contiene indice, seed derivato dalla serie e dall’indice, livello di riferimento, fascia, profili di missione e tema, regole di settore, topologia, rischio, premi e arene, con relative versioni. Conservare l’impronta dell’elenco, la modalità, la tappa attiva e gli esiti. Riutilizzare il piano corrente durante un retry. In caso di incompatibilità segnalare la versione mancante e impedire una rigenerazione silenziosa. Una vittoria già registrata non può avanzare o premiare due volte.

**Costo della cache.** Calcolare subito le N schede riduce il lavoro iniziale rispetto alla materializzazione di tutte le scene. Congelare seed e versioni per ricostruire le tappe future. Generare e validare tutti i rami e i raccordi della tappa attiva prima di giocarla. Un errore di generazione non consuma vite e non modifica le tappe concluse.

**Limite attuale.** StandardLevel parte da un massimo di 13 segmenti ordinari e ne aggiunge uno ogni 10 livelli. LevelGenerationProfile rifiuta massimi oltre 4096. Il livello 40840 supererebbe il limite. Per la progressione continua separare il contatore di carriera dalla crescita della lunghezza e del rischio. Prevedere curve con tetti verificati e alternanza di temi, avversari e vincoli. Conservare l’indice reale per seed, avanzamento e cadenza dei boss. Evitare di mandare al generatore richieste fuori scala.

**Prove minime.** Ripetere lo stesso piano, riprendere dopo una sconfitta, tentare due volte la stessa vittoria, completare campagne di 1, 5 e 6 livelli, provare la transizione 40839–40840 della serie continua. Come prima ipotesi resta un boss ogni cinque tappe. Un eventuale boss extra a fine campagna, i valori di difficoltà e i preset di atmosfera restano da validare.

## 13 · Segmenti non rettilinei

**G5 in prova.** Il profilo RoadShape descrive gli arrivi e un segmento a S sgombro sul tratto comune dopo l’ultimo Join. La forma varia senza cambiare la topologia delle scelte. La [scheda G5](G5.md) distingue i dati calcolati dai vincoli per i contenuti futuri. Rimane in programma la proiezione delle matrici ordinarie su curve e la loro attivazione indipendente dai bivi.

**Obiettivo.** Variare la guida anche in un livello senza biforcazioni. Un tratto a S può avere una sola entrata e una sola uscita e continuare a usare la consueta matrice. La forma può essere sorteggiata prima di assegnare i pericoli. Il grafo continua a decidere dove si può andare. Il profilo del tratto descrive come arrivarci.

**Esperimento successivo con pericoli.** Usare lo stesso segmento di 20 colonne e 6 corsie sia rettilineo sia a S. Definire uno spostamento laterale morbido, con pendenza nulla e almeno due colonne rettilinee alle estremità. Mantenere inizialmente l’avanzamento monotono su X così che streaming e frenata restino verificabili con gli strumenti esistenti. Evitare curve che nascondono un pericolo fino a quando il giocatore non ha più tempo di reagire.

| Dato candidato | Scopo |
|---|---|
| shapeId, shapeVersion, mirror | Riprodurre la forma e il verso mantenendo un’identità stabile. Sorteggio dedicato per preservare gli altri sorteggi a parità di compatibilità. |
| controlPoints, entryTangent, exitTangent, widthProfile | Definire centro, quota, direzione e spazio laterale alla progressiva locale. Le tangenti di due segmenti adiacenti devono essere compatibili. |
| leadIn, leadOut, minimumRadius, maximumGrade | Imporre spazio libero per frenare e completare una manovra. Escludere curvature e pendenze che fanno urtare l’anello. |
| projectedLength, travelLength | Distinguere ingombro longitudinale e distanza percorsa sulla linea centrale. Calcolare la seconda dal profilo. Decidere in prova se la velocità segue la progressiva fisica o l’asse X. |
| sightDistance, allowedFootprints, allowedActions | Ricavare visibilità e ingombri verificati per cella. Scartare blocchi lunghi, torrette o salti senza una risposta praticabile. |
| minLevel, weight, cooldown, extraRisk | Governare frequenza e successione. Costo aggiuntivo iniziale zero. Aumentarlo solo se la manovra introduce rischio misurabile. |

**Impatto sui sistemi.** Usare una sola funzione che, data la distanza e la corsia, restituisca posizione, tangente, quota e larghezza. Servirà a pavimento, muri, ostacoli su più celle, motore di movimento, visuale, mira, recupero e stima dell’ingombro per il ritiro fuori campo. In G4 esistono già i campioni locali di quota e sezione dei raccordi. Le matrici ordinarie continuano a usare assi rettilinei. Le curve dovranno anche chiarire se il colpo frontale mantiene la direzione di uscita o segue la tangente istantanea della sfera al momento dello sparo.

**Criterio per promuovere la proposta.** Confrontare una stessa matrice su rettilineo e curva specchiata. Verificare continuità con i connettori, spazio del veicolo, rigenerazione del seed, mira, camera, visibilità, salto, frenata e ripresa. Pericolo incompatibile significa escludere la combinazione in generazione. Se il profilo cambia regole o posizionamenti, versionare registrazione e impronta prima di attivarlo. G5 introduce i parametri della curva in StandardJunctions e il formato v3.
