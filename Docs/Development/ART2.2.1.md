# ART2.2.1 · Asse della corazza

## Installazione dopo ART2.2

1. Esci da Play. Verifica che in Gameplay, sotto Level → Actors → Player Sphere, siano presenti Equipment Ring e Visual Shell → Rolling Armor. Salva la scena con Ctrl+S prima di chiudere Unity. Un backup in Temp può scomparire alla chiusura.
2. Estrai la patch nella radice di Sphere Corridor, accanto ad Assets e ProjectSettings. Se hai aggiunto voci ai registri, unisci le sole sezioni ART2.2.1.
3. Riapri il progetto. Se l’anello era già installato puoi giocare subito. Soltanto se c’è ancora la sfera primitiva, apri Gameplay ed esegui Tools → Sphere Corridor → Gameplay → Install Modular Sphere, poi salva.
4. Per modificare l’inclinazione seleziona Assets/_Project/Definitions/PlayerMovementDefinition.asset. Sotto Visual Shell imposta Maximum Shell Lean. Il valore iniziale proposto è 10°. Prova 5° se vuoi un effetto più discreto, oppure 0° per bloccare del tutto l’inclinazione. Il file di configurazione locale resta intatto durante l’estrazione.

## Comportamento

La vecchia rotazione usava la direzione complessiva di viaggio. Due deviazioni opposte intervallate da un avanzamento potevano lasciare la corazza inclinata anche con velocità laterale nulla. La nuova posa parte dall’orientamento di importazione a ogni passo. Accumula soltanto l’angolo dovuto al moto avanti e indietro sul terreno. L’inclinazione esterna dipende dal rapporto fra velocità laterale e massima velocità laterale. Segue accelerazione e decelerazione già configurate. In aria la fase di rotolamento resta ferma e l’inclinazione segue la velocità laterale.

## Collaudo

- A velocità di crociera premi ↑, rilascia, premi ↓ e rilascia. Ripeti rapidamente. Il bordo del core deve rimanere sul fianco. Quando Lateral arriva a zero anche Lean deve indicare zero e le piastre devono continuare a ruotare.
- Verifica che alla frenata completa l’asse torni orizzontale e che in retromarcia le piastre girino in senso inverso. Prova salto, atterraggio e sparo durante una diagonale. L’anello e il punto di sparo devono mantenere la direzione.
- In Test Runner esegui EditMode → ShellRotationTests e PlayMode → PlayerInputPlayModeTests, in particolare LateralReleaseRestoresImportedAxleWhileRolling. Il test crea un giocatore isolato, senza alterare Gameplay.
- Per riprodurre il confronto numerico usa X costante a 7 m/s, raggio 0,6 m, passo 0,02 s, velocità laterale massima 5 m/s e accelerazione laterale 22 m/s². Applica 15 passi verso +Z, 15 neutri, 15 verso −Z, 30 neutri. Alla fine la posizione laterale è di nuovo quella iniziale. La deviazione dell’asse scende da 54,43° con il metodo precedente a 0° con questa correzione.

## Verifiche di preparazione

Compilazione C# di controllo con Roslyn e riferimenti parziali. Quattro casi numerici eseguiti su .NET con adattatore System.Numerics per i calcoli Unity, incluse due serie di 6.000 passi. Le verifiche nell’Editor Unity 6000.6.0f1 e il collaudo visivo in gioco rimangono da eseguire.
