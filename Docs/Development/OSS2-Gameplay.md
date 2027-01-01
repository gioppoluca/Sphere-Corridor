# Sphere Corridor · OSS2 e verifica del corridoio

## Installazione su Sphere-Corridor(4)

Chiudi Unity e conserva una copia del progetto. Estrai la patch nella cartella che contiene `Assets`, `Packages` e `ProjectSettings`, accettando la sostituzione dei file inclusi. Controlla che sia presente anche `.editorconfig`. Apri il progetto in Unity 6000.6.0f1 e aspetta la fine della compilazione. Puoi mantenere la tua cartella `Library`.

Alla prima apertura l'Editor aggiorna la scena Gameplay dalla revisione 7 alla 8. La patch contiene il codice che effettua la modifica al primo avvio. Il file di scena non viene sovrascritto estraendo lo ZIP. Unity rinomina e sposta le risorse con AssetDatabase, mantenendo i GUID. In un repository registra anche le modifiche locali a Gameplay, i file spostati e i loro .meta. Il messaggio di successo è `Corridor catalog validated and level hierarchy updated.`

Se la scena contiene modifiche non salvate, salvala e usa **Tools → Sphere Corridor → Gameplay → Update Layout**. In caso di conflitto sui nomi o di asset mancanti, leggi la prima segnalazione della Console prima di procedere. Non serve ricreare il catalogo. Con revisione 8 una nuova apertura lascia invariata la scena.

## Causa verificata

Nel log della sessione originale si trovano due arresti in `CorridorSegmentStreamer.Start`, con `No legal segment exists at plan position 9`. Il vecchio setup iniziale riscriveva l'identificatore del tratto con ostacolo, bersaglio e salto prima di controllare la revisione. Le altre definizioni continuavano a usare il riferimento precedente. Il selettore doveva includere ogni tipo almeno una volta e alla decima scelta rimaneva obbligatorio proprio quello irraggiungibile.

Il piano viene preparato per intero prima del movimento. Il fallimento lasciava sullo schermo tre anteprime da 40 m, con centri X pari a −50, −10 e 30. La sfera partiva da −10 e trovava il bordo a X = 50 dopo circa 60 m. La cartella Library non c'entra con la discordanza tra gli identificatori.

## Come si presenta Gameplay

Apri Gameplay fuori da Play Mode per ispezionare Level. Avviando Play il progetto passa da Bootstrap e dal menu iniziale.

| Oggetto sotto Level | Responsabilità |
| --- | --- |
| Corridor | Ospita lo streamer. Active Segments contiene le tre istanze ordinate e Geometry contiene pavimenti, oggetti e pareti di ogni tratto. |
| Actors | Player Sphere contiene movimento, Visual Shell e Plasma Muzzle. |
| Combat | Gestisce i proiettili e conserva quelli inattivi in Projectile Pool. |
| Presentation | Main Camera e Directional Light. |
| Diagnostics | I due pannelli di movimento e combattimento sono componenti dello stesso oggetto. |

Le definizioni e le griglie sono in `Assets/_Project/Definitions/Segments`. Nella cartella Generation si trovano `CorridorCatalog.asset` e `StandardRun.asset`. La migrazione rinomina anche i sette materiali del prototipo in base al loro uso. I nomi precedenti rimangono nel codice di conversione. I file C# dei vecchi passaggi di setup mantengono il proprio nome storico.

| ID logico | Definizione | Griglia | Cosa si incontra |
| --- | --- | --- | --- |
| clear_straight | ClearStraightSegment | ClearStraightGrid | Rettilineo libero |
| block_slalom | BlockSlalomSegment | BlockSlalomGrid | Blocchi alternati |
| target_gallery | TargetGallerySegment | TargetGalleryGrid | Bersagli distruttibili |
| combat_gap | CombatGapSegment | CombatGapGrid | Blocco, bersaglio e salto di 2 m |

## Verifica in Unity

1. Esegui **Tools → Sphere Corridor → Gameplay → Validate Corridor**. La Console deve confermare 10 scelte per il piano corrente.
2. In **Window → General → Test Runner** esegui le suite EditMode e PlayMode. Il test `GameplayBuildsPastBothPreviewAndSecondPlanBoundary` sposta il bersaglio della camera in modo controllato fino ad almeno 23 istanze create. Controlla ordine, tre istanze attive e presenza di collider sui due lati delle giunzioni. Il movimento manuale e il salto si valutano separatamente.
3. Premi Play, poi **Start Run**. Il pannello **MOVEMENT & CORRIDOR** deve mostrare `Live segments` a 3 e `Created total` in aumento. Supera la posizione X = 50. Il nuovo quarto segmento deve essere `target_gallery`. Procedi oltre dieci istanze e verifica il ritorno al primo tipo. Nel decimo tratto il salto è intenzionale, alla colonna 17 contando da zero. Ci sono altri 4 m di pavimento dopo il salto.
4. Esci e riapri il progetto. Ripeti la validazione per escludere una riscrittura al riavvio. Il seed 2201 deve produrre la stessa sequenza. La casella Repeat For Development controlla solo la ripetizione del piano finito. Il completamento del livello resta fuori da questa modifica.

Se manca un collegamento appare `CORRIDOR STOPPED` con il motivo nei pannelli di sviluppo. Lo streamer disattiva il motore e blocca il corpo della sfera. Correggi i dati segnalati e riavvia Play. Un'anteprima mancante o fuori sequenza viene ricostruita a runtime. In caso di errore di costruzione il tratto posteriore resta disponibile.

## Analisi del codice

I quattro progetti C# generati da Unity contengono già un riferimento a Microsoft.Unity.Analyzers fornito da Visual Studio. La configurazione è in `.editorconfig`. Le anomalie dei messaggi Unity e della gestione dei riferimenti a oggetti Unity sono avvisi. Stile e nomi sono suggerimenti. Il wrapper generato delle azioni di input è escluso dallo stile manuale. Nessuna dipendenza aggiuntiva nel gioco.

**Tools → Sphere Corridor → Diagnostics → Check Code Analyzers** confronta i riferimenti del progetto Visual Studio con quelli esposti dal compilatore Unity per ciascuna assembly del progetto. La voce `no reference` in Unity è possibile anche con Visual Studio configurato. Una voce `unresolved` indica un percorso non trovato. Il comando legge i riferimenti e non certifica l'esecuzione delle regole. In Visual Studio apri la soluzione rigenerata, esegui l'analisi del codice sulla soluzione e filtra l'elenco errori per UNT. Per provare il collegamento in modo reversibile aggiungi temporaneamente un metodo Update vuoto in un MonoBehaviour di prova, verifica il suggerimento UNT0001 e rimuovi il metodo.

Fonti tecniche

- [Microsoft.Unity.Analyzers e integrazione Visual Studio](https://github.com/microsoft/Microsoft.Unity.Analyzers)
- [Regole disponibili](https://github.com/microsoft/Microsoft.Unity.Analyzers/blob/main/doc/index.md)
- [Riferimenti al compilatore Unity](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Compilation.ScriptCompilerOptions.RoslynAnalyzerDllPaths.html)

## Risultati delle verifiche eseguite fuori da Unity

- Eseguito il pianificatore C# con i parametri estratti dagli asset originali. Riprodotto il fallimento alla posizione 9. Dopo la conversione il piano di dieci elementi è valido. Verificata anche una seconda applicazione della conversione.
- Simulato lo streamer C# del progetto con sostituti per scene, camera, griglie, fisica e salvataggio Unity. Con anteprima valida, assente e incompleta si ottengono in ciascun caso 1.003 istanze cumulative dopo 1.000 sostituzioni, sempre tre attive e coordinate contigue. Senza ripetizione si ferma a 10. Simulato anche il rifiuto della quarta istanza, con tre tratti precedenti conservati.
- Verificati i riferimenti della scena di origine e le celle di ingresso e uscita delle quattro matrici da 20 × 6. Solo combat_gap ha una colonna di vuoto.
- Eseguito Roslyn 4.8 con Microsoft.Unity.Analyzers 1.28.0 su runtime, script Editor interessati e sorgenti dei test. Risolti due UNT0008 nel pannello di combattimento e un UNT0023 nel setup. Nessun avviso UNT residuo nei controlli effettuati. La compilazione di controllo usa riferimenti UnityEngine 2021.3, firme sostitutive per API Editor e test, e adattamenti temporanei per i nomi delle API Unity 6. Questi adattamenti restano fuori dalla patch.
- Da confermare in Unity 6.6 la scrittura degli asset e della scena, le suite Test Runner, il comportamento visivo e fisico, l'analisi nell'IDE locale e la build Windows. I risultati simulati non misurano il frame rate.
