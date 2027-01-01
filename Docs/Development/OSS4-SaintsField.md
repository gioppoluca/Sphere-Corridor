# OSS4 · Verifica delle configurazioni in Unity

## Prima esecuzione

1. Chiudi Unity ed estrai la patch sulla radice di Sphere-Corridor(6), dove si trovano Assets e Packages. Lascia intatto il file `Packages/today.comes.saintsfield-5.33.4.tgz`. Manifest e lock includono il pacchetto locale.
2. Riapri con Unity 6000.6.0f1 e attendi la compilazione. Se si apre SaintsField Setup, chiudilo lasciando disattivata l'estensione globale SaintsEditor. Non servono esempi o estensioni facoltative.
3. Fuori da Play salva le modifiche in corso. Nella finestra Project seleziona **Assets → _Project → Editor → GameplayValidation** e premi **Run** nell'Inspector. Puoi anche aprire **Tools → Saints Field → Auto Validator...** e selezionare lo stesso profilo.
4. Attendi la conclusione. Verifica sia i risultati del pannello sia la Console di Unity. Correggi il singolo dato indicato e ripeti Run. Sul progetto consegnato ci aspettiamo zero segnalazioni. L'esito effettivo va verificato nell'Editor.

Il profilo segue le scene abilitate nelle impostazioni di build, attualmente Bootstrap, MainMenu e Gameplay. Cerca anche i file .asset in Definitions e i .prefab in Prefabs, incluse le sottocartelle. Le cartelle oggi contengono 24 definizioni e 2 prefab. Il profilo si trova sotto Editor, fuori dalla scansione dei contenuti.

La scansione può aprire temporaneamente altre scene e lasciare aperte quelle con problemi. La libreria richiama anche OnValidate. Le normalizzazioni già previste dal progetto continuano quindi ad agire. Controlla eventuali modifiche prima di salvarle. Non occorre premere Fix All. La patch non aggiunge una scansione automatica all'avvio o un blocco della build.

## Che cosa controlliamo

| Componente | Riferimenti necessari nella scena salvata |
| --- | --- |
| PlayerMovementMotor | Definition, Input, Body, Body Collider, Visual Shell |
| CorridorSegmentStreamer | Player, Follow Camera, Instance Root, Segment Catalog, Run Definition |
| OverheadFollowCamera | Target, Motor, Definition |
| PlayerRearBoundary | Body, Follow Camera |
| MovementLabRespawner | Body |
| PlayerWeaponController | Definition, Input, Muzzle, Projectile Factory |
| ProjectilePoolFactory | Projectile Prefab e [controllo della capacità](OSS5-Projectile-Pool.md) da OSS5 |

Required indica il riferimento mancante. L'Inspector usa messaggi in inglese coerenti con il progetto. La scansione di gruppo può usare un testo generico con il percorso del campo. Per Projectile Factory controlliamo anche che il componente assegnato implementi IProjectileFactory. Camera, componenti interni e collegamenti temporanei della console continuano a essere risolti come prima.

ValidateInput richiama IsValid su dieci tipi di definizione. Movimento, salute, danno, arma, partita, segmento, matrice, pavimento, parete ed elemento posizionabile usano le stesse regole del gioco. Il messaggio riguarda l'intero oggetto e compare vicino a un campo di riferimento, per esempio Segment Id. IsValid restituisce il primo problema rilevato. Correggilo e ripeti il controllo.

L'undicesima regola riguarda il catalogo. Il controllo parte dal campo Segment Catalog del componente CorridorSegmentStreamer. Rileva anche cataloghi vuoti, ID duplicati e collegamenti irrisolti. Un catalogo scollegato dalle scene richiede una verifica separata. Il validatore del pacchetto salta le proprietà di tipo array per ValidateInput, quindi non applichiamo l'attributo all'elenco delle definizioni.

Restano facoltativi i modelli grafici sostitutivi, la salute degli elementi che non la prevedono e le celle di contenuto vuote. Per un buco nel pavimento continua a servire la tessera Gap esplicita. Le regole di percorribilità restano in SegmentBlueprintValidator.

Le intestazioni native raggruppano i valori per funzione. Su WeaponDefinition, Burst Shot Count e Burst Shot Interval compaiono solo in modalità Burst. Passando ad Automatic o Single i valori vengono conservati. Sono invariati gli Inspector dedicati alle matrici e alla rimappatura dei comandi.

## Prove di accettazione in Unity

In **Window → General → Test Runner → EditMode** esegui prima GameplayValidationTests. I sette test coprono profilo, scansione dei contenuti, due riferimenti mancanti contemporaneamente, catalogo assente o vuoto, componente di sparo incompatibile, configurazione del pool e limiti di apparizione incoerenti. Le prove che introducono errori usano scene di anteprima o copie temporanee. Esegui poi tutti i test EditMode e PlayMode, inclusi quelli di input, console e corridoio.

| Prova manuale | Risultato atteso |
| --- | --- |
| Su una copia della scena rimuovi Definition e Body dal motore di Player Sphere e ripristinali | Due segnalazioni distinte nell'Inspector, poi nessuna. Per includere nella scansione una scena di prova esterna alla build, aggiungila a una copia del profilo |
| Duplica ClearStraightSegment in Definitions, imposta Minimum Appearances a 3 e Maximum Appearances a 2 | Errore sul limite massimo. Con massimo 3 l'errore scompare. Elimina soltanto la copia di prova |
| Aumenta la velocità di crociera su una copia di PlayerMovementDefinition | Il massimo si adegua come prima grazie a OnValidate |
| Alterna Burst e Automatic su una copia di PlayerPlasmaWeapon | Compaiono e scompaiono i due parametri della raffica, senza perdita dei valori |
| Apri CombatGapGrid e PlayerInputReader | Anteprima e matrici grezze disponibili. Rimappatura funzionante in Play |
| Avvia Start Run e usa F12, run.plan e corridor.status | Seed 2201, 10 tratti, 3 attivi. Nella ripetizione di sviluppo Created supera 10 |
| Esegui Windows Development e Windows Release dal menu Build di Sphere Corridor | Entrambe compilano e avviano il gioco. F12 disponibile solo in sviluppo. Controlla rapporto di build, DLL e dimensioni del player |
| Confronta scene, prefab e definizioni dopo il collaudo | Nessuna riscrittura inattesa dei dati o degli identificativi |

Una scansione senza errori non dimostra che la strada continui durante il movimento. Per quello servono PlayMode e la prova nel player Windows.

## Verifiche svolte senza Unity

- Verificati archivio OpenUPM e sorgenti del tag, compresi gli hash dei contenuti Git LFS, licenza, riferimenti delle assembly, profilo, percorsi e GUID. Controllati i 20 riferimenti presenti nella scena salvata.
- Compilazione di controllo con Roslyn e Microsoft.Unity.Analyzers, con e senza UNITY_EDITOR per il runtime. Usati gli attributi originali, riferimenti UnityEngine 2021.3, Input System 1.20, adattamenti temporanei per API di Unity 6 e firme sostitutive per Editor, test e parti dei plugin. La DLL del runtime così compilata senza UNITY_EDITOR non contiene riferimenti a SaintsField. Il contenuto effettivo della build va controllato separatamente.
- In una simulazione C# con tipi Unity sostitutivi, caricate dai dati serializzati le 20 definizioni che espongono il messaggio, verificati il catalogo e la sequenza del test con seed 2201. Provati dati errati, ripristino dei limiti e componente di sparo incompatibile.
- Verificati l'integrità della patch e il confronto con lo ZIP originale. Nessuna esecuzione dell'Editor, del validatore completo, del Test Runner o delle build Windows in questo ambiente.

## Pacchetto e aggiornamenti

[SaintsField 5.33.4](https://github.com/TylerTemp/SaintsField/releases/tag/5.33.4) · [OpenUPM](https://package.openupm.com/today.comes.saintsfield/-/today.comes.saintsfield-5.33.4.tgz) · [Licenza MIT](../ThirdParty/SaintsField-LICENSE.txt)

SHA-256 dell'archivio incluso

`19fde5e6deed6cd7102b0f19bb3c9f79f9cfd9ae5a0f04855c918e49f1a68394`

SphereCorridor.Runtime referenzia SaintsField.Runtime per compilare gli attributi. La libreria li condiziona a UNITY_EDITOR. I callback aggiunti sono delimitati dallo stesso simbolo. Solo la suite EditMode referenzia direttamente SaintsField.Editor. I dati mantengono i tipi Unity originali.

Per aggiornare, controlla il tag, il pacchetto, le licenze, il GUID di AutoValidatorTargets e le API di Validator e SaintsValidator. Aggiorna il riferimento locale e verifica il lock in Unity. Ripeti il collaudo. Per annullare, ripristina insieme i sorgenti e i file dei pacchetti della versione di partenza e rimuovi solo le aggiunte della patch, inclusi i rispettivi .meta.
