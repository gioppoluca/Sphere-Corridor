# ART2.2 · Sfera con anello modulare

La configurazione iniziale è **Ceramic**. Tutte le piastre sono chiare. Il metallo rimane visibile sulle giunzioni, sulla fascia di rotolamento e sul supporto dell’arma. L’arco frontale accompagna la sfera durante salti e frenate e mantiene la direzione di tiro anche in retromarcia.

![Tre combinazioni e due punti di vista](Sphere-Corridor-ART2.2.png)

I render sono di Blender. La seconda fila usa un’inclinazione di 14 a 11 come la camera del progetto e un’inquadratura più stretta. La luce di studio e i materiali URP possono dare risultati diversi.

## 1. Prima installazione in Unity

1. Parti dal progetto con OSS5 e ART1, ART2 e ART2.1 già applicati. La patch riusa il modello della sfera e le librerie Blender. Verifica di avere `Assets/_Project/Art/Models/Player/PlayerSphere.fbx` e `ArtSource/Studio/MaterialStudy.blend`.
2. Salva il lavoro corrente in Git o crea una copia della scena. Chiudi Unity. Estrai lo ZIP nella radice che contiene `Assets`, `ArtSource` e `ProjectSettings`. Conserva i file `.meta`. Se hai aggiornato `DECISIONS.md` o `CHANGELOG.md` localmente, integra solo la nuova sezione ART2.2. Tutti gli altri file della patch sono aggiunte rispetto alla base esaminata.
3. Apri il progetto in Unity 6000.6.0f1 e attendi la fine dell’importazione. Apri `Assets/_Project/Scenes/Gameplay.unity` come scena attiva. Resta fuori da Play.
4. Scegli **Tools → Sphere Corridor → Gameplay → Install Modular Sphere**. Il comando controlla la sfera primitiva, il materiale, il raggio, i collegamenti e la posizione della bocca di fuoco. Se incontra una configurazione diversa, leggi la Console e conserva le personalizzazioni. Se il componente è già installato il comando si limita a selezionare il giocatore.
5. In Hierarchy seleziona **Level → Actors → Player Sphere**. Verifica la presenza di **Player Sphere Presentation**, il campo **Appearance** impostato su **Ceramic** e una sola voce **Equipment Ring**. Premi F nella vista Scene per inquadrare il giocatore. Con Ctrl+Z puoi annullare l’installazione. Usa Ctrl+S per renderla permanente.
6. Avvia la partita con il normale percorso del progetto. La patch non cambia le impostazioni di avvio. Includi la modifica locale a Gameplay nel tuo commit. Se in seguito ricrei una scena partendo dal generatore della sfera primitiva, applica nuovamente il comando.

## 2. Come provare un solo pezzo

I profili sono dati condivisi nella cartella `Assets/_Project/Definitions/Appearance`. Un profilo descrive l’aspetto dell’intero veicolo. I tre esempi si possono combinare liberamente.

| Profilo | Ceramica | Grafite Chip001 | Azzurre | Sezioni montate |
| --- | ---: | ---: | ---: | --- |
| Ceramic | 16 | 0 | 0 | Frontale |
| Hybrid | 10 | 4 | 2 | Frontale e due laterali |
| Graphite | 0 | 14 | 2 | Frontale, due laterali e posteriore |

1. Trascina **Hybrid** nel campo **Appearance** del giocatore. Scegli **Tools → Sphere Corridor → Gameplay → Apply Sphere Appearance** e osserva le piastre 02 e 06 su entrambi i lati. Passa a **Graphite** per ritrovare la variante C. Durante Play basta cambiare il riferimento. Le modifiche alla scena fatte in Play svaniscono all’uscita.
2. Per una variante indipendente, duplica **Ceramic** con Ctrl+D nella finestra Project. Rinomina la copia, per esempio `CeramicCircuit`. Le modifiche a un asset possono persistere anche se fatte in Play.
3. Nell’Inspector della copia apri **Graphite Plates** e attiva **Near 02**. Per la coppia simmetrica attiva anche **Far 02**. Mantieni **Accent Plates** vuoto. Se scegli la stessa placca in entrambe le liste prevale l’accento. Le placche assenti da entrambe restano in ceramica.
4. In **Sections** puoi aggiungere **Port** (sinistra guardando avanti), **Starboard** (destra) e **Rear** (retro). Il supporto frontale è permanente. Per una composizione continua attiva il retro dopo i due lati. La scelta delle sezioni è indipendente dai materiali.
5. Assegna la copia al giocatore, usa **Apply Sphere Appearance** e salva. Ripeti il comando dopo ogni modifica al contenuto del profilo in Edit Mode. Il gioco rilegge il profilo all’attivazione. Per provare una nuova finitura, duplica anche il materiale e assegnalo al campo corrispondente della copia.
6. Per sostituire fisicamente una singola piastra usa un modello con lo stesso centro e orientamento. Cambia la mesh sul **Mesh Filter** della piastra mantenendo il suo **Mesh Renderer** e un solo materiale. Il profilo continua a scegliere la finitura. Verifica l’ingombro per tutta la rotazione.

I profili non aumentano la difesa, non sbloccano armi e non impongono un ordine di acquisizione. Il giocatore nella build usa il profilo referenziato dalla scena. La scelta tramite inventario è fuori da questo passo.

## 3. Che cosa si muove

| Oggetto sotto Player Sphere | Responsabilità |
| --- | --- |
| Visual Shell | Riceve la leggera compressione verticale all’atterraggio. Se i valori sono ancora quelli originali, l’installazione li porta allo 0,5–1%. |
| Visual Shell → Rolling Armor | Ruota con il motore esistente. Comprende le piastre, i bordi e la fascia di rotolamento. |
| Visual Shell → Energy Core | Segue il giocatore e la compressione senza ereditare il rotolamento. |
| Equipment Ring | Tiene stabili gli archi, l’emettitore e gli attacchi. Nessuna collisione aggiuntiva. |
| Plasma Muzzle | Conserva il riferimento originale dell’arma. L’asse blu punta verso +X e l’origine è 0,85 m davanti al centro. |

**Pulse Emitter** è il pezzo fisico. **Pulse Channel** illumina l’emettitore e le guide quando il contatore dei colpi accettati aumenta. **Pulse Duration** vale inizialmente 0,07 secondi. Portalo a zero per togliere il lampo. La simulazione continua a funzionare anche con il feedback spento.

Gli otto oggetti con suffisso **Mount** sono agganci senza logica di gioco. Il frontale ospita Primary, Forward Port e Forward Starboard. I laterali ospitano Port e Starboard. Sul retro trovi Aft Port, Aft e Aft Starboard. Per provare un accessorio senza collider, rendilo figlio dell’aggancio, azzera posizione e rotazione locali e usa l’asse blu locale come direzione di uscita. Il punto Primary coincide con l’emettitore di base. Disattiva la sua rappresentazione se stai provando un’arma sostitutiva. Disabilitare una sezione nasconde anche i suoi accessori.

## 4. Blender

1. Apri `ArtSource/Studio/PlayerAssembly.blend`. Dalla lista Scene in alto scegli **Ceramic**, **Hybrid** o **Graphite**. Con F12 ottieni il render e con F11 lo riapri. Le tre scene condividono le geometrie collegate.
2. Per provare la vista dall’alto seleziona nell’Outliner la camera della scena con suffisso **Overhead**. Nella vista 3D premi Ctrl+0 del tastierino numerico per impostarla come camera attiva. Per mostrare il lampo abilita **Pulse Channel** sia nella vista sia nel render tramite i filtri di visibilità dell’Outliner. Premi F12.
3. Per il rotolamento seleziona il riferimento vuoto **Rolling Armor** della scena, premi R, Y, digita 45 e Invio. L’anello deve restare fermo. Annulla con Ctrl+Z. Gli assi verticali sono Z in Blender e Y in Unity.
4. La forma delle piastre si modifica in `ArtSource/Player/PlayerSphere.blend`. Scegli ad esempio **Armor Near 02**, premi Tab, modifica i vertici e torna in Object Mode. Conserva nomi, origine, scala e materiale unico della piastra. Per studiare solo il colore in PlayerAssembly usa un materiale collegato all’oggetto, così eviti di alterare la mesh condivisa.
5. La geometria dell’anello si modifica in `ArtSource/Player/EquipmentRing.blend`. La collezione **EquipmentRing** contiene sei mesh. **Side A** e **Side B** vengono riconosciute in Unity in base alla posizione. Modifica i vertici in Edit Mode mantenendo le origini comuni. I materiali base sono collegati a `ArtSource/Library/SurfaceLibrary.blend`.
6. Salva il sorgente modificato. Nel sorgente del singolo modello usa F3 e cerca **Export All Collections**. Il percorso relativo dell’esportatore dell’anello punta a `Assets/_Project/Art/Models/Player/EquipmentRing.fbx`. Controlla Blender e Unity dopo l’esportazione. Riapri lo studio per aggiornare i dati collegati. Non esportare il pavimento, le camere o l’intera scena di studio nel modello.
7. Le correzioni ai vertici riutilizzano le mesh importate finché nomi e identificativi restano stabili. Nuovi oggetti, trasformazioni, modifiche al numero degli slot e nuove sezioni richiedono un aggiornamento dell’assemblaggio. Le modifiche ai materiali Blender e ai profili Unity sono separate.

## 5. Materiali e collaudo

Le texture originali CC0 provengono da [Chip001](https://ambientcg.com/view?id=Chip001) e [Metal011](https://ambientcg.com/view?id=Metal011). Vedi `ArtSource/Licenses/ArmorMaterials.csv`. Le derivate Unity a 1024 px sono in `Assets/_Project/Art/Textures/Armor`. I materiali URP **GraphiteCircuit** e **BrushedAlloy** sono in `Art/Materials/Surfaces` sotto `Assets/_Project`. La base usa sRGB, la normale è OpenGL e la mappa lineare conserva la metallicità nel rosso e 1 meno la rugosità nell’alfa.

- In **Window → General → Test Runner** esegui EditMode, in particolare **ArtImportTests** e **ModularSphereTests**. La prova d’installazione lavora su una copia. Esegui PlayMode da una scena diversa da Gameplay, dopo aver salvato l’installazione. **SpherePulseTests** viene saltato se la scena è ancora quella con la primitiva. Controlla anche **ProjectilePoolSceneTests**.
- Verifica in partita rotolamento, frenata, retromarcia, salto, atterraggio, pausa, ripresa e riavvio. Spara durante il movimento e a contatto con un ostacolo sottile. Controlla il punto di partenza e l’impatto. La patch conserva la simulazione dei proiettili esistente.
- La sfera fisica mantiene raggio 0,60 m. Alcune parti visive arrivano a circa 0,75 m dal centro. Osserva i bordi del corridoio e le pareti da vicino. Un’eventuale compenetrazione va corretta nella rappresentazione senza modificare la difficoltà dei passaggi.
- Se hai già cambiato la compressione, l’installazione conserva i tuoi valori. Sopra l’1% verifica con particolare attenzione l’area dell’emettitore. Nelle mesh fornite il punto più vicino è a 0,61165 m. Con espansione dell’1% il raggio visivo massimo è 0,606 m.
- Prima di fissare la qualità finale misura tempi CPU e GPU e numero di disegni nella build Windows a 1080p. Le piastre indipendenti agevolano le prove ma hanno un costo. Il primo candidato all’accorpamento è il gruppo delle parti fisse con materiale condiviso.
- Per tornare indietro dopo il salvataggio ripristina la scena precedente dal tuo commit prima di rimuovere i file aggiunti. Per ritornare semplicemente al bianco riassegna **Ceramic** e applica il profilo.

Verifica di preparazione eseguita in Blender 4.3.2 con riapertura dello studio, render e reimportazione FBX. Il controllo C# con Roslyn usa riferimenti parziali e sostituti delle API Editor. Restano da eseguire importazione e test in Unity 6000.6.0f1, prova in Blender 5 e misurazione della build Windows.
