# ART1 · Sorgenti Blender e importazione Unity

Apri [il tutorial di 12 pagine](Sphere-Corridor-ART1-Tutorial.pdf) e fai il primo render da `ArtSource/Studio/Assembly.blend`. La cartella radice di riferimento è quella che contiene Assets, Packages e ProjectSettings. La base di consegna è OSS5, Unity 6000.6.0f1 con URP 17.6.0.

## Confini della prova

- I due FBX sono modelli statici originali per verificare la pipeline. La scena Gameplay, gli asset di configurazione e gli script runtime rimangono invariati. In Play vedrai ancora la primitiva. Non è prevista alcuna migrazione automatica.
- `PlayerSphere` ha il centro nell'origine. La fascia rotola lungo X. La larghezza dei due mozzi incassati è 1,068 m. Il nucleo è un oggetto distinto. Nel test tutte le parti rimangono nello stesso modello. In futuro occorrerà separare la rotazione della corazza dal nucleo e mantenere stabile il punto di sparo. Il vecchio Visual Shell ha già scala 1,2. Conservare il collider sferico di raggio 0,6 m quando si effettuerà l'integrazione.
- `FloorPanel` misura 2 × 2 m con piano superiore all'origine e spessore grafico di 0,16 m. StandardFloor usa un volume di 1 m di spessore, quota zero e celle accorpate. GridSegmentAssembler.BuildFloorRun ridimensiona il prefab come un cubo unitario e posiziona il centro a metà spessore sotto la quota. CreateVisual può anche sostituire il primo materiale. Non impostare PrefabOverride in questa fase. In ART7 valutare la separazione fra singole piastre visive a misura reale e volumi fisici accorpati.
- I 59 oggetti della sfera e i 20 del pannello sono volutamente separati per la modellazione. Il costo di render va ridotto e misurato prima di usare molte istanze. Le UV sono una prima stesura, da controllare per loghi e trame direzionali.
- I materiali Principled e URP sono due rappresentazioni distinte. I nomi servono al rimappamento. I cambi di nome richiedono un aggiornamento esplicito, quelli di colore non si sincronizzano automaticamente. I sette campioni non richiedono immagini di terzi.

## Esercizio extra · Costruisci una piastra da un cubo

L'esercizio resta fuori dai due esportatori inclusi. Serve per imparare unità, origine, modificatori e Link.

1. Salva il lavoro aperto. In Blender scegli File › New › General. Seleziona tutto con A, poi X e conferma Delete. Lavori solo nella nuova scena. Salvala come `ArtSource/Environment/ServicePlate.blend`.
2. In Scene Properties › Units imposta Metric e Unit Scale 1. In Object Mode premi Shift+A › Mesh › Cube. Il cursore deve essere all'origine. Se necessario usa Shift+S › Cursor to World Origin prima di creare il cubo.
3. Premi F2 e scrivi ServicePlate. Premi N e apri Item. In Dimensions scrivi X = 2m, Y = 2m e Z = 16cm. Usa Ctrl+A › Scale. Le dimensioni restano identiche e la scala passa a 1 sui tre assi.
4. Entra in Edit Mode con Tab. Seleziona tutti i vertici con A. Premi G, poi Z, digita -0.08 e premi Invio. Torna in Object Mode con Tab. Il centro della faccia superiore coincide adesso con l'origine. La posizione dell'oggetto rimane (0, 0, 0).
5. In Modifiers › Add Modifier cerca Bevel, imposta Amount = 6mm e Segments = 3. Confronta attivo e disattivo usando l'icona del monitor nel modificatore.
6. Scegli File › Link, apri `ArtSource/Library/SurfaceLibrary.blend`, poi Material › DeckAlloy e conferma. In Material Properties seleziona DeckAlloy dal menu dei materiali disponibili. Guarda il risultato con Z › Material Preview.
7. Rinomina la collezione contenente il cubo in ServicePlate e salva. Apri lo studio e usa File › Link sul nuovo .blend, Collection › ServicePlate. Imposta la posizione dell'istanza a (0, 2, 0) per affiancarla alla fila esistente. Premi Home per inquadrare tutto. Evita di salvare lo studio se vuoi conservare la composizione originale.
8. Per un eventuale uso futuro assegna una destinazione FBX dedicata. Duplicare un sorgente con Save As può conservare il percorso dell'esportatore iniziale. Verificalo sempre prima di esportare.

## Struttura e manutenzione

- `ArtSource/Library/Textures/<fornitore>/<asset>/<risoluzione>/` raccoglie gli originali estratti. `ArtSource/References/` ospita le immagini di riferimento. Registra le risorse esterne in `ArtSource/Licenses/AssetRegister.csv` e conserva la prova della licenza. La cartella ArtSource/Library è versionata, mentre la cache Library alla radice è esclusa.
- `Assets/_Project/Art/Models/` contiene i due Model Prefab importati da FBX. `Materials/Surfaces/` contiene le finiture URP. `Textures/` e `Prefabs/` sono destinazioni vuote per le immagini selezionate e i prefab compositi facoltativi. I file nascosti .gitkeep conservano le cartelle vuote in Git.
- Mantieni insieme gli asset e i loro .meta. Le esportazioni Blender sono memorizzate nella collezione dei due sorgenti geometrici. Non servono script Python, estensioni, servizi o modifiche alle preferenze per aprire lo studio.
- In caso di conflitto sui due documenti radice, integra solo la sezione ART1. Per rimuovere questa prova elimina solo le aggiunte elencate dallo ZIP, dopo avere salvato a parte il tuo lavoro. Non cancellare le cartelle Art o Materials già presenti.

## Verifiche eseguite su copia

| Verifica | Esito |
|---|---|
| Blender 4.3.2, Cycles CPU | Render reali della scena collegata e viste di dettaglio |
| Copia in una cartella diversa con spazi nel nome | Collegamenti relativi risolti, quattro istanze nello studio |
| Modifica di SignalBlue e dello smusso di Armor Near 02 | Entrambe visibili nei dati dello studio riaperto |
| FBX iniziali e seconda esportazione con Blender | Geometria, nomi, materiali presenti, UV e misure entro 1,1 mm |
| Geometria esportata | 39 728 triangoli per la sfera e 4 288 per il pannello |
| Blender 5, Editor Unity, Play Mode, build Windows | Da eseguire sul PC di sviluppo |

## Registro locale

- [ ] Versione Blender __________ e versione Unity __________
- [ ] F12 mostra la sfera, tre pannelli nella vista larga e nessun collegamento perso.
- [ ] Test Runner › EditMode › ArtImportTests, due casi verdi prima della modifica.
- [ ] Modifica del bevel, salvataggio, esportazione dal sorgente e aggiornamento di Unity.
- [ ] Nessun materiale mancante, nessun riferimento perso nel prefab di prova. Il colore del .mat personalizzato è rimasto invariato.
- [ ] Test Runner › EditMode › ArtImportTests, due casi verdi dopo la modifica.
- [ ] Apertura di Gameplay e breve partita con sfera originale, nessun nuovo errore in Console.

I test EditMode leggono i modelli importati e non scrivono asset. Il comportamento di un prefab composito e il mantenimento delle personalizzazioni vanno osservati direttamente. Nessuna misurazione di prestazioni in build è implicita nel collaudo.
