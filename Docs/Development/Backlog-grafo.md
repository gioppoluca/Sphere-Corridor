# Backlog di progetto · Superfici e sviluppi successivi

**[C2.1](C2.1.md)** · Primo collaudo sui cinque nuovi elementi e sui guardiani. Ripetere i [controlli in curva](G6.md) con i seed aggiornati. Restano aperti C1.7, C2.2, C3.3, C4, P3 e M5.

Il [piano operativo](Piano-grafo-e-missioni.md) contiene dipendenze, valori illustrativi e prove di uscita. Il catalogo di prodotto è nel [GDD 0.6](../Sphere_Corridor_Game_Design_Document_v0.6.docx), appendice E.

## Stato al 31 dicembre 2026

Il [piano attuale](Piano-sviluppo-C1.6.md) definisce l’ordine di lavoro dopo C1.6. I riferimenti alle versioni precedenti documentano i collaudi storici. Si mantiene il solo formato corrente.

- [x] [C1.6](C1.6.md). Otto modificatori attivi in serie e campagna. Chiusura totale, danno da urto, schiacciamento letale e attesa verificata in generazione.
- [ ] C1.6 in Unity. Controllare collisioni, scudo, frenata a 11 m/s, rientro e segnalazione della manovra.
- [ ] C1.7. Diagnostica degli elementi assenti e programmazione delle arene intermedie.
- [x] [C3.1](C3.1.md). Varchi protetti e brecce bidirezionali sui rettilinei.
- [x] [C3.2](C3.2.md). Drone esterno con fuoco obliquo o perpendicolare. Confrontare i due lati in Unity.
- [x] [G6](G6.md). Matrici di rischio e supporti curvi, con e senza bivi.
- [ ] G6 in Unity. Verificare visibilità, salto, schivata, attesa, tiro e recupero. Prima degli oggetti estesi, controllare l’ingombro nelle due direzioni.

- [x] C2.1. Tre avversari mobili, rotazione dei guardiani e due tile.
- [ ] C2.1 in Unity. Verificare visibilità degli avvisi, intercettazione da fermo e in corsa, fuga dalla rete, atterraggio e arene.
- [ ] C2.2. Percezione, allarme e cacciatori.
- [ ] C3.3. Postazioni fisse e mobili senza minigioco. Armi laterali.
- [ ] C4. Specializzare le quattro tabelle per missione. Poi P3 per le curve definitive e M5 per la build di prova.

- [x] G0. Riferimenti esterni della base M4.6 registrati prima delle modifiche.
- [x] G1. Grafo lineare, arco di arrivo, arene per ruolo, diagnostica e confronto su 1.120 combinazioni.
- [ ] G0–G1. Concludere il [collaudo Unity](G1.md) su M4.6 e G1, comprese vite, ripetizioni, arene e traguardo.

## Percorsi

- [x] G2. Anteprima di una regione binaria, cammini verificati, ricette di raccordo e confronto registrazioni v1 e v2. [Guida e collaudo](G2.md).
- [x] G2a. Scarti di lunghezza, budget ordinari indipendenti, costi aggiuntivi, cooldown alle due estremità e prove 4/7 e 4/2.
- [ ] G2 in Unity. Verificare finestra, importazione dei cinque esempi, riesportazione e regressione della partita G1.
- [x] G2b, base classica di P1. Quattro tabelle per Traversata e sorteggio grafico indipendente.
- [ ] G2b, specializzazione dopo nuovi contenuti C1 e C2. Ampliare nemici, tile e situazioni prima di abilitare i profili tematici in ThemeProfiles.design.json. GDD E.11 ed E.12.
- [x] G2c, dati. Due varianti indicizzate dall’arco entrante, schemi delle sezioni e spazio di arresto. Ricette nel JSON v2.
- [x] G2c, integrazione G3. Cache delle due istanze, scelta unica per tentativo, ripresa e retry.
- [x] G3 in Unity. Riscontro positivo del giocatore sulla prova del bivio classico. Conservare la [lista dei controlli](G3.md) per le regressioni.
- [x] G5, geometria. Confluenza visibile da ogni arrivo, mediana a termine, spalle e travi sui due piani. Verifica visiva aperta.
- [x] G5, profilo non rettilineo e prima S libera.
- [ ] Curve con matrice ordinaria. Verificare visibilità per cella, tiro, ingombri multipli, connettori e attivazione anche senza bivi. Vedere il [piano](Piano-grafo-e-missioni.md).
- [x] G3, codice. Bivio classico in scena con muro centrale limitato al Fork, uscita dritta e diagonale, allargamento, guida della camera, barriera sul ramo escluso, rientro e frenata.
- [x] G4, codice. Discesa, ponte d’atterraggio, porta ad apertura e trasferimento, rientri e diagnostica.
- [x] G4. Primo collaudo del giocatore. La leggibilità di rientri e dislivelli ha richiesto la revisione G5.
- [x] [G5, codice](G5.md). Bivi successivi senza annidamenti, da due a sei uscite nel classico, identificazione di ciascun arrivo e distanze minima e massima.
- [ ] G5 in Unity. Provare visuale, camera e anello alle velocità estreme. Misurare in build i costi della cache al passaggio da sei a sei e il tempo di preparazione del livello.

## Campagne e modalità continua

- [x] [P1](P1.md). Piano iniziale di N tappe, verifica dei profili, generazione della tappa selezionata, anteprima, JSON e comandi di prova. La serie continua risolve una tappa con lo stesso generatore.
- [ ] P1 in Unity. Verificare anteprima, caricamento da console, prova della tappa 5 e della tappa 6, ripetizione del percorso e riapertura di un piano esportato.
- [x] [P2](P2.md). Scelta della modalità, salvataggi separati, ripresa, nuovo tentativo, vite per difficoltà e avanzamento unico. Verificate campagne da 1, 5 e 6 tappe con il simulatore esterno.
- [ ] P2 in Unity. Verificare il menu con tastiera, mouse e gamepad. Ripetere il caso 3 + 2 − 1 con riavvio, la pausa, il recupero di un salvataggio e la conclusione delle campagne. Misurare il passaggio tra scene in build Windows.
- [x] [C1.1](C1.1.md) prima di P3. Sei superfici implementate, allarme locale, preavviso e prove sui budget.
- [ ] C1.1 in Unity. Verificare entrambi i seed, confrontare simboli e HUD in movimento, verificare contatto, allarme, caduta e rientro.
- [x] [C1.2](C1.2.md). Torrette a impulso e a raffica, campo antiscudo attivo in ogni modalità. La fonte di scudo è disponibile da C1.4.
- [ ] C1.2 in Unity. Verificare i due seed, la visibilità della linea, la schivata di tutta la raffica e il rientro. Confrontare il rischio assegnato con quello percepito senza scudo.
- [x] [C1.3](C1.3.md). Pareti mobili accoppiate, verifica della frenata e passaggio centrale sostituito dalla chiusura completa in C1.6.
- [ ] C1.3 in Unity. Usare i nuovi criteri di C1.6 per centro, frenata e impatto laterale. Verificare che l’anello non resti incastrato e che il rientro non riattivi la coppia.
- [x] [C1.4](C1.4.md). Sette armi da tabella, rischio per equipaggiamento, portatori deterministici, quattro bonus e trasferimento configurabile.
- [ ] C1.4 in Unity. Controllare editor, mira laser, rilascio alla morte, raccolta con collider multiplo, scudo, cariche, ripresa e ritentativo. Misurare i primi valori in gioco.
- [x] [C1.5](C1.5.md). Parametri condivisi e modificatori per livello su 24 voci. Esempi attivati in C1.6.
- [ ] C1.5 in Unity. Verificare anteprima, prove Edit Mode e Play Mode, sentinelle, pareti e bonus tra livelli.
- [ ] P3. Misurare il rischio utilizzato per fascia e causa di esclusione. A livello 100, su 48 campioni per configurazione e 1.050 segmenti ordinari, il generatore esterno ha speso 13.976 punti su 28.644 (48,79%). Con gli otto esempi attivi ne ha spesi 14.434 (50,39%). Individuare i limiti prima di modificare pesi e budget. Conservare i vincoli di attraversamento.
- [ ] P3 dopo P2 e i collaudi C1, incluso C1.6, dopo le nuove famiglie di pericoli. Separare indice della serie e curve limitate di lunghezza e rischio. Provare la soglia 40839–40840 con StandardLevel e mantenere la cadenza dei boss. Verificare memoria, tempi di generazione e varietà.

## Famiglie approvate da realizzare per incrementi

- [ ] C1, altre famiglie. Altre armi, proiettili, danni ed effetti, ricompense e moduli. GDD E.4–E.6 ed E.9.
- [ ] C2. Avversari mobili, percezione e caccia persistente. GDD E.8.
- [ ] C3. Attacchi esterni, postazioni fisse e mobili, armi laterali. GDD E.7.
- [ ] C4. Sette missioni, varianti di settore e boss. GDD E.3, E.9 ed E.10.
- [ ] Conservare i criteri M5 per build e prova esterna. Nessun valore di bilanciamento è definitivo.
