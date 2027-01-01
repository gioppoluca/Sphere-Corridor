# ART4.2 · Pareti modulari e prova del tiro obliquo

## Prima partita

1. Base di partenza Unity 6000.6.0f1 con ART4.1 e la correzione della camera. Salva il lavoro ed esci da Unity. Estrai la patch nella radice di Sphere Corridor, accanto ad Assets e ProjectSettings. Mantieni i file .meta. Se hai modificato file omonimi, integra le differenze. L'unica griglia aggiornata è WallRangeGrid, dedicata ai test.
2. Riapri il progetto, attendi l'importazione e, fuori da Play, esegui **Tools → Sphere Corridor → Gameplay → Install Modular Walls**. Il comando usa i riferimenti reali degli FBX dopo l'importazione, compila i campi vuoti delle quattro definizioni e le salva. Puoi rieseguirlo. I modelli già assegnati vengono conservati. Non occorre reinstallare sfera e pavimento.
3. Entra in Gameplay. Le pareti visibili nell'anteprima salvata possono essere ancora geometriche. Durante Play il gioco ricostruisce le fiancate e i modelli sono ripetuti ogni 2 m. Le collisioni strutturali contigue restano unite.
4. Metti in pausa con il pulsante Pausa dell'Editor. Scegli **Tools → Sphere Corridor → Gameplay → Place Wall Range Ahead**. Leggi nella Console di Unity la coordinata iniziale del segmento inserito. Riprendi la simulazione e torna nella finestra Game. Il comando sostituisce temporaneamente il prossimo tratto. Uscendo da Play si ripristina il percorso.
5. Con la partita attiva premi **F12**. Se F12 è già associato al gioco, la console usa F11 se libero. Scrivi `weapon.spread on`, premi Invio e chiudi la console con lo stesso tasto. Usa il normale comando di fuoco, da tastiera, mouse o gamepad. L'apertura della console sospende l'azione.

La console viene inserita nelle copie di sviluppo. Per verificare la configurazione usa l'avvio normale da Bootstrap, poi Start Run. Il comando di inserimento del tratto è disponibile solo nell'Editor. I comandi della console funzionano anche in una Development Build con la console installata.

## Tratto di collaudo

Le distanze indicano il centro della cella misurato dall'ingresso del segmento. I due lati hanno ciascuno 20 posizioni. Le immagini dello studio Blender raggruppano le varianti per il confronto.

| Distanza | Fiancata | Indice | Cosa provare |
|---|---|---|---|
| 11 e 13 m | Vicina | 5 e 6 | Aperture con telaio |
| 17 m | Vicina | 8 | Pannello a filo, tiro diagonale |
| 19 e 21 m | Lontana | 9 e 10 | Aperture con telaio |
| 25 m | Vicina | 12 | Pannello con bersaglio frontale |
| 27 m | Lontana | 13 | Pannello a filo, tiro diagonale |
| 31 m | Lontana | 15 | Pannello con bersaglio frontale |

**Prima prova consigliata.** Resta al centro della larghezza del corridoio. Frena fino a fermarti quando la bocca di fuoco è circa tre piastre prima del primo pannello a filo, quindi a circa 11 m dall'ingresso. A 45° un colpo percorre 6 m in avanti per coprire i 6 m laterali. Tieni premuto il fuoco per tre impatti. Se il colpo finisce sul montante, avanza o arretra di poco. Ripeti a circa 21 m per il pannello lontano. Spostandoti verso il muro devi ridurre l'anticipo. La guida di contenimento deve rimanere attiva dopo la rottura. Il bersaglio sporgente va provato anche con il tiro singolo, avvicinandosi al bordo.

## Console di sviluppo

| Comando | Risultato |
|---|---|
| `weapon.spread on` | Un colpo centrale e due laterali simmetrici a 45°. Ripetere il comando ripristina 45°. |
| `weapon.spread 30` | Imposta ±30°. Accetta gradi interi da 1 a 89 inclusi. |
| `weapon.spread status` | Mostra modalità, angolo se attivo e cumulativo dei colpi laterali accettati. |
| `weapon.spread off` | Ripristina la modalità normale per i colpi successivi. |
| `combat.status` | Shots conta le emissioni centrali accettate. Side shots conta i proiettili laterali accettati. |
| `pool.status` | Mostra quanti proiettili sono attivi, il picco e le creazioni dopo il preriscaldamento. |

Ogni colpo centrale accettato genera due richieste aggiuntive dallo stesso emettitore, sul piano XZ. Restano invariati danno per colpo, velocità, proprietà, cadenza e controllo dei contatti. Lo stesso bersaglio molto vicino può ricevere più impatti. È un esperimento di debug, senza bilanciamento o costo. L'arma riparte con la modalità disattivata quando si ricarica Gameplay. Una semplice ricollocazione dopo una caduta può conservare lo stato perché l'arma è la stessa. Nessuna modifica persistente a PlayerPlasmaWeapon. Comando e logica aggiuntiva sono esclusi dalla compilazione ordinaria del player.

## Modificare le pareti in Unity

Apri Assets/_Project/Definitions/Segments e seleziona WallRangeGrid. I due margini della griglia mostrano Near e Far. Espandi Raw Serialized Matrices per assegnare una definizione a una cella. Usa una finestra esplicita per lasciare passare i colpi mantenendo il contenimento. Una cella nulla lascia anche il bordo senza guida.

| Simbolo | Definizione | Modelli |
|---|---|---|
| S | StructuralWall | HullPanel |
| W | FiringWindow | PortFrame |
| F | FlushPanel | PortFrame e FrangiblePlate. Latch Depth a zero. |
| L | BreakawayPanel | PortFrame, FrangiblePlate e ReleaseLatch. Sporgenza utile 1,1 m. |

I pannelli condividono WallPanelHealth. Ogni istanza conserva salute indipendente. Il pannello a filo lascia libera la corsia. Per il bersaglio sporgente il validatore riserva la cella marginale. Le due marcature sul bordo superiore fanno parte dell'inserto visivo e spariscono quando si rompe. Non modificano il collider. Il livello normale conserva i quattro layout attuali.

## Sorgenti e materiali

1. Apri **ArtSource/Studio/WallAssembly.blend** in Blender 4.3.2 o compatibile. Premi 0 del tastierino per entrare nella camera. Module review è l'inquadratura ravvicinata. Per la prova di gioco seleziona Player view e premi Ctrl + 0 del tastierino. Imposta la risoluzione a 1800 × 1012 per riprodurre il formato della seconda anteprima. Le luci sono da studio. Il giocatore è una copia di riferimento dagli FBX. Pareti e pavimento sono collezioni collegate con percorsi relativi.
2. Ogni pezzo è un file indipendente sotto **ArtSource/Environment**. Apri HullPanel.blend, PortFrame.blend, FrangiblePlate.blend o ReleaseLatch.blend. Modifica in Edit Mode. Puoi selezionare un'isola di geometria con L sotto il cursore. Mantieni origine, assi, dimensioni e nomi dei materiali. Il centro dell'inserto è quello dell'apertura, anche se le marcature sporgono sopra il telaio. Salva e riapri lo studio per aggiornare i collegamenti.
3. Usa il Collection Exporter FBX già configurato nel file, sezione Exporters della collezione, comando Export All. La destinazione relativa è Assets/_Project/Art/Models/Environment. Conserva il .meta del modello. Verifica una mesh per modello, nessun collider generato dall'importatore e materiali esterni. Gli oggetti vengono esportati in metri con Y in alto, asse anteriore −Z e trasformazione degli assi applicata.
4. I materiali Unity sono in **Assets/_Project/Art/Materials/Surfaces**. SafetyOchre è dedicato ai segnali, CarbonSteel, Titanium e BrushedAlloy sono condivisi. Per modificare solo i muri, duplica il materiale condiviso e assegna la copia nell'Inspector dell'FBX, scheda Materials, Remapped Materials, poi Apply. Metti le eventuali nuove mappe in Assets/_Project/Art/Textures/Walls. Per avere lo stesso cambiamento nello studio modifica anche il materiale nei sorgenti Blender. Le mappe esistenti di BrushedAlloy restano in Art/Textures/Armor.

## Oggetti più grandi di una cella

La griglia di contenuto accetta un solo ancoraggio per oggetto. Footprint Length Cells misura la dimensione lungo X e Footprint Width Cells quella lungo Z, prima della rotazione. Nell'Inspector il simbolo + rappresenta l'estensione delle altre celle. Lascia vuoti gli ancoraggi coperti. Le dimensioni pari occupano una cella in più verso il verso positivo dell'asse. La posizione del modello usa il centro del rettangolo più Local Offset. Ruotando di 90° o 270° lunghezza e larghezza si scambiano.

Esempio per ART5. Un blocco 2 × 1 ancorato alla posizione [6, 2] occupa [6, 2] e [7, 2]. Ruotato di un quarto di giro occupa [6, 2] e [6, 3]. Prepara un modello da 4 × 2 m con origine al centro della base, o un poco più piccolo per il gioco laterale. Usa una sola istanza, con scala unitaria per un FBX già in metri e collider coerente. L'ingombro riserva spazio senza stirare automaticamente l'asset. Su una primitiva imposta manualmente la scala, ad esempio 3,8 × 1,2 × 1,8 m e Local Offset Y = 0,6 m. I controlli riguardano il rettangolo dichiarato. Verifica in Unity che il prefab reale vi rientri.

## Verifiche

- In Test Runner → EditMode esegui ModularAssemblyTests, ModularWallTests e SegmentBlueprintTests dopo l'installazione.
- In PlayMode esegui WallInteractionTests, DevelopmentConsoleTests, ProjectilePoolTests, SpherePulseTests e CorridorStreamingTests. Prova anche apertura della console a gioco sospeso, riavvio, passaggio radente con anello e salto contro le due fiancate.
- Misura il costo in build Windows con pool.status e Profiler. Le piastre visive sono ripetute ogni 2 m e usano più materiali. Le prove con fuoco triplo possono richiedere più istanze del pool. Non sono state modificate le capacità.
- Verificati fuori da Unity i collegamenti e la reimportazione Blender, le matrici, il codice C# con riferimenti di compatibilità e il parser effettivo della console con una fabbrica simulata. PlayMode, rendering URP e build Windows richiedono il collaudo nel progetto.
