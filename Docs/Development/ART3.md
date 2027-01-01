# ART2.2.2 e ART3 · Anello, sparo e pavimento

## Installazione

La base è il progetto Sphere-Corridor(8) con ART2.2.1, Unity 6000.6.0f1 e URP 17.6. Per modificare lo studio in Blender servono anche le librerie artistiche delle patch precedenti. Per giocare bastano gli asset Unity.

1. Esci da Play e salva la tua scena Gameplay con Ctrl+S. Nello ZIP di partenza il backup temporaneo mostrava la sfera modulare e la scena su disco conteneva ancora la primitiva. Fai un commit delle modifiche locali prima di importare.
2. Con Unity chiuso, estrai lo ZIP accanto ad Assets e ProjectSettings. Mantieni i file .meta. Se hai modificato i registri del progetto o gli script dopo ART2.2.1, integra le modifiche con il tuo strumento di confronto.
3. Riapri Unity, attendi l’importazione e apri **Gameplay** come scena attiva, fuori da Play.
4. Esegui **Tools → Sphere Corridor → Gameplay → Install Modular Sphere** anche se vedi già l’anello. Il comando monta la sfera se manca, oppure aggiorna l’anello conservando il profilo scelto. Un secondo passaggio non aggiunge collider doppi. Verifica la Console e salva la scena con Ctrl+S. L’operazione sulla scena è annullabile.
5. Esegui **Tools → Sphere Corridor → Gameplay → Install Modular Floor**. Il comando assegna e salva i due riferimenti in `Assets/_Project/Definitions/Segments/StandardFloor.asset` usando gli identificatori assegnati da Unity all’importazione. Se sono già presenti personalizzazioni le conserva. Non è necessario rigenerare il catalogo.
6. Premi Play. L’anteprima di Gameplay su disco può ancora mostrare le strisce geometriche. All’avvio il gioco ricostruisce solo il pavimento delle anteprime e usa lo stesso assemblatore per i nuovi segmenti. Salva nel repository anche Gameplay e StandardFloor aggiornati localmente.

## Anello rigido e tiro

Il collider sferico conserva il raggio di 0,60 m. Quattro mesh convesse semplificate seguono i rispettivi archi, ognuna su un figlio Collision. Usano il materiale fisico della sfera e condividono il suo Rigidbody. In Ceramic è attivo il solo collider frontale, in Hybrid sono tre e in Graphite quattro. L’anello non ruota con la corazza.

L’arco frontale contiene anche il volume dell’emettitore. La sua punta fisica misurata sul modello è a 0,6955 m dal centro. Plasma Muzzle conserva il collegamento al controller dell’arma e passa sotto Equipment Ring → Pulse Emitter. Il comando ne calcola la posizione dalla faccia importata, a 0,691 m dal centro. I 4,5 mm di differenza coprono anche l’inserto luminoso. La separazione effettiva contro il muro dipende dalla simulazione.

La sfera del colpo ha raggio 0,15 m. Alla nascita il gioco cerca eventuali contatti già presenti, ignora i trigger e la gerarchia di chi spara, applica una volta l’impatto più vicino e restituisce il colpo al pool. In questo caso il lampo può essere visibile senza un proiettile in volo. In spazio libero continuano a valere la traiettoria, il controllo del percorso, la cadenza e i danni precedenti.

**Prova consigliata.** Avvicinati dritto a un blocco, poi diagonalmente a uno spigolo. Metti in pausa e osserva dall’alto in Scene con Gizmos. Controlla che l’anello si fermi, che sia possibile arretrare e che il colpo non raggiunga il bersaglio dietro al primo ostacolo. Ripeti con il profilo Graphite a fianco delle pareti, in retromarcia e saltando sul bordo della piattaforma. Se il settore laterale aggancia lo spigolo, annota profilo, velocità e angolo. Il bordo più basso delle sezioni laterali è a circa 40 cm da terra a riposo.

## Pavimento

![Render Blender della nuova pavimentazione](Sphere-Corridor-ART3-Pavimento.png)

Ogni griglia attuale misura 40 × 12 m. Le coordinate partono da zero, prima la colonna lungo X, poi la corsia lungo Z. Ogni casella misura 2 × 2 m. Un tratto di caselle contigue con la stessa definizione e Merge Adjacent Cells attivo condivide un BoxCollider. Ogni pannello mantiene mesh e rotazione proprie. I vuoti non hanno pannelli né sostegno.

| Matrice | Piastre P1 | Piastre P2 | Caselle vuote | Collider del pavimento |
| --- | ---: | ---: | ---: | ---: |
| ClearStraightGrid | 120 | 0 | 0 | 6 |
| BlockSlalomGrid | 120 | 0 | 0 | 6 |
| TargetGalleryGrid | 120 | 0 | 0 | 6 |
| CombatGapGrid | 108 | 6 | 6 | 12 |

P1 è il metallo satinato SatinDeck. P2 è la lamiera ServiceDeck con rilievo e bande diagonali. Per la prova P2 compare sull’ultima casella percorribile prima di un vuoto nella stessa corsia e nello stesso segmento. In CombatGapGrid la colonna 16 è segnalata e la 17 è vuota. La segnalazione non cambia l’attrito e non attiva alcuna abilità. Gli ingressi e le uscite delle griglie attuali sono sicuri.

### Cambiare un pannello

1. In Project apri `Assets/_Project/Definitions/Segments`. Seleziona StandardFloor. **Surface Model** indica il modello ordinario. **Gap Approach Model** indica la variante da ruotare di un quarto di giro prima di un buco. Svuota solo questo secondo campo per avere P1 anche ai bordi.
2. Per una prova indipendente duplica StandardFloor, rinomina la copia e cambia Stable Id, ad esempio in `service_floor`. Lascia **Traversal Kind** su Walkable. Imposta ServiceDeck in Surface Model e svuota Gap Approach Model. Mantieni vuoto Prefab Override, riservato ai prefab che possiedono già la propria fisica.
3. Su una copia di una griglia cambia Definition della singola voce in Floor Cells. Con sei corsie, l’indice della voce vale colonna × 6 + corsia. Per la colonna 8 e la corsia 2 usa la voce 50. Quarter Turns da 0 a 3 ruota la piastra. Per vederla in partita la griglia deve essere collegata a un segmento del piano attivo. Per provare nel piano corrente puoi modificare la voce su una griglia attiva sotto controllo versione e ripristinarla dopo il test.
4. Una nuova superficie deve avere l’origine al centro della faccia superiore, dimensioni 2 × 1 × 2 m in Unity, nessun Collider e nessun Rigidbody. Il modello viene ridimensionato in base alla misura della cella e allo spessore della definizione. Conserva una sola mesh e un solo materiale quando possibile.

## Blender

- Apri `ArtSource/Studio/DeckAssembly.blend`. Scegli **Deck Tiles** per i due pezzi o **Gap Approach** per il montaggio di prova. F12 avvia il render. È uno studio di inquadratura con la sfera centrata, senza pareti o ostacoli. Luci e camera di gioco sono rimaste invariate.
- Modifica un singolo pezzo nel relativo file `ArtSource/Environment/SatinDeck.blend` o `ArtSource/Environment/ServiceDeck.blend`. Le mappe sono collegate tramite percorsi relativi alla cartella `Assets/_Project/Art/Textures/Deck`. Ogni pannello impiega una mesh e un materiale. La fascia inferiore di 64 pixel della texture 1024 × 1024 contiene le finiture. Mantienila durante un cambio di superficie. Le normali sono OpenGL. La metallicità è nel rosso e la levigatezza nell’alfa.
- Gli originali di ambientCG Metal061C e DiamondPlate008A sono quelli di ART2.1. Provenienza e modifiche sono registrate in `ArtSource/Licenses/DeckMaterials.csv`.
- Apri `ArtSource/Player/RingCollision.blend` per ispezionare i quattro volumi fisici. Conserva origine, nomi, scala, orientamento e forma convessa. Modificare la mesh estetica non aggiorna automaticamente la mesh fisica.
- Dal sorgente del singolo modello usa F3 → **Export All Collections** dopo aver salvato. Il percorso dell’FBX è configurato nella collezione. Riapri lo studio per aggiornare i collegamenti. Non esportare l’intera scena di studio.

## Verifiche e ripristino

In Unity esegui le suite EditMode e PlayMode da Test Runner. Controlla ModularSphereTests, ModularFloorTests, ProjectilePoolTests, RingContactTests, SpherePulseTests e CorridorStreamingTests. Per PlayMode parti da una scena diversa da Gameplay e verifica che le prove dell’anello non siano saltate. Controlla in Console che non ci siano avvisi di cottura dei collider. Misura il costo dei nuovi renderer e dell’ingresso di un segmento in una build Windows a 1080p.

Preparazione verificata con Blender 4.3.2, riesportazione e reimportazione dei modelli, controlli geometrici, compilazione Roslyn con riferimenti parziali e prove C# esterne con oggetti simulati. Il contatto fisico, l’importazione URP, i test nell’Editor e le prestazioni della build richiedono Unity.

Per disattivare la nuova pavimentazione svuota entrambi i riferimenti di StandardFloor fuori da Play. Per annullare completamente l’intervento, ripristina prima Gameplay e StandardFloor dal commit precedente, poi ripristina gli script e rimuovi i nuovi asset insieme ai relativi .meta.
