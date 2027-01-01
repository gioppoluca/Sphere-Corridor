# ART6 · Superfici della sentinella

## Installazione

La patch è preparata su Sphere-Corridor(10) con M3.5.3–4. A Unity chiuso, estrai lo ZIP nella radice di Sphere Corridor, accanto a `Assets` e `ProjectSettings`. Unisci le cartelle e conserva i file .meta inclusi. Se hai modificato localmente il modello o i due registri, confrontali prima di sovrascriverli. Il progetto usa Unity 6000.6.0f1 con URP. Non occorre installare pacchetti, importare altri materiali o rigenerare la scena.

## Verifica in Unity

1. Attendi la reimportazione. Nel Project seleziona `Assets/_Project/Art/Models/Enemies/SentryDrone.fbx`. Nella scheda Materials verifica i cinque riferimenti esterni CarbonSteel, BrushedAlloy, Titanium, SentryBeacon e AmberCircuit. Se il drone è rosa o manca una mappa, controlla il contenuto dello ZIP e i .meta prima di usare Reimport sul solo modello.
2. Avvia Bootstrap, entra in partita e seleziona **Tools → Sphere Corridor → Gameplay → Place Sentry Range Ahead**. Il comando usa il prossimo tratto libero. Se non è ancora caricato, avanza e ripeti. L'inserimento dura per la prova in corso.
3. Controlla in movimento che il bordo delle turbine sia metallico e le due placche abbiano piste ambrate. Il disegno deve restare discreto alla distanza di gioco. Osserva il sensore e la linea di mira durante la carica. Schiva lateralmente, poi ripeti sparando frontalmente. Verifica che la luce di puntamento sia leggibile anche vicino a pannelli e ostacoli colorati.
4. Se appare il corpo geometrico di riserva, controlla Visual Model in `Definitions/Segments/SentryDrone.asset`. Solo se è vuoto, esci dal Play Mode e scegli **Tools → Sphere Corridor → Gameplay → Install Sentry Drone**. Il riferimento era già valorizzato nella base usata per la patch.
5. In **Window → General → Test Runner** esegui SentrySurfaceTests, SentryContentTests e SentryCycleTests in EditMode. In PlayMode esegui SentryEncounterTests.

## Sorgente e materiali

Apri `ArtSource/Enemies/SentryDrone.blend` in Blender 4.3.2. In Material Preview oppure Rendered controlla AmberCircuit sulle due placche e BrushedAlloy sulle corone. In Solid il disegno delle piste può non comparire. Lo studio esistente `ArtSource/Studio/SentryEncounter.blend` collega la raccolta SentryDrone. Riaprilo per vedere le modifiche. L'esportatore FBX della raccolta punta già a `Assets/_Project/Art/Models/Enemies/SentryDrone.fbx`. Mantieni l'origine, la scala, l'orientamento, i nomi dei materiali e il file .meta di Unity.

AmberCircuit usa un ritaglio da 256 × 128 px delle mappe [Chip004 di ambientCG](https://ambientcg.com/view?id=Chip004), distribuite con [licenza CC0](https://docs.ambientcg.com/license/). Le tre mappe finali sono condivise tra Blender e Unity mediante percorsi relativi. I file grezzi 1K non sono necessari in fase di utilizzo.

| Mappa in Art/Textures/Armor | Uso |
|---|---|
| AmberCircuit_BaseColor.png | Colore sRGB, luminosità attenuata e saturazione ridotta |
| AmberCircuit_Normal.png | NormalGL, importazione Normal Map, intensità 0,32 |
| AmberCircuit_MetallicSmoothness.png | Dati lineari, metallicità nel rosso e levigatezza in alfa |

Per riprodurre le mappe da Chip004 1K-PNG, usa per tutti i canali lo stesso ritaglio con angolo superiore sinistro (400, 320) e dimensione 256 × 128. Sul colore è stato usato ImageMagick con `-modulate 87,73,100`. La normale è convertita a 8 bit per canale. L'alfa della mappa metallica vale 0,75 × (1 − roughness) + 0,04 su valori normalizzati. In Blender si riconverte in rugosità con 1 − alfa. Le coordinate UV dedicate usano scala 1 e offset 0. Le tre mappe usano Clamp e mipmap attive. Le finiture sono ipotesi da valutare alla distanza di gioco. Per regolazioni locali modifica AmberCircuit senza cambiare SafetyOchre o la lega comune.

## Verifiche della consegna

L'esportazione e la reimportazione FBX sono state eseguite in Blender 4.3.2. Rispetto alla versione precedente coincidono vertici, indici, normali e nomi di modello e geometria. La mesh conserva 5.900 triangoli, cinque materiali e dimensioni di circa 1,131 × 0,677 × 2,055 m sugli assi Unity. Verificati i percorsi dello studio e le dipendenze delle mappe. Le immagini di confronto sono render Cycles.

I test grafici EditMode sono stati compilati esternamente con Roslyn, riferimenti Unity disponibili e API Editor sostitutive. La compilazione non verifica l'importatore di Unity. Restano da eseguire il Test Runner, il controllo in partita e la build Windows.
