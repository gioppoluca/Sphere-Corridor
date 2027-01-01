# OSS5 · Riutilizzo dei proiettili

## Prima prova

1. Chiudi Unity ed estrai la patch nella radice di Sphere-Corridor(7), accanto ad Assets e Packages. Puoi mantenere la cartella Library. Non occorre installare pacchetti o rigenerare la scena.
2. Riapri con Unity 6000.6.0f1. Attendi la compilazione. In Project seleziona **Assets → _Project → Editor → GameplayValidation** e premi **Run**.
3. In Play avvia **Start Run**, apri la console con **F12** e digita `pool.status`. Se F12 è già assegnato al giocatore, usa F11 libero.
4. Chiudi la console, spara per alcuni secondi e riaprila. Confronta `combat.status` e `pool.status`. Chiudi la console per far passare il tempo. Dopo oltre due secondi senza sparare, verifica che tutti i colpi siano rientrati.

Esempio atteso subito dopo l'avvio, prima del primo colpo

```text
Projectile pool | Total 12 | Active 0 | Inactive 12 | Prewarm 12 | Max retained 32 | Peak active 0 | Created after prewarm 0
```

| Indicatore | Significato |
| --- | --- |
| Total | Istanze attualmente gestite. È la somma di Active e Inactive |
| Active | Colpi in volo al momento del comando |
| Inactive | Istanze disponibili per il prossimo colpo |
| Prewarm | Istanze distinte preparate all'avvio |
| Max retained | Limite delle istanze inattive conservate |
| Peak active | Massimo numero di colpi contemporanei in questa partita, esclusa la preparazione |
| Created after prewarm | Totale cumulativo delle nuove istanze costruite dopo la preparazione, comprese eventuali eccedenze poi eliminate |

La console mette in pausa il gioco. Active può essere zero se tutti i proiettili hanno già colpito qualcosa. In quel caso controlla Peak active. Con la configurazione originale l'arma automatica spara ogni 0,25 secondi e ogni proiettile dura al massimo 2 secondi. Ci aspettiamo che la riserva iniziale basti durante il fuoco normale. Un valore di Created after prewarm maggiore di zero segnala che, almeno una volta, mancavano proiettili liberi. Confrontalo con il picco prima di cambiare i parametri.

## Configurazione e funzionamento

In **Gameplay → Level → Combat**, Projectile Pool Factory conserva i quattro campi serializzati originali. Projectile Prefab è obbligatorio. Inactive Root può essere vuoto, nel qual caso viene usato il Transform della fabbrica. Il gruppo Projectile Pool è attivo nella scena, mentre i singoli oggetti a riposo sono disattivati. Mantieni attivo il gruppo anche durante la partita.

Prewarm Count può essere zero e deve rientrare nel limite Maximum Retained, che deve essere positivo. SaintsField segnala configurazioni incoerenti. All'avvio la stessa regola blocca l'inizializzazione del pool e produce un errore Combat. Configura la fabbrica prima dell'attivazione. Riavvia la scena dopo aver cambiato i valori.

- ProjectilePoolFactory usa [UnityEngine.Pool.ObjectPool](https://docs.unity3d.com/6000.6/Documentation/ScriptReference/Pool.ObjectPool_1.html). Riserva lo spazio iniziale e preleva simultaneamente le istanze prima di restituirle. Alternare un singolo prelievo e una restituzione potrebbe preparare sempre lo stesso oggetto.
- L'arma continua a invocare IProjectileFactory.TrySpawn. Il comando legge il pool collegato all'arma della sfera. Non cerca oggetti nella scena e non influenza la simulazione.
- L'istanza riceve posizione, direzione e dati del colpo prima di essere attivata. Al rientro perde la richiesta precedente, il riferimento alla sorgente, i dati di traiettoria, il tempo e lo stato dell'avviso sulle collisioni. Torna disattivata all'origine locale della riserva. Un'arma divenuta indisponibile fa rientrare il colpo al passo fisico successivo.
- La restituzione di un oggetto estraneo o già rientrato produce un avviso e lascia invariati i contatori. Sono abilitati anche i controlli di raccolta di Unity. Il riuso può avvenire in ordine diverso dalla vecchia coda.
- Se si richiedono 40 colpi contemporaneamente, con i valori iniziali ne vengono creati altri 28. Al rientro dei 40 colpi, 32 rimangono disponibili e Unity distrugge le 8 eccedenze a fine frame. Il pool viene rilasciato alla distruzione della fabbrica. La scena è proprietaria anche dei colpi ancora attivi. Una nuova scena riparte con nuovi contatori.

## Collaudo in Unity

| Dove | Prova | Risultato atteso |
| --- | --- | --- |
| EditMode · GameplayValidationTests | Prefab mancante e prewarm 33 con limite 32 su una scena di anteprima | Errori distinti e scomparsa degli errori al ripristino |
| PlayMode · ProjectilePoolTests | 12 colpi, raffica di 40, 100 riusi a freddo, restituzioni errate, impatto e scadenza | Nessuna duplicazione, nessun residuo del colpo precedente, contatori coerenti |
| PlayMode · ProjectilePoolSceneTests | Caricare e scaricare Gameplay due volte con un proiettile attivo | Scompaiono tutte le istanze precedenti, contatori azzerati al nuovo avvio |
| PlayMode · DevelopmentConsoleTests | Comando nel menu, in partita e dopo il ritorno al menu | Numeri nella partita, indicazione di assenza partita nel menu |
| Entrambe le suite complete | Input, console, corridoio e combattimento | Nessuna regressione |
| Windows Development | Verificare i comandi e sparare contro blocchi immuni e bersagli vulnerabili | Cadenza e danni invariati, comandi leggibili |
| Windows Release | Verificare funzionamento dell'arma, riavvio e assenza di console F12 | Nessuna dipendenza dalla diagnostica per sparare |

Per confrontare le prestazioni usa due build Windows x64 equivalenti a 1080p, seed 2201, stesso percorso e stesso intervallo di fuoco. Misura tempo CPU e allocazioni dopo la preparazione iniziale. Il cambio di gestione non implica un aumento degli FPS.

## Verifiche svolte per la consegna

- Confronto con l'archivio di partenza, verifica dei riferimenti, dei valori della scena e dei campi serializzati. Nessuna modifica alle scene, ai prefab, alle definizioni, alla generazione del corridoio o ai pacchetti.
- Compilazione di controllo C# con Roslyn e Microsoft.Unity.Analyzers, con e senza UNITY_EDITOR per il runtime. Usati riferimenti UnityEngine 2021.3, Input System 1.20, attributi originali SaintsField, adattamenti temporanei per le API Unity 6 e firme sostitutive per parti dell'Editor, plugin e test.
- Tre prove di comportamento sul codice precedente e cinque sul nuovo codice eseguite in un simulatore C# con NUnit. Il simulatore sostituisce ciclo di vita, fisica e pool di Unity. Le cinque prove sono state ripetute con due ordini di riuso. Interprete della console originale provato con dati simulati, compresi pool assente, contatori e distacco dalla scena.
- L'Editor Unity e il player Windows non erano disponibili. Restano da eseguire il Test Runner reale, la verifica visiva SaintsField, il riavvio effettivo della scena, le due build e il profilo delle prestazioni.
