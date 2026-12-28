# Modifiche

## 2026-12-28 · M3.5.3 e M3.5.4

- Aggiunti Launch Bay e Arrival Bay, due tile, paratie, sorgenti Blender, studio collegato, avanzamento, vittoria e ripetizione del seed. Aggiornati catalogo, profilo, pianificatore, gestione dei segmenti, console, prove EditMode e PlayMode. Il percorso standard finisce alla dodicesima sezione. [Installazione e collaudo](Docs/Development/M3.5.3-4.md).

## 2026-12-28 · M3.5.1 e M3.5.2

- Aggiunti vite per tentativo, recupero locale dopo colpo o caduta, protezione, riepilogo di sconfitta e ripetizione gratuita. Gestiti danni modificabili e array di effetti su colpi e impatti, due asset di esempio, comandi diagnostici e test. Scene e catalogo invariati. [Installazione, regolazioni e collaudo](Docs/Development/M3.5.1-2.md).

## 2026-12-28 · M3.4

- Aggiunti sentinella, modello e studio Blender, tratto di prova, comandi Editor, indicazione di costo e fascia, protezione del giocatore di 0,60 s, test e verifica del pianificatore su 5.000 combinazioni. [Installazione e collaudo](Docs/Development/M3.4.md).

## 2026-12-28 · ART5

- Aggiunti otto moduli Blender e FBX, due studi, bordo del vuoto, cassa, barriera, paratia, anteprima della matrice, comandi Install Modular Obstacles e Place Obstacle Range Ahead e test EditMode e PlayMode. [Installazione, regolazioni e prove](Docs/Development/ART5.md).

## 2026-12-28 · ART4.2

- Aggiunti quattro modelli, studio collegato, materiale SafetyOchre, pannelli a filo, comando Install Modular Walls, anteprima degli ingombri, controllo del supporto e comando di sviluppo weapon.spread. Aggiornati i test delle pareti e della console. [Installazione, comandi e prove](Docs/Development/ART4.2.md).

## 2026-12-27 · ART4.1

- Aggiunti finestre, pannelli distruttibili con bersaglio frontale, validazione degli ingombri, comando Place Wall Range Ahead, test di costruzione e interazione. [Guida e verifiche](Docs/Development/ART4.1.md).

## 2026-12-27 · ART3

- Aggiunti i modelli SatinDeck e ServiceDeck, il materiale per ciascun modello, lo studio Blender, il comando Install Modular Floor e i test della griglia e dello streaming. [Guida e verifiche](Docs/Development/ART3.md).

## 2026-12-27 · ART2.2.2

- Aggiornato Install Modular Sphere per le scene nuove e già installate. Aggiunti il modello fisico dell’anello, la gestione del contatto iniziale e le prove di collisione e riutilizzo del proiettile. [Guida e verifiche](Docs/Development/ART3.md).

## 2026-12-27 · ART2.2.1

- Corretta la deriva dell’apertura del core durante gli spostamenti laterali. Aggiunti il parametro Maximum Shell Lean, il valore Lean nella diagnostica, quattro casi EditMode e una prova PlayMode con le frecce. La patch non sostituisce la scena. [Verifica della rotazione](Docs/Development/ART2.2.1.md).

## 2026-12-27 · ART2.2

- Aggiunti il modello dell’anello, lo studio Blender con tre configurazioni, i materiali URP, i profili, il feedback di sparo e i test. Il comando Install Modular Sphere aggiorna il giocatore nella scena attiva su richiesta. [Installazione e collaudo](Docs/Development/ART2.2.md).

## 2026-12-27 · ART1

- Aggiunti quattro file Blender collegati, due esportazioni FBX, sette materiali URP e due casi di test EditMode. Nessuna modifica alle scene, alla fisica o alla generazione del pavimento. [Procedura e verifiche](Docs/Development/ART1.md).

## 2026-12-26 · OSS5

- Passaggio al pool nativo Unity per i proiettili, pulizia dello stato a ogni rientro e protezione dai rientri duplicati o provenienti da altri pool.
- Aggiunti il comando pool.status, controlli SaintsField, sei test PlayMode e un test EditMode. Esteso il test della console tra le scene. [Guida e verifiche](Docs/Development/OSS5-Projectile-Pool.md).

## 2026-12-26 · OSS4

- Integrato SaintsField con 20 collegamenti obbligatori, validazione delle definizioni e del catalogo, controllo della fabbrica dei proiettili e campi di raffica condizionali.
- Riorganizzati i pannelli di configurazione. Aggiunti il profilo GameplayValidation, sei test EditMode, la licenza e la guida al collaudo.

## 2026-12-26 · OSS3

- Aggiunta console di sviluppo persistente con sette comandi di lettura, ricerca dei log e pausa con ripristino degli input.
- Integrati pacchetto locale 1.9.1, licenza MIT, controllo TMP, preparazione temporanea delle scene, filtro di release e destinazioni distinte per le build Windows.
- Aggiunte quattro verifiche EditMode e tre PlayMode. [Installazione, comandi e collaudo](Docs/Development/OSS3-Console.md).

## 2026-12-26 · OSS2

- Corretto il blocco all'avvio dello streaming. Validazione dei collegamenti, ricostruzione delle anteprime obsolete, verifica della costruzione prima del ritiro e arresto con diagnosi in caso di errore.
- Riorganizzati Gameplay, definizioni, griglie e materiali. Rimossi i setup automatici concorrenti e aggiornati menu e diagnostica.
- Configurate le priorità Roslyn, corretti tre avvisi Unity, memorizzato il riferimento alla camera e aggiunta l'ispezione dei riferimenti agli analizzatori.
- Aggiunti test EditMode per i collegamenti e il seed distribuito e un test PlayMode sulle giunzioni reali. Istruzioni in [OSS2 e Gameplay](Docs/Development/OSS2-Gameplay.md).
