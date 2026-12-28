# Decisioni tecniche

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
