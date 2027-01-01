# ART5 · Ostacoli e tratto di prova

Il tratto di prova è lungo 40 m. Serve a confrontare aggiramento, salto, fuoco, sfondamento e attesa usando la sfera iniziale. Il percorso standard mantiene le matrici, il catalogo e i parametri di combattimento esistenti. Dopo l’installazione si vedono anche lì i nuovi modelli di blocco, bersaglio e bordo del vuoto.

## Installazione su Sphere-Corridor(9)

1. Esci da Play Mode. Estrai la patch nella radice del progetto, allo stesso livello di `Assets`, `Packages` e `ProjectSettings`. Conserva i file `.meta` inclusi. Se hai modificato i file dopo lo ZIP, confrontali prima di unirli.
2. Attendi che Unity abbia terminato importazione e compilazione. In **Tools → Sphere Corridor → Gameplay** esegui **Install Modular Walls** se i muri sono ancora geometrici. Nella copia esaminata mancano i riferimenti ai modelli delle pareti.
3. Nello stesso menu esegui **Install Modular Obstacles** fuori da Play. Con gli asset dello ZIP sono previsti otto collegamenti. Il comando usa gli FBX importati, preserva i riferimenti già assegnati e salva solo le definizioni interessate. Ripetendolo dovresti leggere zero nuovi collegamenti. Nessuna modifica manuale a Gameplay. I segmenti salvati nella scena possono ancora mostrare le forme precedenti fuori da Play.
4. Avvia il gioco normalmente. Quando Gameplay è caricata, esegui **Tools → Sphere Corridor → Gameplay → Place Obstacle Range Ahead**. Viene selezionato il primo segmento caricato interamente davanti al giocatore. La Console mostra le coordinate di inizio e fine. Se manca un segmento compatibile, avanza di poco e riprova. Puoi usare la pausa dell’Editor per scegliere il comando senza avanzare.
5. Il comando sostituisce la geometria di un solo tratto per questa sessione. Il piano continua a riportare il segmento originale. Per ripetere la prova usa di nuovo il comando su un tratto successivo oppure riavvia Play. I due comandi di prova per muri e ostacoli agiscono entrambi sul primo segmento davanti a te. Se li usi consecutivamente senza muoverti vedrai solo l’ultimo.

## Mappa del tratto

Le distanze indicano i centri dalla soglia di ingresso. Le coordinate della griglia partono da zero. La corsia 0 è la più vicina alla camera, la 5 la più lontana. Puoi spostarti liberamente fra le corsie. La corsia 0 è libera fino al salto. I numeri di resistenza, i tempi e il costo dell’urto sono ipotesi da collaudare.

| Centro | Corsia | Segno nella griglia | Elemento e prova |
|---|---|---|---|
| 7 m | 1 | I | Blocco tecnico con griglia metallica. Il plasma è inefficace. Saltaci sopra o passa di lato. |
| 7 m | 5 | V | Capsula del poligono con fasce. Servono tre impatti al plasma. Conserva il comportamento del bersaglio precedente. |
| 11 m | 4 | C | Cassa con croci sui fianchi. Due impatti al plasma oppure sfondamento al costo di un punto di integrità. |
| 15 m | 1–2 | D + | Barriera alta 82 cm a bande diagonali. Salta oppure colpiscila tre volte. |
| 23 m | 3–4 | R + | Paratia alta 2,45 m. Attendi la discesa, attraversa o aggira. |
| 33 m | 0–5 | G | Vuoto da 32 a 34 m. Le piastre di servizio precedono il bordo. Dopo il vuoto restano 6 m di appoggio. |

Con `ObstacleRangeGrid` selezionato, guarda **Grid Preview** nell’Inspector. Il segno + riserva la cella aggiuntiva. Per un oggetto su due corsie inserisci un solo riferimento nella prima cella. Lascia vuota la seconda. Una rotazione di 90° scambia lunghezza e larghezza. Un ostacolo con un secondo ancoraggio sovrapposto, a cavallo di un vuoto o nella zona di sicurezza viene rifiutato dal validatore.

## Prove consigliate in Play

- **Cassa.** Apri la console di sviluppo con F12, o F11 se F12 è già associato al gioco. Usa `weapon.spread off` e poi `combat.status`. In una sessione nuova dovresti avere 5/5. Chiudi la console e vai contro la cassa senza sparare. Ricontrolla l’integrità. Deve essere 4/5 anche con anello e sfera a contatto. Ripeti in una nuova sessione distruggendo la cassa prima del contatto. Devono restare 5/5. La cassa deve liberare il passaggio in entrambi i casi. La sconfitta a integrità zero appartiene alla fase successiva.
- **Barriera e blocco.** Prova un salto tenuto a velocità di crociera, iniziando circa 2,5 m prima del centro. Ripeti sfiorando entrambi gli spigoli con l’anello. Verifica che il mezzo scivoli lungo il bordo e che il plasma da terra colpisca la barriera. Per contare gli impatti lascia spento il tiro obliquo. Con `weapon.spread on` più proiettili della stessa salva possono colpire lo stesso elemento.
- **Paratia.** Il ciclo parte quando si costruisce il tratto. Resta alta per 2,2 s, scende in 0,55 s, rimane sotto il pavimento per 2,6 s e mostra in sequenza una, due e tre barre per lato in 1,2 s prima della risalita di 0,55 s. Fermati prima della soglia per vedere un ciclo completo. Fermati poi al centro per almeno 8 s. La paratia deve restare abbassata. Con il passaggio occupato il conteggio si ferma alla prima barra. Quando esci riparte il preavviso completo. Rientrando durante la risalita, la paratia deve invertire il moto. Controlla in particolare il bordo dell’anello. La pedana e le barre sono solo grafiche.
- **Vuoto.** A 7 m/s prova a saltare mentre sei sulla piastra di servizio, tenendo premuto il salto. Con velocità verticale di 9,5 m/s e gravità di 25 m/s² la gittata ideale è circa 5,3 m su appoggi alla stessa quota. La durata del comando e la fisica a passi discreti cambiano il risultato. Senza saltare devi cadere. Il rivestimento del bordo resta privo di collider.
- **Regressioni.** Riavvia senza inserire il tratto, attraversa più cambi di segmento e controlla che gli ostacoli eliminati non riappaiano nel segmento corrente. Prova anche **Place Wall Range Ahead** e `weapon.spread on` sui pannelli a filo. Torna a `weapon.spread off` per il tiro singolo.

## Modificare gli asset

1. Apri `ArtSource/Studio/ObstacleAssembly.blend` per il dettaglio oppure `ArtSource/Studio/ObstacleRange.blend` per le distanze della griglia. F12 in Blender esegue il rendering. Le scene sono statiche. I modelli ART5 sono collegati. Pavimento, pareti e sfera sono copie di riferimento per scala e illuminazione.
2. Per modificare la cassa apri `ArtSource/Environment/FreightCase.blend`. Ogni modulo ha il suo file. Mantieni i nomi degli slot, gli assi, la scala in metri e il centro del volume come origine. La pedana ha origine al piano di calpestio. Salva e riapri lo studio per verificare il collegamento.
3. Nelle proprietà della raccolta omonima usa **Exporters** e il comando di esportazione della raccolta. L’esportatore FBX è configurato per `Assets/_Project/Art/Models/Environment`. Conserva il relativo `.meta`. Unity usa CarbonSteel, BrushedAlloy, Titanium e SafetyOchre dalla cartella `Assets/_Project/Art/Materials/Surfaces`. Per sperimentare con un solo ostacolo duplica il materiale e modifica la rimappatura di quello specifico FBX. Modificare un materiale condiviso cambia anche gli altri modelli che lo usano.
4. Il campo **Visual Model** riceve una mesh in metri senza componenti fisiche. Il collider è sul genitore. Per una scatola **Local Scale** indica le tre dimensioni fisiche e **Local Offset Y** vale metà altezza. La capsula usa la scala della primitiva Unity, alta due unità. Se cambi ingombro, aggiorna anche **Footprint Length Cells** e **Footprint Width Cells** in `Assets/_Project/Definitions/Segments`. Le celle riservano lo spazio. Il modello mantiene le dimensioni esportate.
5. Per bilanciare la cassa regola **Impact Cost** su `FreightCase` e **Maximum Health** su `Definitions/Combat/FreightCaseHealth`. La barriera usa `BreakawayRailHealth`. I tempi sono su `RetractingGate`. Il movimento viene calcolato in FixedUpdate. Le collisioni usano il corpo della paratia, senza animare la pedana.

## Verifiche

Nel Test Runner di Unity esegui EditMode, in particolare `GateCycleTests`, `ModularAssemblyTests`, `ModularFloorTests` e `SegmentBlueprintTests`. In PlayMode esegui `ObstacleInteractionTests`, `RingContactTests`, `CorridorStreamingTests` e `WallInteractionTests`. I test di collisione usano un corpo composto di prova. Per giudicare gli spigoli è necessaria anche la prova con la sfera reale.

In preparazione della patch sono stati controllati in Blender 4.3.2 gli otto FBX e i dieci sorgenti. La compilazione di compatibilità con Roslyn usa riferimenti Unity disponibili, adattamento di linearVelocity su una copia temporanea e sostituti delle API Editor. I 96 controlli esterni includono la griglia, gli ingombri, la raggiungibilità del tratto e il ciclo della paratia. Unity 6000.6.0f1, Test Runner, fisica in Play, resa URP e build Windows restano da verificare.
