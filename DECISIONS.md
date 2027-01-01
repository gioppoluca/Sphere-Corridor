# Decisioni tecniche

## 2027-01-01 · H1.2 e VFX1

**Avvisi.** Gli indicatori animati H1 dipendono da Animate Hazards. Il tempo mostrato nell’HUD è indipendente. La configurazione proposta tiene le animazioni attive su tutte le difficoltà, con testi e secondi solo in Facile. È possibile disabilitare tutti gli aiuti opzionali. Nessun cambio a inneschi, danni e cicli.

**Esperimento.** Prima di introdurre nuove armi usiamo il plasma frontale con due studi attivabili in sviluppo. Un solo proiettile per emissione, un solo impatto. La potenza visiva si seleziona manualmente. Il laser esistente resta istantaneo. Line Renderer per i fronti esatti, Particle System per le scintille. Valori e scelta artistica restano da collaudare.

[Avvisi](Docs/Development/H1.1.md) · [Laboratorio e prove](Docs/Art/Sphere-Corridor-VFX1-Pipeline.md)

## 2027-01-01 · H1.1 · Avvisi e tempi di attivazione

**Regola di gioco.** La difficoltà controlla separatamente avvisi anticipati e timer. Facile li abilita, Normale e Difficile li disabilitano. Anche in assenza di testo rimangono i segnali fisici che rendono la minaccia leggibile. Il debug può cambiare la visualizzazione del livello corrente senza modificare lo stato della simulazione.

**Scelte da collaudare.** Esperto segue Difficile. La distanza di attivazione iniziale rimane 13 m e i tempi mantengono i valori H1. Il primo esperimento proposto per i VFX è l’impatto del plasma sul metallo. Non è stata adottata una nuova dipendenza. [Guida](Docs/Development/H1.1.md) · [Atlante](Docs/Art/Atlas.md) · [VFX](Docs/Art/VFX.md).

## 2027-01-01 · H1 · Pericoli del corridoio

**Richiesta approvata.** Riflettori per blocchi e pareti, punte, piastra a libro, piattaforma intermittente, campi a tempo e con interruttore, due lame, sfera a moto vincolato e fumo. Solo il giocatore è bersaglio del rullo.

**Scelte da collaudare.** Una sola restituzione ritardata in direzione inversa, sfera su binario trasversale, piastra letale sul lato di arrivo, fumo esclusivamente visivo. Entrambe le barriere sono solide quando attive. Il comando a terra resta disattivato per la vita del segmento. I livelli minimi, i danni e i tempi sono valori iniziali. Il generatore prenota tutta l’area spazzata e verifica l’accesso senza equipaggiamento opzionale. [Guida e prove](Docs/Development/H1.md).

## 2027-01-01 · W1 · Anello e armamenti

**Ambito approvato.** Anello completo, agganci frontali, laterali, obliqui e posteriori, plasma, laser, onda larga e missili a ricerca. Ogni arma ha un modello distinto e una traccia leggibile per forma.

**Impostazioni da collaudare.** Un solo comando attiva le armi installate. Ogni aggancio ha la propria cadenza. La scelta in pausa è temporanea e la dotazione iniziale resta il plasma frontale. I bonus esistenti conservano le proprie regole. Si usano i collider dei quattro archi e il tipo di danno plasma. Ampiezza dell’onda, guida, danni e accesso libero all’assetto completo sono parametri di prova. Restano da decidere progressione e limiti di equipaggiamento. [Prove W1](Docs/Development/W1.md).

## 2026-12-31 · C3.4 · Visibilità dei nemici e Vespa Raider

**Decisioni approvate.** Il sorpasso non elimina un nemico visibile. La nuova Vespa attraversa il segmento all’esterno con fuoco continuo e immediato. Le pareti chiuse restano copertura. Il volo visibile e i colpi sulla parete rendono leggibile il pericolo prima del varco.

**Scelte da collaudare.** Il confine tattico del Tracker resta invariato. Raider dal livello 16, 45% degli incontri idonei, precedenza alle postazioni su rotaia e costo condiviso con la guardia. La cadenza deriva dalla tabella delle armi. [Prove e parametri](Docs/Development/C3.4.md).

## 2026-12-31 · AI3.1 · Modelli degli specialisti

Un sorgente Blender indipendente per ciascuno dei tre specialisti. La forma distingue il ruolo anche senza colore. Il collegamento visivo indica l’alleato attivo. I modelli mantengono l’ingombro fisico di AI3.1. [Sorgenti e prove](Docs/Development/SpecialistModels.md).

## 2026-12-31 · AI3.1 · Squadre e dipendenze

**Decisione approvata.** Ogni regola del catalogo rischi può richiedere altri elementi dello stesso segmento. Le presenze obbligatorie possono superare il budget. Il costo effettivo le include tutte.

**Scelte da collaudare.** Riutilizzare le presenze compatibili, risolvere anche le dipendenze indirette e scartare l’intera proposta quando la squadra non trova posto. Provare uno specialista disarmato alla volta, con ingressi ai livelli 30, 32 e 35. Nessuna compensazione sui segmenti seguenti. [Prove e parametri](Docs/Development/AI3.1.md).

## 2026-12-31 · AI3, cariche ripetute e scelte tattiche

**Decisione approvata.** La carica mancata non elimina il Ram Tracker. Il nemico conserva l’integrità residua e continua a inseguire entro il segmento. La carica riuscita conserva il comportamento di impatto di AI2.

**Scelte da collaudare.** Limitare gli scatti effettivi per unità tramite la tabella di livello, senza limitare la durata della caccia. Provare da due a quattro scatti con recupero di 0,55 s. Verificare segnalazioni locali e seconda fase dei guardiani prima di modificare la pressione del generatore. [Regole e piano](Docs/Development/AI3.md).

## 2026-12-31 · AI2, inseguimento e attacco d’impatto

**Richiesta approvata.** Dopo il sorpasso il Tracker può seguire la sfera fino al termine del segmento. Restano le protezioni dei raccordi e del respawn. Unity Behavior condivide le decisioni tra Tracker e sentinella. La navigazione alternativa usa la NavMesh locale di Unity.

**Ipotesi di collaudo.** Affiancare al Tracker armato una variante che si consuma con una carica annunciata lungo una linea fissa. Rischio, frequenza, velocità e tempi sono provvisori. Verificare in gioco sia la possibilità di schivare sia il costo della navigazione prima di estendere l’approccio. [Prove AI2](Docs/Development/AI2.md).

## 2026-12-31 · AI1, Unity Behavior per Tracker

**Direzione approvata.** Usare Unity Behavior come riferimento per le decisioni dei nemici complessi. Il primo caso è il Tracker, con priorità nel grafo e regole fisiche, tabelle di livello e tiro condivisi con gli altri nemici.

**Verifica prima di estendere.** Il prototipo usa un solo agente per Tracker, aggiornato nel passo fisico. Il vecchio ciclo è disponibile solo come riferimento in Editor. AI2 valuterà riuso sulla sentinella, costo e facilità di debug. Nessuna estensione del territorio di caccia o migrazione generale in AI1. [Piano e verifiche](Docs/Development/AI1.md).

## 2026-12-31 · C3.3, postazioni di tiro esterno

**Ambito approvato.** Postazioni fisse e mobili facoltative per lo sparo esterno. Il controllo rimane nella partita. La sfera base può evitare la Vespa senza agganciarsi.

**Scelte da collaudare.** Una sola finestra per guida, portello in copertura, tiro perpendicolare, un utilizzo per incontro, sgancio protetto e modulo laterale opzionale con cariche trasferibili. Livelli 18, 24 e 26 provvisori. Nessuna modifica all’IA del Tracker. [Regole e prove](Docs/Development/C3.3.md).

## 2026-12-31 · C2.2, Tracker

**Ambito approvato.** Cacciatore mobile con avvistamento, allerta, inseguimento limitato, memoria, rientro e reazione al pavimento rumoroso. Nessuna caccia fra rami. Il rientro dopo una morte deve restare sicuro.

**Scelte da collaudare.** Tracker opera sul rettilineo in cinque colonne per due corsie. Il sensore acustico conosce il punto che ha prodotto il rumore. Il tiro richiede visibilità diretta e un preavviso completo. Il cacciatore vicino al rientro viene disattivato senza rilascio di bonus durante la protezione. Livello 22 e rischio 5 sono valori di prova. Rotazione dei boss invariata. [Regole, parametri e prove](Docs/Development/C2.2.md).

## 2026-12-31 · C2.1, nemici mobili e superfici

**Richiesta approvata.** Superficie frenante e lancio verticale. Aracnide con blocco progressivo, cingolato con missile a ricerca distruttibile e nucleo con teletrasporto e laser ogni 30°. Tutti e tre possono diventare guardiani intermedi o finali.

**Ipotesi di collaudo.** Sblocchi dal livello 15, giro di quattro guardiani inclusa la sentinella originale. Il blocco lascia salto e tiro. Lo scudo che assorbe tutto il danno evita la rete. Il lancio si riattiva dopo l’uscita dalla tile. Le arene intermedie restano disattivate nel profilo standard. [Parametri e prove](Docs/Development/C2.1.md).

## 2026-12-30 · G6, pericoli in curva

**Richiesta approvata.** Il generatore può disporre elementi di rischio anche sul percorso a S.

**Scelte da collaudare.** Una sola S per livello, sull’ultimo tratto ordinario comune. Mantiene identità del segmento, 40 metri proiettati e budget. La forma costa zero. Dal livello 15 si estrae la forma con probabilità 65% e si riserva separatamente il 20% delle estrazioni ai percorsi senza bivi. Offset massimo standard 2,5 m. Le regole di sicurezza possono lasciare rischio inutilizzato. Solo formato grafo 4. [Prove e vincoli](Docs/Development/G6.md).

## 2026-12-30 · C3.2, Vespa

**Obiettivo approvato.** Drone alieno insettoide esterno con fuoco trasversale o obliquo attraverso i varchi e copertura fisica delle pareti.

**Ipotesi di collaudo.** Entrambi i lati, preferenza 70% per il lato alto, un incontro per segmento, finestra protetta e massimo due passaggi. La camera si allarga gradualmente sul lato vicino. Livello 14 e rischio 3 + 1 da validare. [Regole e prove](Docs/Development/C3.2.md).

## 2026-12-30 · C3.1, direzione dei varchi

**Regole approvate.** La finestra protetta ammette il fuoco in ingresso e contiene la sfera. La breccia consente il fuoco in entrambi i sensi. Uscire equivale a cadere. Il verso è locale alla parete e indipendente da chi spara.

**Scelte da collaudare.** Il limite è il centro del corpo. La breccia standard occupa due celle e costa due punti. Le finestre e i pannelli a filo senza pericolo intrinseco si aggiungono dopo i pericoli a costo positivo. Alla rottura i pannelli del tema lasciano una finestra protetta. [Configurazione e prove](Docs/Development/C3.1.md).

## 2026-12-30 · C1.6, chiusura completa e progressione

**Decisioni approvate.** Le pareti chiudono tutta la larghezza. Un impatto in movimento provoca danno. Lo schiacciamento è letale. Superata la regola di C1.3 del passaggio centrale e del ritiro al primo contatto. Attivare le formule di livello esistenti per il collaudo.

**Scelte da collaudare.** Un solo danno da impatto per coppia. Si considera schiacciato il corpo tra le teste quando il varco non può più contenerlo. Il solo anello non determina una morte. Si usa la morte ambientale anche con lo scudo. A pareti già chiuse si può attendere davanti alla barriera. Il generatore verifica arresto e attesa. Le otto curve attive mantengono i coefficienti provvisori di C1.5.

**Pianificazione approvata.** Inserire gli attacchi esterni frequenti in diagonale o perpendicolari attraverso aperture, varchi con ingresso dei soli colpi, brecce bidirezionali con uscita letale e pericoli sui tratti a S. Ampliare il catalogo prima di specializzare le tabelle dei temi. [Ordine proposto e prove](Docs/Development/Piano-sviluppo-C1.6.md).

## 2026-12-30 · C1.5, modificatori di livello

**Richiesta approvata.** Usare una struttura comune per i nemici e per gli altri elementi. Ogni voce può modificare più parametri in funzione del livello. La finestra di bilanciamento espone i parametri pertinenti.

**Scelte implementative.** Le definizioni rimangono condivise. Ogni voce calcola i propri valori per il livello. Il generatore, le verifiche di attraversamento e gli oggetti in scena usano gli stessi risultati. I guardiani conservano la programmazione delle arene. Il costo dell’arma si somma una sola volta. Le variazioni percentuali usano la base e il risultato intero si arrotonda alla fine. Le curve si fermano al limite scelto.

**Ipotesi da collaudare.** Le otto righe di esempio sono spente. Il costo di rischio e la forza restano regolabili separatamente per consentire prove controllate. [Guida e prove](Docs/Development/C1.5.md).

## 2026-12-30 · C1.4, armi e bonus prima di P3

**Regola di sviluppo approvata.** Durante la prototipazione si mantiene un solo formato corrente. Niente migrazioni, lettori storici, conversioni automatiche o rami di compatibilità per salvataggi e registrazioni precedenti. I dati esistenti non vengono cancellati. Le copie di sicurezza proteggono solo le scritture del formato corrente. Questa regola prevale sulle precedenti indicazioni di compatibilità.

**Decisioni approvate.** Tutte le armi leggono i valori da tabella. Le varianti dello stesso avversario possono avere costi diversi in funzione dell’arma. Un nemico eliminato è morto o distrutto per qualsiasi causa. Solo alcuni avversari rilasciano bonus. Le regole di trasferimento tra livelli provengono dalla tabella dei bonus.

**Scelte iniziali da collaudare.** Un portatore al massimo per tratto ordinario. Riparazione immediata, scudo di livello, cariche residue di laser e tiro obliquo trasferibili nella stessa serie. Catalogo 8, chiave strutturale 4, Traversata 5, checkpoint 2. [Tabelle e collaudo](Docs/Development/C1.4.md).

## 2026-12-30 · C1.3, pareti mobili

**Ambito approvato.** Introdurre una trappola a due pareti nella generazione dinamica prima di P3.

**Realizzazione.** Una sola estrazione, un solo prezzo e una sola sequenza temporale per le due pareti. Il generatore verifica entrambe le fasce percorse, la frenata e la via centrale con la sfera iniziale. Il primo contatto durante la chiusura o la tenuta ordina il ritiro di entrambe le pareti e invia un solo pacchetto di danno, anche con più collider. Alla morte si interrompe la sequenza già attiva.

**Ipotesi di collaudo.** Dal livello 18, costo 5, peso 8, un’attivazione per incontro. Restano aperti i 4 metri centrali. Catalogo 7, chiave strutturale 4, tabella Traversata 4. [Prova guidata e parametri](Docs/Development/C1.3.md).

## 2026-12-30 · C1.2, torrette e campo antiscudo

**Approvato.** Il campo antiscudo può apparire sempre, anche senza scudo o a carica zero. La fornitura dello scudo resta nel lavoro sui bonus. Il campo non danneggia lo scafo, non crea una protezione e non la ricarica. Questa decisione sostituisce l’esclusione provvisoria di C1.1.

**Attuazione.** Due varianti fisse condividono tiro e salute con la sentinella mobile. La mira resta sul punto segnalato per l’intera salva. Il generatore considera costo, sblocco, tempo per schivare e durata dell’intera sequenza. Solo i droni rispondono all’allarme.

**Ipotesi di collaudo.** Livelli 12 e 16, costi 4 e 6, pesi 8 e 6. Il catalogo 6 conserva la chiave strutturale 4. Progressi separati dal catalogo 5. [Parametri e prove](Docs/Development/C1.2.md).

## 2026-12-30 · C1.1, superfici attive

**Approvato.** Anticipare le superfici rispetto a P3. Aggiungere anche il pannello rumoroso con richiamo delle sentinelle.

**Attuazione.** La singola casella da 2 × 2 m ha un supporto proprio. Il contatto viene valutato dal motore fisico. Un salto completo evita l’attivazione. Il generatore prenota una via alternativa, lascia spazio di recupero per scivolamento e spinta e ammette l’allarme solo in presenza di una pattuglia udibile. La sentinella si muove verso la sorgente entro la propria zona. Tiro e visibilità seguono le regole ordinarie.

**Ipotesi di collaudo.** Prezzi, durate e pesi sono provvisori. La sfera iniziale conserva 5 punti scafo e nessuno scudo. Il campo antiscudo è provabile in partita singola con lo scudo diagnostico. Ha peso zero nella tabella Traversata della campagna e della serie continua finché manca l’equipaggiamento. L’indice del catalogo passa a 5. La chiave strutturale resta a 4. Le nuove partite si salvano separatamente da P2. [Guida e risultati](Docs/Development/C1.1.md).

## 2026-12-29 · P2, vite tra livelli

**Approvato.** In Normale la tappa successiva ripristina le vite iniziali. In Difficile si trasferisce il saldo esatto al traguardo, inclusa la vita attiva. Con 3 iniziali, 2 bonus e una perdita, la tappa successiva inizia con 4. La regola riguarda le vite e lascia invariata la gestione dell’integrità.

**Implementato.** La regola è configurata per fascia in StandardCampaign e registrata nella partita salvata separatamente dall’identità del tracciato. La campagna si conclude alla tappa scelta. La serie continua apre una tappa per volta. Ogni modalità conserva un solo progresso locale. La vittoria fa avanzare una sola volta dopo scrittura riuscita.

**Scelte iniziali da collaudare.** Facile eredita il ripristino ed Esperto il riporto. A zero vite, un nuovo tentativo riparte dalla tappa corrente con le vite d’ingresso. La stessa regola vale per le interruzioni. Limite del menu di 99 tappe per campagna, valore proposto 6, passaggio automatico dopo 5 secondi. [Guida e verifiche P2](Docs/Development/P2.md).

## 2026-12-29 · P1, piano di campagna

**Approvato.** Preparare le tabelle con i contenuti classici. Introdurre le specializzazioni quando saranno disponibili più nemici, tile e situazioni. La sentinella rimane l’unico avversario ordinario. La missione è raggiungere il traguardo.

**Implementato.** Ogni tappa deriva dal seed della serie e dal suo indice. Campagna e serie continua usano la stessa funzione. Il piano blocca i riferimenti alle regole e verifica la struttura delle tappe. Il grafo completo viene costruito all’apertura di ciascuna tappa. Un retry conserva il grafo. Boss ogni cinque livelli secondo StandardLevel. Menu, salvataggio e vittoria registrata una sola volta restano in P2.

**Da tarare.** Pressione per fascia, limite dei bivi nella fascia 0, tre preset e accenti della barra sono ipotesi per i [collaudi P1](Docs/Development/P1.md).

## 2026-12-29 · G5, bivi in sequenza e strade curve

**Decisioni del giocatore.** Chiudere ogni bivio prima del successivo. Sono ammesse al massimo sei uscite affiancate nel medesimo bivio. La lunghezza dei singoli rami è indipendente. Il divisorio è ammesso anche al rientro e termina al ricongiungimento. Il ramo escluso appare per un tratto ed è inaccessibile. Distinguere le quote tramite ponte, spalle e parapetti. Introdurre ora gli attributi delle curve.

**Scelte tecniche in prova.** Le uscite multiple usano la famiglia classica. Porte e salti mantengono due azioni. La generazione prepara tutti gli archi e le ricette prima del via. Solo le istanze del bivio prossimo sono precaricate perché la coordinata del successivo dipende dalla strada scelta. Cambiare regione conserva vite e storico. La prima S è un segmento comune supplementare senza pericoli. Il budget delle matrici rimane invariato. Velocità e distanze del gioco seguono X. Le quote, le soglie dal livello 15 e i valori di [G5](Docs/Development/G5.md) richiedono verifica in gioco.

## 2026-12-29 · G4, accessi e quote

**Direzione confermata.** Il collaudo di G3 ha dato esito positivo. Rimangono in backlog la leggibilità del Join sul percorso principale e la possibilità di segmenti ordinari non rettilinei. Una curva potrà variare il tracciato anche in assenza di una scelta. La coerenza del grafo continua a essere logica.

**Implementazione.** La partita attiva le famiglie previste dal profilo e accetta le registrazioni G2 verificate. Sui passaggi verticali decide l’altezza effettiva del veicolo al bordo. Per le porte conta la distanza laterale verso il muro segnalato. Il recupero conserva ramo e quota. Il trasferimento laterale riallinea la camera una sola volta. [Guida e verifiche G4](Docs/Development/G4.md).

**Valori da validare alla guida.** Soglia porte di 3 m, margine di 5 cm sul salto della discesa, segnali a 1,5 e 2 m dal bordo, dissolvenza di 0,28 s. Le ipotesi per i segmenti curvi sono descritte nel [piano operativo](Docs/Development/Piano-grafo-e-missioni.md), sezione 13. Nessun campo di tracciato aggiuntivo viene ancora serializzato.

## 2026-12-29 · G3, attraversamento del bivio classico

**Ambito attuato** · Un solo Fork classico e un Join logico. Il piano comprende entrambe le alternative prima della partenza. Ogni tentativo registra una scelta. La morte locale la conserva e il retry la riapre. Il rientro usa l’istanza dell’arco percorso e la coda comune mantiene gli stessi contenuti.

**Ipotesi di collaudo** · La scelta si blocca 6 m prima del divisorio e una posizione centrale favorisce A. La soglia iniziale verso B è 0,25 m. I due valori sono regolabili in StandardRun. Si mantiene il sorteggio G2 e si usa il percorso lineare quando la generazione richiede un accesso di G4. Un file v2 esplicito incompatibile viene rifiutato. [Prove e criteri G3](Docs/Development/G3.md).

## 2026-12-29 · G2, modelli speciali e rischio aggiuntivo

**Decisioni di prodotto che aggiornano le revisioni precedenti**

- Il divisorio centrale è ammesso nel solo bivio classico. Uscita dritta e diagonale tornano a larghezza piena. Prevedere anche discesa con salto per proseguire in quota, piattaforma da raggiungere saltando e porta marcata ad apertura o trasferimento. Dissolvenza e spostamento della camera seguono la scelta.
- Fork e Join usano modelli standard. Ciascuno può aggiungere un costo da zero al tetto di profilo. Nessuna modifica alle quote delle matrici ordinarie. J01 si conta una volta, anche con due varianti d’arrivo.
- Preferire un rientro coerente con la provenienza e la barriera visibile sull’altra strada. Mantenere spazio per la frenata. Nessun requisito di ricongiungimento geometrico globale.

**Implementazione e ipotesi**

- G2 è un’anteprima binaria con esportazione verificata. La partita resta G1. Le quote, i pesi, le soglie, le dimensioni locali e le curve di costo sono ipotesi di collaudo. [GDD 0.6](Docs/Sphere_Corridor_Game_Design_Document_v0.6.docx), E.15 e [dettagli G2](Docs/Development/G2.md).

## 2026-12-29 · G1, rientri e campagne

**Direzione approvata**

- Percorsi superiori e inferiori, biforcazioni laterali classiche e porte sui muri. Il Join mostra gli altri percorsi inaccessibili e riporta il veicolo in quota o in asse secondo l’arrivo. Preparare tutte le varianti e agganciare in partita quella corrispondente al ramo effettivo.
- Aggiungere una campagna di N livelli calcolata all’avvio, configurabile per difficoltà, atmosfera e lunghezza. Conservare anche la progressione continua attraverso livelli finiti. [GDD 0.5](Docs/Sphere_Corridor_Game_Design_Document_v0.5.docx), E.13–E.14.

**G1 implementato**

- Il grafo del percorso unico si ricava dalla registrazione v1. I nodi condividono le matrici esistenti. La sequenza in memoria conserva gli archi di arrivo. I dati del tentativo restano separati. [Prove](Docs/Development/G1.md).

**Proposta da verificare**

- Un Join logico con ricette distinte per arco entrante. Preparare ogni ricetta prima del via e istanziare solo la variante visibile. Per la campagna preparare N schede e generare il grafo completo della tappa attiva prima di giocarla. Curve limitate per la progressione continua. Cadenza boss iniziale invariata, finale speciale da valutare. [Piano](Docs/Development/Piano-grafo-e-missioni.md), sezioni 11 e 12.

## 2026-12-29 · Temi e rischio dei percorsi · GDD 0.4

**Direzione approvata**

- Ogni tema indirizza quattro tabelle di selezione distinte per pericoli, nemici, situazioni e grafica. Un ramo può avere una propria identità visiva.
- Le alternative sono generate prima della partita. Rispetto al tratto principale possono avere più o meno segmenti. Ogni segmento ordinario riceve il rischio secondo il metodo standard. I rami possono avere rischi diversi. Il giocatore percorre una sola alternativa per bivio.
- Il totale del grafo conta una volta ogni nodo. Il totale del percorso esclude i rami scartati. I raccordi di scelta e rientro restano neutri. Contabilizzare a parte le arene e distinguere il rischio previsto da quello collocato.

**Ipotesi di implementazione da verificare**

- Sorteggiare uno scarto di lunghezza fra quelli ammessi. Conservare il ritmo del piano principale e riprendere da ogni uscita del bivio il calcolo del resto accumulato fino a quel punto. Generare elementi e posizioni indipendentemente su ciascun ramo. Al rientro mantenere la coda comune preparata prima della partita.
- Numero di uscite, soglie, distribuzione degli scarti e pesi delle [tabelle tematiche](Docs/Development/ThemeProfiles.design.json) sono esempi da provare. Vedere [GDD corrente](Docs/Sphere_Corridor_Game_Design_Document_v0.5.docx), E.11 ed E.12.

## 2026-12-29 · Visione di prodotto e percorsi

**Direzione approvata dal responsabile del progetto**

- Prima della partita generare tutti i percorsi a partire da regole e singoli elementi, con alternative attivate da un livello configurabile. Sono previsti più fork, ricongiungimenti comuni, rami a quote e di lunghezze differenti, ciascuno con una propria identità visiva. Conservare tutta la larghezza del corridoio. Esclusa la divisione longitudinale del singolo segmento mediante muro.
- Il grafo esprime connessioni logiche. A4 e B7 possono entrambi condurre a J01. Non esiste un requisito di corrispondenza delle coordinate mondiali tra rami. Serve continuità locale sul percorso effettivamente seguito. I raccordi di scelta e di rientro non consumano rischio.
- Sono previste postazioni fisse e mobili per tiro esterno nel normale gioco, senza minigioco. Prima si impara a evitare gli attacchi, poi a contrattaccare. Approvate come famiglie di prodotto le armi, i bonus, gli avversari mobili e in caccia, le missioni e i settori descritti nel [GDD corrente](Docs/Sphere_Corridor_Game_Design_Document_v0.5.docx), appendice E. Dettagli da validare per singola funzionalità.
- Restano tre vite iniziali, tentativi gratuiti e divieto di vendita di vite o rientri. L'eventuale recupero di una vita con un bonus di gioco richiede una regola di assegnazione prima dell'attivazione.

**Proposta tecnica da collaudare**

- Proposta storica superata dalla revisione 0.4. È stata abbandonata la ripartizione dello stesso importo fra alternative.
- [Piano e prove](Docs/Development/Piano-grafo-e-missioni.md) · [Backlog](Docs/Development/Backlog-grafo.md) · [Esempio interattivo](Docs/Development/Sphere-Corridor-Piano-Grafo-v0.5.html)

## 2026-12-29 · M4.6

- Le arene generate confinano lo scontro, sospendono la crociera e mantengono i danni al rientro. Il varco anteriore si apre alla sconfitta del guardiano. La guida normale torna oltre l’uscita e la vittoria richiede il traguardo. Il guardiano derivato dalla sentinella, la guida a 8 m/s, i 9 e 15 HP e il rischio extra 6 e 10 sono ipotesi da collaudare. [Collaudo](Docs/Development/M4.6.md).

## 2026-12-29 · M4.5

- StandardRun attiva il generatore verificato. Il caso iniziale di collaudo è livello 11, fascia 1, seed 2201. Le riserve per le arene sono tratti percorribili da 40 m fino a M4.6. La ripetizione conserva il piano e ricostruisce lo stato di gioco. Il respawn resta locale. [Dati e collaudo](Docs/Development/M4.5.md).

## 2026-12-28 · M4.4

- Il seed guida i sorteggi. La disposizione generata e la partita riproducibile hanno impronte distinte. La ricarica richiede profili compatibili e il confronto con la rigenerazione completa. Le proposte per superfici, torrette e trappole restano esterne al catalogo. [Dati e collaudo](Docs/Development/M4.4.md).

## 2026-12-28 · M4.3

- Il generatore in anteprima verifica la manovra a velocità di crociera con la sfera e il plasma di base. Si mantiene il confronto con M4.2. Sono da collaudare la visuale di 13 m, il margine di 10 cm e il limite di un salto o una raffica per tratto. I punti residui restano inutilizzati. [Dati e collaudo](Docs/Development/M4.3.md).

## 2026-12-28 · M4.2

- Confermato il collaudo di M4.1. Ogni tratto ordinario è composto in memoria a partire da pavimento e pareti di base. La scelta spaziale segue quella del tipo e usa un flusso distinto. Le due corsie libere continue e la colonna di separazione sono ipotesi conservative per la prova geometrica. [Dati e collaudo](Docs/Development/M4.2.md).

## 2026-12-28 · M4.1

- Il generatore dinamico costruirà ogni tratto ordinario scegliendo prima gli elementi e poi le coordinate. Le matrici esistenti restano nel percorso giocabile fino all’integrazione. M4.1 introduce profilo, catalogo dei singoli elementi e anteprima logica separata. Il rischio ordinario esclude baie e arene. Distribuzione uniforme, limiti, sblocchi e cadenze di riuso sono impostazioni iniziali da collaudare. [Dati e collaudo](Docs/Development/M4.1.md).

## 2026-12-28 · ART6

- La sentinella usa la lega spazzolata sulle turbine e due inserti Chip004 con materiale AmberCircuit. La segnalazione luminosa resta indipendente. SafetyOchre conserva le assegnazioni ambientali. La leggibilità alla distanza di gioco resta da provare. [Guida e verifiche](Docs/Development/ART6.md).

## 2026-12-28 · M3.5.3 e M3.5.4

- Confermato il collaudo di M3.5.1 e M3.5.2. L'avvio e il traguardo usano due matrici dedicate da 40 m, con suolo continuo e ruoli espliciti. La vittoria si attiva al passaggio del centro della sfera viva sulla linea, anche in salto. La ripetizione del piano è riservata ai cataloghi di prova privi di estremi.
- Come impostazione iniziale da collaudare, StandardRun conta 12 segmenti totali, di cui 10 intermedi. I centri delle fasce distano 440 m. Il profilo usa generatore 2 e contenuti 3. La selezione conserva i vincoli durante un massimo di otto tentativi deterministici per risolvere i vicoli ciechi. La composizione per budget rimane in M4. [Configurazione e prove](Docs/Development/M3.5.3-4.md).

## 2026-12-28 · M3.5.1 e M3.5.2

- **Decisione approvata sulle vite.** La partita parte con tre vite totali, compresa quella attiva. Le prime due morti comportano un rientro locale. La terza chiude il tentativo. I nuovi tentativi sono illimitati e gratuiti, con ripetizione dello stesso seed. Nessuna vendita di vite o rientri. Questa decisione aggiorna la regola di sconfitta alla prima morte e la voce sulle vite del GDD v0.2 (§3.5, §15.3 e tabella Lives/energy). Integrità e scudo restano indipendenti dalle vite.
- Il rientro conserva il corridoio e i danni già inflitti. Dopo una caduta cerca terreno sicuro per ripetere il salto. Protezione di 2 s e rincorsa di 4 m sono valori iniziali da collaudare.
- La soluzione tecnica per M3.5.2 usa bonus fissi e percentuali per fonte, effetti sul bersaglio dopo danno non letale e tempo di simulazione per le scadenze. Le ricette rimangono condivise, gli effetti attivi sono individuali. [Dettagli e prove](Docs/Development/M3.5.1-2.md).

## 2026-12-28 · M3.4

- Confermato il collaudo di ART5. La sentinella interna usa il sistema di danni e di proiettili esistente in un tratto di prova temporaneo. Costo 3, fascia minima 1 e preavviso di 0,75 s sono ipotesi da collaudare. La crescita del rischio e la selezione degli elementi sono pianificate in [M4](Docs/Development/Generazione-per-rischio.md). Le curve e i parametri dei bonus restano da scegliere.

## 2026-12-28 · ART5

- ART5 mantiene il catalogo standard e usa un tratto temporaneo per provare le nuove interazioni. Separiamo la capsula del poligono dalla cassa che si rompe al contatto. Gli FBX delle strutture sono visivi e i collider dipendono dalle definizioni. La paratia controlla il passaggio prima della risalita. Ipotesi da collaudare con la sfera iniziale incluse nella [guida ART5](Docs/Development/ART5.md).

## 2026-12-28 · ART4.2

- Confermati il comportamento di ART4.1 e la camera stabilizzata dopo la prova di gioco. Le pareti mantengono le collisioni separate dal rivestimento. Ogni pannello può avere un bersaglio sporgente o essere a filo. Gli oggetti su più celle hanno un ancoraggio e un modello al centro del rettangolo. Il tiro obliquo è una prova temporanea di debug, con 45° come valore iniziale da verificare. [Installazione, comandi e prove](Docs/Development/ART4.2.md).

## 2026-12-27 · ART4.1

- Le pareti separano la guida del veicolo dalla copertura dei colpi. La guida usa Ignore Raycast, i telai restano fisici e gli inserti hanno salute indipendente. Il tratto dimostrativo è temporaneo. Dimensioni e resistenza sono ipotesi da collaudare. [Guida e verifiche](Docs/Development/ART4.1.md).

## 2026-12-27 · ART3

- Separiamo le piastre visive da 2 × 2 m dal supporto fisico unito per corsia. Ogni definizione può indicare il modello ordinario e il modello immediatamente prima di un vuoto. P1 per la corsia e P2 con bande trasversali prima del salto sono valori iniziali da collaudare. Nessuna modifica alle matrici o alle proprietà di movimento. [Guida e verifiche](Docs/Development/ART3.md).

## 2026-12-27 · ART2.2.2

- L’anello rimane rigido. Quattro collider convessi condividono il corpo del veicolo e si attivano con le rispettive sezioni. La bocca di fuoco è fissata alla faccia dell’emettitore. Un colpo già a contatto verifica il bersaglio prima di iniziare la traiettoria. La prova in gioco deve valutare l’ingombro negli spigoli e durante i salti. [Guida e verifiche](Docs/Development/ART3.md).

## 2026-12-27 · ART2.2.1

- Il rotolamento delle placche segue la distanza con segno lungo X a terra. La velocità laterale Z determina solo un’inclinazione reversibile intorno a X. La posa mantiene la correzione iniziale del modello. Anello, origine di tiro e corpo fisico restano indipendenti.
- Inclinazione massima iniziale di 10° da verificare in partita. Il valore zero mantiene orizzontale l’asse della corazza. [Verifica della rotazione](Docs/Development/ART2.2.1.md).

## 2026-12-27 · ART2.2

- Adottiamo un anello componibile che segue il veicolo mentre la corazza rotola. Il supporto frontale è sempre presente. Gli agganci aggiuntivi e le sedici piastre sono elementi visivi indipendenti.
- Proponiamo la ceramica iniziale, una variante mista e la grafite C. Combinazioni, durata del lampo e compressione sono ipotesi da provare. Progressione e vantaggi di gioco restano da decidere. [Installazione e collaudo](Docs/Development/ART2.2.md).

## 2026-12-27 · ART1

- Separiamo i sorgenti Blender in ArtSource dai modelli FBX in Assets. Materiali condivisi e scena di studio usano collegamenti relativi. I materiali URP rimangono esterni ai modelli. Lo studio non entra nelle scene di gioco. Le finiture iniziali sono proposte modificabili. [Procedura e verifiche](Docs/Development/ART1.md).

## 2026-12-26 · OSS5

- Sostituiamo la coda della fabbrica dei proiettili con UnityEngine.Pool.ObjectPool senza introdurre dipendenze esterne. Conserviamo IProjectileFactory, prefab, parametri e simulazione dei colpi. La generazione dei segmenti resta separata.
- Prepariamo 12 istanze distinte e conserviamo fino a 32 istanze inattive. Il numero di colpi in volo può superare la capacità di conservazione. Il picco e le creazioni successive alla preparazione ripartono a ogni nuova scena Gameplay.
- SaintsField controlla prefab e capacità. In sviluppo pool.status legge la fabbrica effettiva dell'arma. [Criteri di collaudo](Docs/Development/OSS5-Projectile-Pool.md).

## 2026-12-26 · OSS4

- Adottiamo SaintsField 5.33.4 per i riferimenti obbligatori, i messaggi delle regole esistenti e la visibilità dei campi di raffica. Manteniamo il formato dei dati Unity e gli Inspector specializzati. SaintsEditor globale resta disattivato.
- Il profilo GameplayValidation viene eseguito su richiesta. Il catalogo è verificato tramite il collegamento dello streamer. I controlli runtime restano attivi. Nessun blocco automatico della build durante il periodo di collaudo.
- Verificare in Unity l'assenza di falsi positivi e interferenze, poi entrambe le build Windows. [Procedura OSS4](Docs/Development/OSS4-SaintsField.md).

## 2026-12-26 · OSS3

- Prova di In-game Debug Console 1.9.1 in Editor e Windows Development. L'archivio UPM locale mantiene la versione riproducibile e non richiede un registro aggiuntivo. Conserviamo AppLog e separiamo la dipendenza in SphereCorridor.Diagnostics.
- I sette comandi leggono lo stato della partita. L'apertura sospende la simulazione, preserva la pausa precedente e isola gli input. Il tasto principale è F12 con alternativa F11 se F12 è già assegnato.
- Le scene persistenti restano immutate. L'Editor inserisce i componenti nelle copie di sviluppo. Per le release filtra entrambe le assembly e controlla il rapporto di build.
- Adozione definitiva subordinata a collaudo Windows, isolamento della release e costo misurato. Procedura in [OSS3](Docs/Development/OSS3-Console.md).

## 2026-12-26 · OSS2 e corridoio

- Usiamo Microsoft.Unity.Analyzers tramite l'integrazione Visual Studio esistente e condividiamo le priorità in .editorconfig. Una seconda installazione nel compilatore Unity richiederebbe una verifica separata di compatibilità e duplicazioni.
- Gli ID dei tratti descrivono ciò che il giocatore incontra. La migrazione conserva ordine, pesi, geometrie, seed 2201, versione generatore 1 e versione contenuti 2 per riprodurre le scelte originarie. Gli ID precedenti sono riconosciuti solo dalla conversione. Un eventuale salvataggio esterno basato sulle vecchie stringhe richiederebbe conversione.
- Una singola procedura nell'Editor governa l'aggiornamento della scena tramite il componente di revisione. L'anteprima è ricostruibile. Il catalogo è la fonte delle definizioni e tutti i collegamenti di adiacenza devono essere risolvibili al suo interno.
- Si conserva la finestra di tre tratti. Solo lo sviluppo può ripetere i dieci elementi del piano. Nessun cambiamento alle regole di difficoltà o al salto previsto.
