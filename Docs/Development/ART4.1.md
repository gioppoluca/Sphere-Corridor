# ART4.1 · Pareti modulari

## Installazione e prova

1. Base di riferimento Unity 6000.6.0f1, Sphere-Corridor(8) con le patch fino ad ART3. Salva Gameplay, esci da Unity ed estrai lo ZIP accanto ad Assets e ProjectSettings. Conserva i .meta. Se hai modificato file presenti nello ZIP, integra le differenze. Non serve reinstallare pavimento o sfera.
2. Avvia la partita. Quando vedi il giocatore, metti in pausa con il pulsante Pausa della barra di Unity. In **Tools → Sphere Corridor → Gameplay** scegli **Place Wall Range Ahead**. La Console mostra le coordinate del tratto. L'Editor seleziona il segmento successivo. Il comando è disponibile soltanto durante Play, con Gameplay caricato. Se manca un tratto compatibile davanti, avanza e ripeti.
3. Riprendi. Il tratto è lungo 40 m. Dal suo inizio trovi due finestre vicine a 11 e 13 m e due lontane a 19 e 21 m. Prova a scorrere lungo il bordo e a saltare contro una finestra. La sfera e l'anello devono rimanere dentro anche in aria. Le aperture hanno montanti e traverse che intercettano i colpi.
4. A 25 m sul lato vicino e a 31 m sul lato lontano ci sono due pannelli con un bersaglio sporgente. Avvicinati al bordo scelto, rallenta e spara in avanti prima di arrivarci. Con le definizioni fornite bastano tre impatti. Il telaio rimane, l'inserto e la sua sporgenza scompaiono. Il secondo pannello conserva la propria salute. Il centro resta percorribile anche senza sparare. Per provare l'altro lato puoi ripetere il comando su un nuovo tratto.
5. Fermando Play si ripristina la partita normale. Il comando sostituisce solo la geometria di un'istanza. Il piano e il nome nell'overlay conservano l'identità originale. Non usare questa sessione modificata per valutare la riproducibilità del seed.

## Come comporre altre pareti

Apri Assets/_Project/Definitions/Segments/WallRangeGrid.asset come esempio. Le file Near Boundary e Far Boundary hanno 20 elementi ciascuna, numerati da 0. Ogni elemento occupa 2 m. I quattro tratti del catalogo sono invariati. Per una finestra assegna FiringWindow, per un pannello BreakawayPanel, per una parete piena StructuralWall. Una cella senza definizione lascia un bordo fisicamente vuoto e va evitata. Le finestre richiedono un telaio singolo, Blocks Actors attivo e Merge Adjacent Cells disattivato. La copertura centrale richiede Blocks Projectiles e una definizione di salute.

Per variare la resistenza duplica Definitions/Combat/WallPanelHealth e assegnala alla definizione del pannello. Latch Depth è l'ingombro del bersaglio verso la corsia, inizialmente 1,1 m. A zero rimane solo il pannello laterale. Il validatore riserva la cella marginale, verifica ingresso e uscita, vuoti e sovrapposizioni. I valori sono iniziali. Le forme e i materiali servono a collaudare la funzione prima di ART4.2.

## Collisioni e prove

La guida continua sul layer integrato Ignore Raycast va da −1 a +5 m rispetto al piano, oltre il salto previsto. I montanti sono arretrati di 4 cm per evitare spigoli a filo. Il controllo a terra, lo sparo a contatto e la traiettoria escludono questo layer. Non usarlo per pavimenti o bersagli. Nessuna modifica alle impostazioni globali. Verifica gli urti sulle giunzioni con tutte le sezioni attive, anche in retromarcia. Un colpo sopra una parete bassa può superarla.

- Test Runner → EditMode → ModularWallTests e SegmentBlueprintTests. Controlla ricostruzione, guide, pannelli indipendenti e celle di sicurezza.
- PlayMode nell'Editor → WallInteractionTests. Le sonde simulano colpi laterali attraverso il centro, contro montanti e contro parete, verificano lo sparo a contatto, la distruzione e il ripristino, oltre al contenimento di un corpo composto semplificato. Esegui anche RingContactTests, ProjectilePoolTests e CorridorStreamingTests.
- In Windows verifica il corridoio normale, il salto e lo sparo a contatto dopo più ricambi. Il comando di prova è riservato all'Editor. Nessun nemico esterno o aggancio attivo.

Compilazione C# di compatibilità effettuata fuori da Unity su una copia con riferimenti Unity disponibili, adattamento di linearVelocity e firme Editor sostitutive. La verifica in PlayMode e la build Windows restano da eseguire.
