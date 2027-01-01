# OSS1 · Comandi della sfera

Patch per Sphere-Corridor(3).zip · Unity 6000.6.0f1 · Input System 1.20.0

## Installazione

1. Chiudi Unity. Estrai lo ZIP nella cartella che contiene Assets, Packages e ProjectSettings. Mantieni i percorsi e sostituisci i file corrispondenti. La patch è relativa allo snapshot indicato sopra.
2. Riapri il progetto e attendi la fine dell’importazione. Non occorre ricreare la scena né rilanciare i setup M1 o M2.
3. Controlla la Console e avvia Play dal menu principale. Nel pannello in alto dovrebbero comparire i comandi da tastiera. Premi A sul gamepad, poi la freccia destra sulla tastiera. I suggerimenti devono seguire l’ultimo dispositivo usato.

Il manifest aggiunge solo `com.unity.inputsystem` a `testables` per rendere disponibile `Unity.InputSystem.TestFramework`. Se nel frattempo il manifest locale è cambiato, conserva le tue dipendenze e integra solo questa voce. Le versioni e il lock file sono invariati.

## Prova di rimappatura in Editor

1. Entra nel livello. Nella Hierarchy seleziona **Player Sphere**. Nell’Inspector cerca **Player Input Reader**.
2. Sotto **Jump** seleziona la riga della tastiera con Spazio. Porta il focus sulla scheda **Game** cliccando la sua linguetta e premi Invio entro 10 secondi. Evita un clic dentro il gioco mentre è in ascolto, perché anche i pulsanti del mouse sono associabili. La corsa prosegue mentre i comandi del giocatore sono sospesi.
3. Rilascia il tasto e premilo di nuovo. Verifica che Invio faccia saltare, che Spazio non faccia più saltare e che il suggerimento coincida. Ferma e riavvia Play. La modifica deve sopravvivere.
4. Avvia un’altra modifica e annullala con Esc. Controlla anche il timeout. Prova a scegliere W per saltare. Finché W è assegnato all’accelerazione, il lettore rifiuta il conflitto e mantiene il valore precedente.
5. Con **Restore all Player defaults** e conferma ripristini tutte le associazioni del giocatore. Prova il ripristino su una configurazione di test.

Il pannello di rimappatura è uno strumento dell’Editor. Il player Windows include lettura, salvataggio, ripristino e API di rimappatura. Il menu opzioni per il giocatore rimane da realizzare. Editor e player Windows usano archivi PlayerPrefs distinti. I test automatici utilizzano chiavi temporanee isolate.

## Verifiche

Apri **Window → General → Test Runner**. Esegui prima EditMode, poi PlayMode. Il filtro `SphereCorridor.Tests` limita la vista ai test del progetto. Il numero di test visibili può aumentare perché il pacchetto Input System è ora testabile.

| Gruppo nuovo | Casi | Verifica |
|---|---:|---|
| PlayerInputReaderTests | 15 | Corrispondenza fra classe e asset, frecce, WASD, levetta, grilletto analogico, mouse e gamepad |
| InputBindingSettingsTests | 4 | Persistenza e ripristino, dati incompleti, conflitti, singola direzione di un asse |
| InputPromptProviderTests | 1 | Suggerimenti per schema, alternative e riuso del testo |
| PlayerInputPlayModeTests | 9 | Pressioni brevi, comandi mantenuti, cambio dispositivo, scollegamento, disattivazione, annullamento, scadenza, rimappatura e salto col motore reale |

Completa la prova su Windows x64 Development a 1920×1080 con tastiera, mouse e gamepad reale. Confronta la stessa sequenza di segmenti usando il seed 2201 della configurazione ricevuta.

- W e → accelerano. S e ← frenano e poi attivano la retromarcia limitata. A e ↓ portano verso la parete vicina, D e ↑ verso quella lontana.
- Prova la levetta sinistra, il D-pad e i grilletti. Una piccola oscillazione della levetta a riposo non deve cambiare i suggerimenti.
- Confronta salto breve e prolungato, pressione appena prima del contatto e salto subito dopo il bordo. Controlla lo sparo e scollega il gamepad mentre tieni premuto RB. Nessun comando deve rimanere attivo. Ricollega il pad e verifica che i suggerimenti tornino al primo comando valido.
- Controlla che la sequenza dei segmenti sia leggibile senza sovrapporsi al pannello di combattimento. Ripeti dopo un ritorno al menu.
- La build normale deve restare priva dell’overlay di sviluppo. Le prestazioni vanno misurate nel player.

## Decisioni tecniche

Il file `Assets/_Project/Input/SphereCorridorInputActions.inputactions` resta la fonte delle associazioni. Il generatore ufficiale produce `SphereCorridorInputActions.cs` nella stessa directory. Il file asmref collega quella directory all’assembly runtime esistente. Eventuali modifiche ai tasti si fanno sull’asset. Dopo il reimport includere anche il C# rigenerato. L’Inspector dell’asset deve avere **Generate C# Class** attivo, classe `SphereCorridorInputActions`, namespace `SphereCorridor.Movement` e percorso predefinito.

Il lettore crea una sola istanza per la sfera e abilita soltanto la mappa Player. La vecchia assegnazione serializzata di inputActions, se ancora presente nel file della scena, viene ignorata. Il setup M1 non la crea più. Il lettore registra le pressioni di Jump e Fire quando Unity segnala l’azione e conserva al massimo una richiesta per comando fino al consumo. In Update legge gli assi e lo stato mantenuto. Il motore conserva FixedUpdate, jump buffer e coyote time. La cadenza rimane di competenza dell’arma.

La soglia iniziale di 0,25 per il passaggio dei suggerimenti al gamepad è regolabile nel lettore. È un valore da provare e non interviene sulla fisica. La tastiera e il mouse condividono uno schema. Il sistema usa le etichette fornite dal dispositivo. Pause e Interact sono rimappabili come azioni esistenti. OSS1 non introduce nuovi gestori di gameplay per queste azioni.

Le preferenze usano `SphereCorridor.PlayerBindings.v1` in PlayerPrefs e il formato JSON degli override Unity. I binding conservano gli identificativi dell’asset. L’API espone `BeginRebind(action, index)`, `CancelRebind()`, `Bindings.TryApply(action, index, path)` e `Bindings.RestoreDefaults()`. L’indice è relativo alla singola azione. Ogni direzione di una combinazione si modifica separatamente. La verifica considera il dispositivo presente, il tipo di controllo, lo schema e i conflitti diretti nella mappa Player. Non è previsto lo scambio automatico dei tasti. Esc è riservato all’annullamento durante l’ascolto.

## Registro delle modifiche e stato delle verifiche

23 dicembre 2026 · OSS1.1–OSS1.5 approvate. Introdotti accesso tipizzato, dispositivo attivo, etichette dinamiche, preferenze locali, Inspector di prova e 29 casi automatici. Aggiornata la guida M1. Nessuna modifica alle scene, al file delle associazioni, alla simulazione, alle armi, al catalogo, alla camera o ai valori di movimento.

Verifica esterna a Unity. La classe C# è stata prodotta eseguendo InputActionCodeGenerator del pacchetto 1.20.0 con un adattatore che legge il JSON dell’asset. Al primo import Unity può normalizzare il file. Roslyn ha compilato il nucleo input contro le firme ricavate dal pacchetto 1.20.0. Il controllo esteso ha usato riferimenti UnityEngine 2021.3.33, una copia temporanea dei tre script fisici con velocity al posto di linearVelocity, firme sostitutive per le API Editor e UnityTest, NUnit Unity 2.0.5 e le firme di InputTestFixture 1.20.0. Nessuno di questi adattamenti è incluso nella patch. Restano da eseguire importazione, compilazione in Unity 6.6, test nel Test Runner, controllo Console e prova del player Windows.

Riferimenti ufficiali per [test degli input](https://docs.unity3d.com/Packages/com.unity.inputsystem@1.20/manual/set-up-test-assemblies.html) e [rimappatura](https://docs.unity3d.com/Packages/com.unity.inputsystem@1.20/api/UnityEngine.InputSystem.InputActionRebindingExtensions.html).
