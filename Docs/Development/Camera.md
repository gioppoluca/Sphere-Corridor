# Camera e ricambio dei segmenti · Prova facoltativa

Compatibile con ART3 e ART4.1. Estrarre nella radice del progetto a Unity chiuso. Conservare una copia dei tre file C# se sono già stati modificati. Non occorre salvare o rigenerare Gameplay. Per annullare la prova ripristinare OverheadFollowCamera.cs, CorridorSegmentStreamer.cs e CorridorStreamingTests.cs dalla propria versione precedente.

## Due correzioni

- OverheadFollowCamera mantiene l'angolo determinato da Height e Depth Distance. Applica la risposta morbida solo alla coordinata X. In precedenza l'inquadratura ruotava verso un punto di mira che avanzava più rapidamente della camera. Rimangono l'anticipo in accelerazione, il limite in retromarcia e la risposta già configurata in MovementCameraDefinition. Il salto resta visibile.
- CorridorSegmentStreamer usa il limite di retromarcia come controllo preliminare. Prima di rimuovere un tratto controlla anche che il volume di tutti i suoi elementi visivi, esteso del margine di sicurezza, sia fuori dall'inquadratura. La misurazione avviene una volta per tratto posteriore, mentre il campo visivo è ricontrollato a ogni tentativo. Restano tre tratti e la sostituzione avviene prima della rimozione.

## Verifiche

1. A 16:9 avanza alla massima velocità e osserva lo spigolo lontano a sinistra. Ripeti frenando, saltando, invertendo la marcia e cambiando corsia. Le linee del pavimento devono mantenere la stessa inclinazione. Controlla pausa e ripresa.
2. Verifica anche il bordo destro oltre dieci segmenti e, se possibile, ripeti a 21:9. In Test Runner → PlayMode esegui CorridorStreamingTests. Il test supera due cicli e controlla che il tratto rimosso non intersechi più la visuale e che la rotazione resti stabile.
3. Il calcolo geometrico con camera fissa, campo verticale 50°, altezza 14 m, distanza 11 m, rileva a 16:9 circa 14,4 m tra centro e vecchia soglia. Con una base profonda 1 m e fiancate fino a 6,54 m dal centro occorrono circa 21 m incluso il margine di 2 m. Sono stime, la patch usa i volumi effettivi. Per zoom molto ampi o segmenti più corti rivalutare il numero di tratti attivi. Con futuri ostacoli mobili oltre il volume iniziale occorrerà includere tutta la corsa.
4. Se restano scatti in corrispondenza del ricambio, misurare la durata dei frame nel Profiler. La stabilizzazione angolare non elimina i picchi di costo di creazione o distruzione.

Verifiche locali limitate a compilazione C# di compatibilità e calcoli geometrici. PlayMode e build Windows da eseguire in Unity.
