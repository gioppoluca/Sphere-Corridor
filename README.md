# Sphere Corridor

Gioco d’azione 2.5D per PC Windows. Ogni livello ha un traguardo e viene generato prima della partenza. La campagna ha una lunghezza scelta all’avvio. La modalità continua genera altri livelli finiti.

[Atlante visivo · 15 tavole](Docs/Art/Atlas.md) · [Strategia e tutorial VFX](Docs/Art/VFX.md) · [Tempi e avvisi per difficoltà](Docs/Development/H1.1.md)

## Prove VFX e avvisi

In partita, da F12, prova `vfx.shot sonic 3` e `vfx.shot bolt 2` con il plasma frontale. Ripristina la configurazione normale con `vfx.off`. I due studi mantengono il danno e la gittata nominale del plasma. La potenza di prova modifica la resa grafica. [Guida e parametri](Docs/Art/Sphere-Corridor-VFX1-Pipeline.md) · [Confronto interattivo offline](Docs/Art/Sphere-Corridor-VFX1-Laboratorio.html).

## Avvio rapido

Apri il progetto in Unity 6000.6.0f1 con URP. Avvia da Bootstrap e scegli una partita. Per provare tutte le armi premi **Esc** o **Start**, vai alla riga **Assetto di prova**, seleziona **Completo** verso destra e riprendi con **Invio** o il pulsante sud del gamepad. Tieni premuto il fuoco con il mouse sinistro, Ctrl sinistro, il dorsale destro o il pulsante ovest. Puoi cambiare un singolo aggancio con le frecce o lo stick sinistro.

L’anello completo ha quattro archi e otto agganci. La configurazione iniziale usa solo il plasma frontale. In prova puoi installare qualunque modulo su qualunque aggancio. Il frontale deve restare armato. L’assetto di prova vale per il livello corrente. Per riprendere usa Invio o il pulsante sud. In pausa durante una campagna Esc riporta al menu. [Installazione, modelli e prove W1](Docs/Development/W1.md).

## Armi

I valori seguenti provengono dalle 15 righe di [WeaponTable.asset](Assets/_Project/Definitions/Combat/WeaponTable.asset). Apri **Tools → Sphere Corridor → Bilanciamento** per modificarli. Il danno è per colpo o raggio, prima di bonus, effetti e resistenze. L’intervallo è quello base fra attivazioni. Un nemico può attendere anche una linea di tiro o la fine del preavviso. La colonna rischio si somma al costo dell’avversario.

| ID arma | Impiego | Danno | Modalità | Intervallo (s) | Velocità o portata | + rischio |
|---|---|---:|---|---:|---|---:|
| `player_plasma_pulse` | Anello · impulso di energia | 1 | Automatico | 0,25 | 24 m/s | 0 |
| `player_laser` | Anello e bonus laser · raggio istantaneo | 1 | Automatico | 0,25 | 48 m | 0 |
| `player_wave` | Anello · onda larga 1,55 m | 1 | Automatico | 0,54 | 17 m/s | 0 |
| `player_missile` | Anello · missile guidato intercettabile | 2 | Automatico | 0,88 | 18 m/s | 0 |
| `broadside_laser` | Postazione e bonus laterale | 3 | Automatico | 0,12 | 16 m | 0 |
| `sentry_pulse` | Sentinella · impulso | 1 | Singolo | 1,2 | 11 m/s | 0 |
| `sentry_laser_beam` | Sentinella laser · raggio dopo avviso | 1 | Singolo | 1,65 | 14 m | 2 |
| `turret_pulse_weapon` | Torretta a impulso | 1 | Singolo | 1,6 | 12 m/s | 0 |
| `turret_burst_weapon` | Torretta a raffica | 1 | Raffica ×3 ogni 0,12 s | 1,6 | 12 m/s | 2 |
| `guardian_pulse` | Guardiano · impulso | 1 | Singolo | 1,8 | 11 m/s | 0 |
| `vespa_sting` | Vespa · puntura | 1 | Raffica ×11 ogni 0,08 s | 3,2 | 13 m/s | 1 |
| `web_bolt` | Weaver · tela che rallenta fino al blocco | 1 | Singolo | 1,65 | 15 m/s | 1 |
| `seeker_missile` | Bulwark · missile guidato intercettabile | 1 | Singolo | 2,6 | 9 m/s | 2 |
| `radial_laser` | Phase Core · 12 raggi a 30° | 1 | Singolo | 2,75 | 40 m | 3 |
| `tracker_pulse` | Tracker e variante da impatto | 1 | Singolo | 1,95 | 9 m/s | 0 |

Le quattro armi dell’anello usano il tipo di danno plasma. Cambiano traiettoria, tempo di arrivo e ingombro. Il blocco immune resiste quindi anche a onda, laser e missile. L’onda si arresta sul primo ostacolo valido. Il missile cerca un nemico visibile entro 21 m, con un semicono di 34° rispetto alla bocca, e può correggere la rotta per 1,2 s fino a 108°/s. Senza bersaglio parte diritto.

## Nemici

Integrità iniziale prima dei modificatori. Le varianti con una propria riga di rischio sono riportate separatamente. La colonna alleati indica le dipendenze obbligatorie nello stesso segmento.

| Unità e comportamento | ID | Integrità | Arma | Alleati richiesti |
|---|---|---:|---|---|
| Sentinella · pattuglia e mira dopo un avviso | `sentry_drone` | 3 | `sentry_pulse` | — |
| Sentinella laser · colpisce lungo il raggio | `sentry_laser` | 3 | `sentry_laser_beam` | — |
| Torretta fissa a impulso | `turret_pulse` | 3 | `turret_pulse_weapon` | — |
| Torretta fissa a raffica | `turret_burst` | 3 | `turret_burst_weapon` | — |
| Vespa esterna · guardia o Raider in transito | `vespa` | 3 | `vespa_sting` | — |
| Weaver · aracnide rapido, immobilizza con la tela | `weaver` | 3 | `web_bolt` | — |
| Bulwark · cingolato lanciamissili | `bulwark` | 5 | `seeker_missile` | — |
| Phase Core · si teletrasporta e spara a 360° | `phase_core` | 4 | `radial_laser` | — |
| Tracker · insegue anche dopo il sorpasso | `tracker` | 4 | `tracker_pulse` | — |
| Tracker da impatto · può riprovare dopo una carica a vuoto | `ram_tracker` | 4 | `tracker_pulse` | — |
| Esploratore · segnala la sfera al Tracker | `scout` | 3 | — | `tracker` |
| Supporto · ripara la sentinella | `support_drone` | 3 | — | `sentry_drone` |
| Coordinatore · alterna gli attacchi dei compagni | `coordinator` | 3 | — | `sentry_drone`, `tracker` |

**Vespe.** La guardia pattuglia la finestra. Dal livello 16 il 45% degli incontri idonei può usare la Raider, che attraversa il tratto sparando senza preavviso. Le due varianti condividono la riga di rischio. Le postazioni fisse sono disponibili dal livello 18, quelle su rotaia dal 24. La rotaia esclude il passaggio della Raider. Le pareti chiuse restano copertura. Una finestra ordinaria lascia passare i colpi in ingresso. Per sparare verso l’esterno serve un varco che lo permetta o la finestra abilitata dalla postazione.

**Boss.** Il profilo standard aggiunge un’arena finale ogni cinque livelli prima del traguardo. Il guardiano finale ha 15 punti base e rischio 10. Il guardiano intermedio ha 9 punti e rischio 6, con arena intermedia disattivata nel profilo standard. Dal livello 15 la rotazione prevede anche Weaver, Bulwark e Phase Core. La sfera può fermarsi e muoversi nell’arena. I boss usano parametri separati dalle righe ordinarie.

## Ostacoli, pareti e pavimenti

| ID | Effetto |
|---|---|
| `plasma_immune_block` | Blocco immune al plasma · aggirare o saltare |
| `freight_case` | Cassa distruttibile · 2 punti di integrità |
| `breakaway_rail` | Barriera distruttibile · 3 punti di base, 4 dal livello 20 |
| `retracting_gate` | Paratia retrattile · alterna apertura e chiusura |
| `closing_wall_trap` | Pressa · contatto in chiusura dannoso, schiacciamento letale |
| `firing_window` | Finestra · consente il tiro nemico verso il corridoio |
| `flush_panel` | Pannello distruttibile a filo, senza leva sporgente |
| `hull_breach` | Breccia · tiro nei due sensi, uscire dal bordo è letale |
| `gap` | Vuoto · richiede salto o cambio corsia |
| `damage_tile` | Piastra elettrica · danno al contatto |
| `slippery_tile` | Superficie scivolosa · riduce la presa |
| `propulsion_tile` | Propulsore · spinta in avanti |
| `fragile_deck` | Pavimento fragile · cede e lascia un varco |
| `shield_disruptor_tile` | Disturbatore · scarica lo scudo residuo, innocuo a scudo vuoto |
| `noisy_panel` | Allarme · richiama una pattuglia raggiungibile |
| `brake_tile` | Freno magnetico · rallentamento temporaneo |
| `launcher_tile` | Trampolino · lancio verticale |
| `return_block` | Blocco riflettente · Spara frontalmente una volta, poi spostati di lato. Il blocco è solido e restituisce il colpo. |
| `return_panel` | Parete riflettente · Attiva `weapon.kit demo` e spara di lato quando arrivi all’altezza del pannello. Avanza per evitare il ritorno. |
| `spike_deck` | Punte retrattili · Salta o cambia corsia quando la barra si accorcia. Le punte emerse infliggono 2 danni. |
| `phase_deck` | Piattaforma a tempo · Osserva il simbolo che si restringe. Quando manca il pavimento, salta, aspetta o aggira la casella. |
| `smoke_vent` | Griglie fumogene · Rallenta prima delle griglie e cerca la torretta oltre la nube. Il fumo lascia passare i proiettili. |
| `rising_saw` | Lama verticale · Il disco emerge dal pavimento e infligge 2 danni. Cambia corsia prima che salga. |
| `pulse_fence` | Barriera elettrica a tempo · Frena davanti agli archi. Attraversa dopo lo spegnimento. Il campo acceso blocca la sfera e infligge 1 danno. |
| `folding_deck` | Piastra a libro · Lascia la casella con la X prima che il battente la copra. Lo schiacciamento è letale. |
| `sliding_saw` | Lama orizzontale · Salta il disco o esci dalle tre corsie segnate. Il contatto infligge 2 danni. |
| `switch_fence` | Barriera con piastra · Passa a terra sulla piastra centrale con le due barre. Il campo attivo blocca il passaggio e infligge 1 danno. |
| `rolling_crusher` | Sfera schiacciatrice · Allontanati dal binario a tre corsie. Il rullo in movimento uccide solo il giocatore. |

Le varianti H1 entrano nelle estrazioni dal livello 17, secondo le soglie sotto indicate. Gli ostacoli che si muovono riservano tutte le caselle attraversate. Le barriere a tutta larghezza richiedono spazio per frenare e un passaggio verificato al centro. La variante con piastra comprende anche il comando nel proprio costo. [Esempi ripetibili per tutti gli 11 pericoli](Docs/Development/H1.md).

Il catalogo dei moduli comprende anche il muro strutturale `structural_wall`, il pavimento normale `standard_floor` e le due pavimentazioni di partenza e arrivo `launch_bay_deck` e `arrival_bay_deck`. Il pannello con leva `breakaway_panel` e il bersaglio di prova `plasma_vulnerable_target` esistono come asset fuori dalle estrazioni di StandardHazards. Il pavimento di allarme richiede una pattuglia nel raggio del segnale. I compagni distrutti non vengono rimpiazzati durante lo scontro.

## Come leggere la tabella dei rischi

[StandardLevel](Assets/_Project/Definitions/Generation/StandardLevel.asset) determina la lunghezza e il budget. [StandardHazards](Assets/_Project/Definitions/Generation/StandardHazards.asset) determina le estrazioni. I valori qui sotto descrivono il profilo standard H1. Dopo una modifica di bilanciamento fanno fede gli asset.

- Per il livello **L** il budget ordinario è **60 + 5 × (L − 1)**. In campagna si applica anche la percentuale di pressione della tappa. La lunghezza è un intero tra 11 e 13 più la parte intera di L/10. Baie e arene sono aggiuntive.
- Il quoziente intero va a ogni segmento. I punti di resto sono distribuiti lungo il livello con fase determinata dal seed. Al livello 5, con 12 segmenti e pressione al 100%, 80 punti danno otto segmenti da 7 e quattro da 6.
- Il segmento ordinario misura 20 × 6 celle da 2 m. Due colonne di ingresso e due di uscita restano libere. Compatibilità, spazio, percorso praticabile e cadenza limitano le estrazioni. Un residuo inutilizzato è ammesso.
- **L / T** indica livello minimo e fascia minima. **Peso** è relativo agli altri candidati ammessi. Un peso di 10 su un totale di 50 vale il 20% per quella estrazione. Il costo del nemico comprende già il supplemento dell’arma. **Max** è la quota nel segmento, **pausa** il numero di segmenti di intervallo. **Drop** indica l’idoneità a portare un bonus dopo la prima estrazione del segmento.
- Un gruppo deve poter essere posizionato insieme. Gli alleati richiesti fanno salire il costo anche oltre il residuo. Al livello 35, un coordinatore da 2 con sentinella da 7 e Tracker da 5 costa complessivamente 14 se occorre inserirli tutti.
- Le biforcazioni sono disponibili dal livello 6. Ogni ramo ha il proprio budget. Le uscite sono al massimo sei, con ricongiungimento prima del bivio successivo. Il bivio classico parte da 1 punto in uscita e 0 al rientro, discesa e sopraelevata da 2 e 1, le porte laterali da 0 e 0. Ogni costo sale di un punto ogni 10 livelli a partire dal livello 6, fino a 5. Il rischio totale generato include le alternative, mentre il giocatore ne affronta una sola. Dal livello 15 sono ammessi anche tratti a S con pericoli compatibili.

### Le 41 regole attive nel catalogo

| ID | L / T | Costo con arma | Peso a livello L | Max | Pausa | Drop |
|---|---:|---:|---|---:|---:|---:|
| `breakaway_rail` | 1 / 0 | 2 | 5 | 2 | 0 | 0% |
| `damage_tile` | 1 / 0 | 1 | 6 | 2 | 0 | 0% |
| `freight_case` | 1 / 0 | 1 | 8 | 4 | 0 | 0% |
| `plasma_immune_block` | 1 / 0 | 1 | max(0, 11 − L) | 4 | 0 | 0% |
| `slippery_tile` | 2 / 0 | 1 | 5 | 1 | 0 | 0% |
| `noisy_panel` | 3 / 0 | 1 | 8 | 1 | 0 | 0% |
| `propulsion_tile` | 3 / 0 | 2 | 4 | 1 | 1 | 0% |
| `retracting_gate` | 3 / 0 | 2 | L + 2 | 1 | 1 | 0% |
| `sentry_drone` | 3 / 1 | 3 → 7 | min(15, L) | 1 | 1 | 70% |
| `fragile_deck` | 4 / 0 | 2 | 5 | 1 | 1 | 0% |
| `shield_disruptor_tile` | 5 / 0 | 1 | 2 | 1 | 1 | 0% |
| `firing_window` | 6 / 0 | 0 | 3 | 1 | 1 | 0% |
| `gap` | 6 / 1 | 2 | 3 | 2 | 1 | 0% |
| `flush_panel` | 8 / 0 | 0 | 3 | 1 | 1 | 0% |
| `hull_breach` | 12 / 0 | 2 | 7 | 1 | 1 | 0% |
| `turret_pulse` | 12 / 0 | 4 | 8 | 1 | 1 | 80% |
| `vespa` | 14 / 0 | 3 + 1 = 4 | 9 | 1 | 1 | 0% |
| `brake_tile` | 15 / 0 | 1 | 4 | 1 | 0 | 0% |
| `weaver` | 15 / 0 | 3 + 1 = 4 | 11 | 1 | 1 | 55% |
| `launcher_tile` | 16 / 0 | 2 | 4 | 1 | 0 | 0% |
| `turret_burst` | 16 / 0 | 4 + 2 = 6 | 6 | 1 | 1 | 90% |
| `return_block` | 17 / 0 | 2 | 7 | 1 | 1 | 0% |
| `return_panel` | 17 / 0 | 1 | 7 | 1 | 1 | 0% |
| `spike_deck` | 17 / 0 | 2 | 9 | 1 | 1 | 0% |
| `bulwark` | 18 / 0 | 4 + 2 = 6 | 11 | 1 | 1 | 55% |
| `closing_wall_trap` | 18 / 0 | 5 | 8 | 1 | 1 | 0% |
| `phase_deck` | 18 / 0 | 2 | 8 | 1 | 1 | 0% |
| `smoke_vent` | 18 / 0 | 2 | 9 | 1 | 1 | 0% |
| `sentry_laser` | 19 / 1 | 3 + 2 = 5 | min(10, L) | 1 | 1 | 100% |
| `rising_saw` | 19 / 0 | 3 | 8 | 1 | 1 | 0% |
| `pulse_fence` | 20 / 0 | 4 | 10 | 1 | 1 | 0% |
| `phase_core` | 21 / 0 | 4 + 3 = 7 | 11 | 1 | 1 | 55% |
| `tracker` | 22 / 0 | 5 | 11 | 1 | 1 | 55% |
| `folding_deck` | 22 / 0 | 4 | 8 | 1 | 1 | 0% |
| `sliding_saw` | 23 / 0 | 4 | 8 | 1 | 1 | 0% |
| `switch_fence` | 24 / 0 | 5 | 11 | 1 | 1 | 0% |
| `rolling_crusher` | 26 / 0 | 5 | 10 | 1 | 1 | 0% |
| `ram_tracker` | 28 / 0 | 6 | 7 | 1 | 1 | 55% |
| `scout` | 30 / 1 | 1 | 13 | 1 | 1 | 20% |
| `support_drone` | 32 / 1 | 1 | 11 | 1 | 1 | 20% |
| `coordinator` | 35 / 1 | 2 | 16 | 1 | 1 | 20% |

La sentinella a impulso aumenta di un punto di costo e di integrità ai livelli 6, 11, 16 e 21. La variante laser resta a costo 5. Dal livello 16 la sentinella a impulso costa quindi più di quella laser. Il peso del blocco immune scende a zero dal livello 11. Le due pareti a costo zero hanno comunque quota e pausa. Le formule possono anche cambiare presa del pavimento, cadenza della torretta, durata della chiusura, velocità della Vespa, integrità dei nemici e tentativi di carica.

## Bonus e passaggio di livello

[StandardBonuses](Assets/_Project/Definitions/Generation/StandardBonuses.asset) assegna al massimo una ricompensa per segmento. La prima probabilità è il minimo tra 90% e 12% × (L − 1). Poi ciascun nemico supera il proprio tiro Drop. Fra gli idonei si sceglie un portatore equiprobabile e si estrae il bonus per peso. Il rilascio richiede la morte o distruzione del portatore. Il 100% in tabella da solo non garantisce una ricompensa.

| Bonus | Livello | Quantità base | Capacità | Peso | Al livello seguente |
|---|---:|---:|---:|---:|---|
| Riparazione · `repair` | 3 | 2 | immediata | 3 | Nessun riporto |
| Scudo · `shield` | 3 | 3 | 6 | 3 | Nessun riporto |
| Laser · `laser` | 3 | 12 | 24 | 2 | Cariche residue |
| Tiro obliquo · `spread` | 3 | 18 | 36 | 2 | Cariche residue |
| Laser laterale · `broadside` | 26 | 5 | 10 | 2 | Cariche residue |

Il bonus laser sostituisce temporaneamente il tiro frontale e cresce di due cariche ogni cinque livelli dal livello 3 fino al 23. Il tiro obliquo aggiunge due colpi a ±24° oltre ai moduli installati. Il laser laterale sfrutta le aperture abilitate. In Normale le vite vengono ripristinate al cambio di livello. In Difficile si mantengono le vite rimaste al traguardo, comprese quelle guadagnate.

## Verifica in partita

Le animazioni di barre, simboli e frecce sono attive a ogni difficoltà. Testi e secondi compaiono in Facile. Usa `hazard.hints animations` per vedere solo le animazioni, `hazard.hints off` per spegnere tutti gli aiuti facoltativi. In StandardCampaign puoi impostare Animate Hazards separatamente per ogni difficoltà. In Editor o Development premi **F12** e usa `hazard.hints on` per riattivare gli aiuti, `hazard.hints timers` per isolare i tempi, `hazard.hints auto` per tornare alla difficoltà scelta. La tabella di configurazione è [StandardCampaign](Assets/_Project/Definitions/Generation/StandardCampaign.asset).

Per provare la barriera con piastra apri **F12** e lancia `run.start 24 1 56`. Dopo il caricamento esegui `tile.approach switch_fence`. Il comando di avvicinamento opera sul primo segmento ordinario della partita singola.

In Editor o Development premi **F12**. Usa `weapon.kit demo`, `weapon.kit base` e `weapon.kit status` per confrontare gli assetti. Con `run.start 35 1 362` in partita singola e poi `run.segment 1` puoi leggere gli inserimenti e la spesa effettivi. Vedi anche [squadre e dipendenze](Docs/Development/AI3.1.md) e [Vespa Raider](Docs/Development/C3.4.md).

Per le verifiche di base consulta [setup and acceptance checks](Docs/Development/OSS2-Gameplay.md),
[segment rules](Docs/Development/M2.3-Segment-Catalog.md) e
[input configuration](Docs/Development/OSS1-Input.md).

## Inspector validation

Outside Play mode, select **Assets → _Project → Editor → GameplayValidation**
and click **Run**. Keep the global SaintsEditor override disabled.
See the [setup, checks and limitations](Docs/Development/OSS4-SaintsField.md).

## Development console

Press **F12** in Play mode or Windows Development. Try `game.info` and
`corridor.status`. See [OSS3 setup and acceptance checks](Docs/Development/OSS3-Console.md).
Build Windows players from **Tools → Sphere Corridor → Build**.

## Projectile pooling

In a development session, use `pool.status` before and after firing.
The player starts with 12 projectiles and retains up to 32 idle instances.
See [projectile pool checks](Docs/Development/OSS5-Projectile-Pool.md).

## Development guidelines

- Follow .editorconfig. Review Unity analyzer warnings in changed code.
  Validate object lifetimes with Unity equality and keep physics in FixedUpdate.
- Edit the Input Actions asset and regenerate its wrapper through Unity.
  Keep generated project files out of patches.
- Use role-based names and stable IDs. Update all affected references and
  regression tests together. Preserve GUIDs when moving assets.
- Verify changes with the actual catalog and both Test Runner suites.
  Document any checks that still need the Editor or a player build.

## Repository contents

The source-controlled Unity project consists primarily of:

- `Assets` — authored game assets and source code.
- `Packages` — the exact Unity package manifest and lock file.
- `ProjectSettings` — project-wide Unity configuration.

Generated directories such as `Library`, `Temp`, `Logs`, `UserSettings`, and
`Builds` must not be committed.
