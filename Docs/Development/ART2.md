# ART2 · Scelta delle superfici

Studio visivo da valutare. Non applica una scelta permanente alla sfera o al pavimento. Richiede i tre sorgenti di ART1 nelle posizioni originali. Se li hai già personalizzati le anteprime locali potrebbero differire da quelle del PDF.

## Aprire e confrontare

1. Estrai la patch nella radice di Sphere Corridor, accanto ad Assets e ArtSource. Conserva i sorgenti ART1. Lo ZIP aggiunge un nuovo file di studio e dodici immagini 1K. Se avevi già scaricato gli stessi file in quelle cartelle, confrontali prima di unirli.
2. Apri **ArtSource/Studio/MaterialStudy.blend**. Dal selettore Scene in alto a destra, vicino a View Layer, scegli A, B, C oppure D. F12 esegue il render della scena selezionata. Con F11 ritorni all'editor. Con Z e Material Preview puoi esplorare il modello. In Solid vedi colori semplificati.
3. Per confrontare due finiture premi F12, poi nel risultato seleziona un altro Render Slot vuoto prima di tornare alla vista 3D con F11. Cambia scena e premi ancora F12. Nella finestra dei risultati alterna gli slot. Non confrontare una vista Material Preview con un render Cycles.
4. Guarda il dettaglio da vicino, poi riduci l'immagine finché la sfera è grande come nel gioco. Verifica se distingui il nucleo, la piastra ciano e la rotazione. La tavola ripete i tre render a dimensione ridotta. La prova in movimento con la camera del gioco resta da eseguire.

| Scena | Cosa cambia | Cosa valutare |
|---|---|---|
| A - Ceramic Inserts | Chip003 su 4 delle 16 piastre, due per fianco. Le altre sono ceramica e due accenti ciano. | Prima proposta. I pannelli semplici lasciano visibili le giunzioni. |
| B - Circuit Shell | Chip003 su 14 piastre, restano due accenti ciano. | Quanto dettaglio si perde o si confonde durante la rotazione? |
| C - Graphite Shell | Chip001 scurito su 14 piastre, stessi accenti ciano. | Il contorno si stacca dal fondo in ombra? |
| D - Combat Gap | Pavimento di CombatGapGrid senza pareti, bersagli o ostacoli. | La fascia vuota e le sei piastre che la precedono si distinguono? |

In A, B e C la luce, l’inquadratura e la geometria sono identiche. Il battistrada e i bordi dei mozzi usano Metal011 scurito. Il nucleo è ReactorLight. Il piano ordinario è in grafite satinata. I punti luce del pavimento ART1 sono smorzati per lasciare il ciano al veicolo. Le finiture originali di ART1 restano intatte.

## Provare un tuo Chip su una sola piastra

1. Nel file di studio seleziona la scena A. Cerca **Armor Near 02** nell'Outliner ed espandi la collezione della sfera. Seleziona l'oggetto corrispondente. In Material Properties controlla che lo slot sia legato a **Object** e che il materiale sia **Chip003**. Le mesh provengono dai file ART1.
2. Per modificare soltanto la piastra selezionata fai clic sul numero degli utilizzatori accanto al materiale per farne una copia locale. Assegna un nome nuovo. Se modifichi direttamente Chip003 cambiano anche le altre piastre che lo usano, inclusa la scena B.
3. Inserisci i PNG originali in `ArtSource/Library/Textures/<fornitore>/<asset>/<risoluzione>/`. Nello spazio Shading premi Home sull'editor dei nodi. Nei quattro nodi Image Texture scegli con l'icona della cartella le nuove immagini Color, Roughness, Metalness, NormalGL. Scegli sRGB solo per Color, Non-Color per le altre. Se manca un canale, scollegalo e definisci un valore costante. Salva con percorsi relativi.
4. Nel nodo Mapping prova a cambiare insieme X e Y di Scale. Valori maggiori fanno apparire il motivo più piccolo e più ripetuto. Nel nodo Normal Map regola Strength. Il nodo Base tint miscela la trama con una tinta uniforme, aumenta il fattore per smorzare il disegno. Modifica un parametro per volta. Per conservare gli originali usa Save As con un nuovo nome nella stessa cartella Studio.
5. Condividi il link della scheda e indica quale parte ti interessa, per esempio motivo, metallo, colore o finitura. Se condividi uno ZIP puoi includere il set completo di mappe. Per la sola selezione basta anche uno screenshot.

Le immagini sono referenziate con percorsi relativi. I materiali di studio sono locali a MaterialStudy.blend. Lo studio usa mesh collegate e copie locali dei modificatori di ART1. Un nuovo componente, un cambiamento di posizione o una modifica dei modificatori nel sorgente non si propaga automaticamente come avviene invece per le collezioni collegate in Assembly.blend. Non esportare questo studio in Unity.

## Progettazione per singola cella

La scena D legge la disposizione del pavimento fotografata in ART2. Non è un collegamento attivo al file Unity. La numerazione qui parte da 1. In CombatGapGrid la colonna 18 è assente, la 17 è percorribile e riceve due segni a punta e una linea per indicare il bordo. Sono un'ipotesi visiva, non un suggerimento del momento esatto in cui saltare. La sfera serve solo da riferimento dimensionale. L'asse X cresce verso destra.

- Tutti e quattro i segmenti esaminati misurano 20 × 6 celle. Una cella misura 2 × 2 m. Ogni segmento è dunque lungo 40 m e largo 12 m. La finestra impostata nella scena Gameplay è di tre segmenti.
- La matrice contiene già un riferimento alla definizione e una rotazione per ogni cella. GridSegmentAssembler compatta le celle longitudinali compatibili che ammettono la fusione e omette i vuoti.
- Per ART7 si propone di separare l'aspetto dalla geometria fisica. Riutilizzare la base standard e scegliere un motivo o inserto per singola cella quando cambia la funzione. Conservare il volume fisico comune solo se il comportamento di contatto lo permette. Un bordo di avviso dipende dalla vicinanza al vuoto e non richiede una nuova regola di movimento.
- Evitare la moltiplicazione dei 20 oggetti di FloorPanel per 360 posizioni. Prima dell'integrazione scegliere una versione grafica semplificata e misurare il comportamento in build. Non assegnare il file grafico allo slot PrefabOverride nella configurazione attuale.

## Verifiche e limiti

Render Cycles con Blender 4.3.2. Controlli di riapertura dello studio e dei collegamenti in una copia del progetto. Le mappe usano le UV di prova di ART1. La scala del motivo e il taglio sulle giunzioni richiedono un passaggio di finitura dopo la selezione. Nessuna modifica ad Assets, ProjectSettings, Packages, scene di gioco o collisioni. Nessun test di prestazioni o verifica di Unity e Blender 5 in questa fase.
