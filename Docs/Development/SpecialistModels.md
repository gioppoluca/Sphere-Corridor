# Modelli degli specialisti · AI3.1

Estrai la patch sopra AI3.1 a Unity chiuso, nella cartella che contiene `Assets`. Mantieni i file `.meta`. Confronta eventuali modifiche locali ai tre asset di segmento e ai file C# prima di sostituirli. Gli FBX e i materiali URP sono già collegati. Non serve Blender per giocare.

| Modello | Segno distintivo | Prova in partita singola con F12 | Triangoli |
|---|---|---|---:|
| ScoutDrone | Ali a V, grande ottica ambra | `run.start 30 1 39` | 7.940 |
| CoordinatorDrone | Corona aperta, antenne e luce viola | `run.start 35 1 34` | 11.144 |
| SupportDrone | Corpo squadrato, due celle e croce verde | `run.start 32 1 12` | 7.964 |

## Modificare un drone

1. Apri uno dei tre file in `ArtSource/Enemies` con Blender 4.3.2 o una versione compatibile. Le superfici usano colori e materiali interni al file. La vista iniziale mostra i colori in modalità solida. Per vedere le emissioni passa a Material Preview.
2. Se non vedi la selezione, attiva gli overlay con **Shift+Alt+Z**. Seleziona il modello nell’Outliner e premi **Tab**. Usa **Alt+A** per deselezionare tutto e apri il pannello dei gruppi di vertici. Scegli per esempio **Sensor drum**, **Antenna crown** o **Repair emblem**, quindi premi **Select**. Sono parti indipendenti di una sola mesh rigida. Puoi anche puntare una singola piastra e premere **L**.
3. Mantieni origine centrale, unità metriche, muso verso X negativo e ingombro massimo in Blender di 0,94 × 1,38 × 0,65 m lungo X, Y, Z. Mantieni il sensore anteriore leggermente più sporgente del retro per il controllo di orientamento in Unity.
4. Torna in Object Mode, salva e usa **F3** cercando **Export All Collections**. Il percorso relativo nella collezione punta al corrispondente FBX in `Assets/_Project/Art/Models/Enemies`. Usa questa funzione dalla posizione originale nella struttura del progetto. Da un file scaricato separatamente controlla prima il percorso.
5. Conserva i nomi dei materiali e i file `.meta`. In Unity le luci dei ruoli sono `ScoutOptic`, `CoordinatorRelay` e `SupportCharge`, nella cartella `Assets/_Project/Art/Materials/Surfaces`. Per modificare un colore in entrambe le applicazioni aggiorna anche il materiale URP corrispondente.

## Collaudo

Dopo ciascun avvio attendi la baia e usa `squad.approach`. Chiudi F12. Prova a riconoscere il ruolo prima di vedere il collegamento, poi verifica che la linea raggiunga l’alleato attivo. Controlla la leggibilità sia in lontananza sia durante il sorpasso. Non sono cambiati i collider, i costi o le tattiche.

Verifica automatica nell’Editor con **Window → General → Test Runner → EditMode → SentrySurfaceTests**. Le tre prove dedicate controllano FBX, materiali esterni, riferimenti e ingombro rispetto alla definizione di segmento.

I sorgenti sono stati riaperti e gli FBX reimportati in Blender. Controllati scala, triangoli, bordi, gruppi e mappatura dei materiali. Compilazione esterna con Roslyn e riferimenti di compatibilità superata. Restano da verificare importazione, Test Runner e visibilità in Unity. L’anteprima è un render Blender con una seconda vista ortografica inclinata come la camera di gioco. Le dimensioni a schermo e la luce possono differire nel gioco.
