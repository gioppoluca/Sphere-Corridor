# ART2.1 · Selezione di otto superfici

**Sfera scelta per la direzione artistica**. Grafite C del PDF ART2, con Chip001 su 14 piastre e la fascia Metal011. Il primo materiale proposto per la pavimentazione è P1. In Vista si possono osservare entrambi insieme al bordo del salto. [Le quattro tavole di confronto](Sphere-Corridor-ART2.1.pdf) contengono i render e i collegamenti ai materiali di origine.

## Apertura e confronto

1. Applica la patch dopo ART1 e ART2. Estrai nella stessa cartella che contiene ArtSource. La patch aggiunge solo file in ArtSource e Docs. Se avevi scaricato altre immagini omonime in quelle stesse cartelle, confronta i file prima di estrarre. Gli originali di Chip001 vengono letti dalla cartella di ART2.
2. In Blender apri `ArtSource/Studio/SurfaceReview.blend`. Nella barra in alto a destra, accanto a View Layer, usa il selettore Scene. Scegli una scena, poi premi F12. F11 alterna vista 3D e risultato. La scena C usa la collezione originale di ART2 come collegamento. Le prove alternative sono S1–S4. MaterialStudy.blend conserva le varianti precedenti.
3. Per la scelta del veicolo confronta C con S1. Per valutare il cambio di colore confronta S3 con S4. Per la piastra singola confronta P1 con P2, P3, P4 e P5. Ogni gruppo mantiene camera e illuminazione fisse. La piccola vista accanto alla sfera nel PDF è lo stesso rendering ridotto.
4. Per esaminare la trama attiva Material Preview con Z. In Solid l'aspetto è semplificato. Se mancano collegamenti usa File › External Data › Report Missing Files. Verifica prima di tutto i due file ART1 PlayerSphere e FloorPanel, la libreria SurfaceLibrary e il file MaterialStudy.blend con le mappe di Chip001 e Metal011 incluse in ART2.
5. Le modifiche restano nello studio. Per provare altre regolazioni, salva una copia con nome diverso nella stessa cartella Studio. Apri Shading, seleziona un oggetto, porta il mouse nell'editor dei nodi e premi Home. In S4 puoi cercare Armor Near 02. Il materiale Chip005 - Cyan usa la stessa immagine di S3. Il nodo Hue/Saturation modifica soprattutto i dettagli con componente rossa elevata, tramite il nodo Map Range. È una selezione approssimata, da rifinire prima della produzione. Non c'è emissione aggiuntiva sulle piastre.

## Ruoli proposti

| Scena | Materiale | Indicazione |
|---|---|---|
| C | Graphite Shell | Scelta per il veicolo. Stessa collezione dello studio ART2, con 14 piastre scure. |
| S1 | Chip001 | Alternativa più discreta. Mantiene i piccoli accenti oliva. |
| S2 | Chip004 | Giallo e arancio ad alta visibilità. Valutare come inserto per terminali o interazioni. |
| S3 | Chip005 | Accenti rossi originali. Rischio di confusione con la segnalazione del danno. |
| S4 | Chip005 - Cyan | Alternativa per un inserto del veicolo. Mantiene il rosso disponibile per il danno. |
| P1 | Metal061C | Percorso principale, leggermente scurito verso la grafite e reso satinato. |
| P2 | DiamondPlate008A | Zona tecnica. Il rilievo deriva dalla normale. Nessun effetto di attrito. |
| P3 | MetalPlates015A | Modulo speciale ancora da definire. Nel caso vada riconosciuto durante il gioco, aggiungere un simbolo. |
| P4 | MetalWalkway010 | Griglia di ventilazione sopra il supporto esistente. Opacità visiva, piano fisico invariato. |
| P5 | Concrete008 | Alternativa per paratie o ambienti distinti. Eviterei di usarla lungo tutto il percorso. |
| Vista | Combinazione | Campione con tre righe e cinque colonne, una vuota. Nessuna modifica alle matrici di Unity. |

## Cosa viene provato

Nelle sole prove S1–S4 le otto piastre 01, 02, 05 e 06 sui due fianchi ricevono la trama Chip. Le restanti parti comprendono la ceramica e gli accenti ciano di ART1. Si osservano più circuiti rispetto alle quattro piastre della precedente prova A di ART2. I PNG sono invariati. La finitura satinata di Metal061C usa una tinta fredda e rimappa la rugosità nell'intervallo 0,31–0,88. Anche la fascia di rotolamento e i bordi dei mozzi impiegano questo materiale. Le scale delle texture sono ipotesi visive.

Le mesh di base vengono dai sorgenti Blender ART1. Per i cinque modelli di piastra la superficie centrale è una copia locale con UV planari per confrontare il disegno su una cella di lato 2 m. I modificatori, gli abbinamenti e le trasformazioni dello studio sono locali. La scena Vista riutilizza le collezioni delle singole superfici. Un cambio su un materiale condiviso si propaga anche alle altre sue istanze. Per isolare un esperimento usa il pulsante con il numero di utilizzatori accanto al materiale prima di modificarlo.

La griglia e la lamiera occupano due lati diversi per facilitare il confronto. Non costituiscono corsie con effetti diversi. I due segni gialli separati da un'interruzione sono una prova per sostituire le frecce della precedente ART2. Il giocatore deve poter distinguere il vuoto dalla superficie forata, con il tempo necessario a saltare. Validare il messaggio alla velocità di crociera e alla massima velocità prima di adottarlo.

## Verifiche

Con Blender 4.3.2 sono stati prodotti undici render Cycles. Il controllo della patch su una copia spostata delle cartelle ART1 e ART2 verifica la presenza delle quattro librerie collegate, delle 32 immagini 1K di prova e delle mappe ART2 necessarie alla sfera C, delle undici scene e delle rispettive assegnazioni principali. I materiali sono per lo studio Blender. In particolare la variante ciano e la rimappatura della rugosità richiederanno una conversione delle mappe per Unity. Nessuna esportazione FBX o modifica alle definizioni, agli shader Unity o alle collisioni. Blender 5, il movimento e la leggibilità in una build non sono stati verificati.
