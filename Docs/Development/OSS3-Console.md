# OSS3 · Console di sviluppo

## Installazione e prima prova

1. Chiudi Unity ed estrai la patch sopra la versione Sphere-Corridor(5), nella cartella che contiene Assets e Packages. Mantieni il file .tgz integro in Packages. La cartella Library resta locale.
2. Riapri con Unity 6000.6.0f1. Attendi che Package Manager risolva la dipendenza locale e che termini l'importazione. Il file packages-lock.json viene aggiornato da Unity. Registra nel repository il lock generato e le eventuali nuove risorse di TextMesh Pro con i rispettivi .meta.
3. Premi Play, dai il focus alla finestra Game e premi **F12**. Nel menu digita `game.info` e premi Invio. Richiudi con F12, avvia **Start Run**, apri di nuovo e prova `corridor.status`. Puoi anche chiudere dalla finestra della console. Se F12 è già associato al giocatore, in partita usa F11. Se entrambi sono assegnati, libera uno dei due. Durante una rimappatura la console non intercetta i tasti.
4. Filtra i messaggi cercando `SegmentStream`. Cancella l'elenco con il pulsante di pulizia per iniziare una prova isolata. La pulizia riguarda il pannello e lascia intatto Player.log. `help` elenca i comandi disponibili.

Il prefab richiede il font LiberationSans SDF e le impostazioni standard di TMP. Sul progetto fornito l'Editor richiede automaticamente le sole risorse essenziali di uGUI 2.6.0. In presenza di una precedente importazione parziale o di impostazioni personalizzate la lascia intatta. Per controllare usa **Tools → Sphere Corridor → Diagnostics → Check Console Resources**. Se mancano risorse in un progetto personalizzato, esamina le differenze nella finestra **Window → TextMeshPro → Import TMP Essential Resources**. Non servono gli esempi.

## Comandi di lettura

| Comando | Risultato |
| --- | --- |
| game.info | Prodotto, versione, Unity, piattaforma, modalità e scena attiva |
| run.info | Seed, versioni, difficoltà, lunghezza del piano e ripetizione |
| run.plan | Sequenza ordinata degli ID o motivo del blocco |
| corridor.status | Stato, tratto corrente, attivi, creati, cicli, lunghezza e seed |
| player.status | Posizione, velocità sui tre assi e contatto a terra |
| input.status | Dispositivi, famiglia dei suggerimenti e stato dell'input di gioco |
| combat.status | Integrità, ID arma e numero di colpi |
| pool.status | [Riserva, picco e crescita del pool dei proiettili](OSS5-Projectile-Pool.md) da OSS5 |

Nel menu i comandi riferiti alla partita indicano che non c'è una partita attiva. Le risposte descrivono lo stato al momento della richiesta. Aprire il pannello sospende i controlli, quindi `input.status` riporta la sospensione. Un ciclo viene contato ogni dieci istanze costruite nel piano corrente. La sfera può essere ancora sul tratto precedente.

## Comportamento e architettura

- Il sistema di build dell'Editor prepara copie temporanee di Bootstrap, MainMenu e Gameplay. I file di scena restano inalterati. In Play e nelle build di sviluppo il prefab **Development Console** diventa persistente tramite il singleton della libreria. La radice resta separata da GameBootstrap perché Unity richiede una radice per la persistenza. L'EventSystem integrato nel prefab gestisce il modulo Input System.
- L'assembly SphereCorridor.Diagnostics contiene i comandi e il collegamento al contesto di scena. Il progetto fornisce i riferimenti in fase di preparazione della scena. I componenti runtime continuano a usare AppLog. Il plugin osserva i messaggi di Unity a partire dalla propria attivazione, quindi i primissimi messaggi di avvio possono comparire soltanto nel log di Unity.
- La finestra parte nascosta, senza popup. La soglia è 1.000 messaggi. La libreria elimina i più vecchi a gruppi e raccoglie gli orari. Questa è una soglia di gestione, non una garanzia sul consumo in byte.
- All'apertura viene salvato il valore di Time.timeScale. Il codice sospende input, arma, camera, streaming, menu e pannelli di gioco pertinenti. Svuota le pressioni in attesa e il salto memorizzato. Al ritorno ripristina i componenti che erano attivi e la scala precedente, inclusa un'eventuale pausa. Ogni azione rimasta premuta deve tornare a riposo prima di comandare nuovamente la sfera.
- La modalità pubblica omette l'inserimento nelle scene e filtra IngameDebugConsole.Runtime.dll e SphereCorridor.Diagnostics.dll. Un controllo sul rapporto di build segnala eventuali DLL o asset diagnostici residui. Le risorse TMP sono condivise con l'interfaccia generale e possono essere presenti anche in Release. Il controllo dei file dichiarati nel rapporto non sostituisce una prova dell'eseguibile.

## Build e verifiche da eseguire in Unity

| Passaggio | Risultato atteso |
| --- | --- |
| Window → General → Test Runner | Eseguire EditMode e PlayMode, inclusi ConsolePolicyTests, DevelopmentConsoleTests, PlayerInputPlayModeTests e CorridorStreamingTests |
| Tools → Sphere Corridor → Build → Windows Development | Builds/WindowsDevelopment/SphereCorridor.exe con console e avviso di licenza nella cartella |
| Menu → partita, poi riavvio di Play | Una sola console, nessun messaggio duplicato. Lo storico persiste tra scene della stessa esecuzione |
| Aprire mentre si avanza o si salta | Posizione immutata mentre si digita. Nessun salto o colpo involontario alla chiusura |
| Controller | Scollegare e ricollegare il gamepad, provare gli assi, i suggerimenti e la rimappatura |
| Seed 2201 | Piano di 10, tre tratti attivi, totale creato in crescita anche oltre dieci. Provare il salto in combat_gap |
| Tools → Sphere Corridor → Build → Windows Release | Builds/WindowsRelease/SphereCorridor.exe senza console. F12 non apre nulla. Verificare anche la cartella di output e il rapporto di build |

Per valutare il costo usa lo stesso percorso Windows x64 a 1080p prima e dopo la patch, a console nascosta e aperta. Registra tempo CPU per frame, allocazioni e memoria dopo almeno 1.000 messaggi. A pannello aperto la simulazione è sospesa, quindi misura separatamente il costo dell'interfaccia. La soglia di 1.000 è una prima scelta da rivedere dopo il profilo.

## Verifiche svolte per questa consegna

- Confrontati i file Plugins del tarball OpenUPM e del tag upstream. Controllati i riferimenti nelle tre scene, le proprietà serializzate del prefab e i GUID TMP nel pacchetto ufficiale uGUI 2.6.0.
- Compilazione di controllo C# con Roslyn 4.8 e Microsoft.Unity.Analyzers 1.28.0 su runtime, integrazione, strumenti di build e sorgenti dei test. Usati riferimenti UnityEngine 2021.3, riferimenti Input System 1.20, adattamenti temporanei per API Unity 6 e firme sostitutive per Editor, test e interfaccia del plugin. Questi strumenti restano fuori dalla patch.
- Eseguito il codice originale di DebugLogConsole per la registrazione e l'esecuzione dei sette comandi, usando dati e componenti Unity simulati. Verificati stato senza partita, motivo di errore, cambio di contesto, rimozione dei comandi, scale 0, 0.5 e 1, tasto alternativo, blocco durante il rebind e filtro su 16 combinazioni di opzioni simulate.
- L'Editor Unity e il player Windows non erano disponibili. Restano da verificare la risoluzione UPM, l'importazione TMP, l'UI effettiva, le suite Test Runner, il profilo e l'assenza del plugin nella build pubblica.

## Provenienza e aggiornamento

[In-game Debug Console 1.9.1](https://github.com/yasirkula/UnityIngameDebugConsole/releases/tag/v1.9.1) di Süleyman Yasir KULA, [licenza MIT](../ThirdParty/IngameDebugConsole-LICENSE.txt). Distribuzione originale [OpenUPM](https://package.openupm.com/com.yasirkula.ingamedebugconsole/-/com.yasirkula.ingamedebugconsole-1.9.1.tgz). Commit upstream `afd8381d503c14d0b41c2d5f6711bdc7dc3d59e6`.

SHA-256 del pacchetto incluso

```text
f47b12df064090c95aada42e4823505b12c53dbd039b2ddd06d026f37b470d1d
```

Per aggiornare, sostituire l'archivio e il riferimento nel manifest, verificare licenza, nomi delle assembly, prefab, proprietà serializzate e comandi abilitati. Incrementare BuildCallbackVersion quando cambia la preparazione delle scene. Ripetere entrambe le build. Per annullare la prova ripristinare insieme i file della patch dal progetto di origine e rimuovere soltanto i file aggiunti. Verificare eventuali usi di TMP prima di rimuovere risorse condivise.
