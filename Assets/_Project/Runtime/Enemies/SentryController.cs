using Stat = SphereCorridor.Corridor.Generation.ElementParameter;
using SphereCorridor.Corridor.Generation;
using SphereCorridor.Combat;
using SphereCorridor.Foundation;
using SphereCorridor.Corridor.Grid;
using UnityEngine;

namespace SphereCorridor.Enemies
{
    /// <summary>A single encounter owned by its segment, with no global target or projectile lookup.</summary>
    public abstract class SentryController : MonoBehaviour
    {
        private Health integrity;
        private Health player;
        private Camera view;
        private Rigidbody body;
        private Collider hitbox;
        private SentryCycle cycle;
        private SentryDisplay display;
        private ProjectilePoolFactory bolts;
        private Vector3 aim;
        private float entryX;
        private float muzzleOffset;
        private bool resolved;
        private bool retiring;
        private EnemyViewBounds visibility;
        private bool ready;
        private float manoeuvre;
        private float flank;
        private int blinkSide = 1;
        private TrackerBrain hunt;
        private TrackerNavigation navigation;
        private RamCharge ram;
        private SegmentSightings sightings;
        private float phasePause;
        private bool guardian;
        public bool SecondPhase { get; private set; }
        public bool ChangingPhase => phasePause > 0f;
        public int ChargesUsed => ram?.Used ?? 0;
        public int ChargeLimit => ram?.Limit ?? 0;
        public float RecoveryLeft => ram?.RecoveryLeft ?? 0f;
        protected float PatrolSpan => (Stats?[Stat.PatrolRadius] ?? Settings.PatrolRadius) *
            (SecondPhase ? Stats[Stat.PhaseRadius] : 1f);

        private SquadTactics squad;
        private SpecialistSignal signal;
        private SentryController partner;
        private float repairElapsed;
        public SquadRole Role => Settings.Role;
        public int RepairsLeft { get; private set; }
        public bool Linked => Active && partner != null && partner.Active;
        internal Health HullHealth => integrity;
        internal int LiveShots => bolts == null ? 0 : bolts.CountActive;

        internal void ShareSightings(SegmentSightings channel, SquadTactics team)
        {
            if (hunt == null || guardian) return;
            sightings = channel;
            squad = team;
            team.Register(this);
        }

        private const float TailGap = 3.2f;
        private float clearance, chaseSpeed, tailSpeed;
        private bool mobileHunter;
        private bool trailing;
        public bool Trailing => trailing;
        public bool UsingPath => navigation != null && navigation.AlongPath;
        public bool Ramming => ram != null && ram.Active;
        public bool Launched => ram != null && ram.Moving;
        public Vector3 RamEnd => Ramming ? ram.End : default;
        private Quaternion hullForward;
        public HuntPhase? Hunting => hunt?.Phase;
        public float MemoryRemaining => hunt?.Remaining ?? 0f;
        public float PursuitOffset => body == null ? 0f : body.position.x - Anchor.x;
        public PatrolStyle Style => Settings.Style;
        public bool Repositioning => Active && (manoeuvre > 0 || (mobileHunter &&
            !Locked && hunt.Phase != HuntPhase.Patrol && (hunt.Phase != HuntPhase.Return || Mathf.Abs(PursuitOffset) > .05f)));
        public int Rays => Gun?.Rays ?? 0;
        public string Cue
        {
            get
            {
                if (Repositioning && Style == PatrolStyle.Blink) return "TELETRASPORTO";
                if (!Active) return null;
                if (Settings.Specialist)
                {
                    if (Role == SquadRole.Scout && hunt.Phase == HuntPhase.Alert) return "ESPLORATORE  /  SCANSIONE";
                    if (!Linked) return null;
                    return Role switch
                    {
                        SquadRole.Scout => "ESPLORATORE  /  POSIZIONE SEGNALATA",
                        SquadRole.Support => "SUPPORTO  /  RIPARAZIONE",
                        _ => "COORDINATORE  /  TIRO ALTERNATO"
                    };
                }
                if (ChangingPhase) return "GUARDIANO  /  CAMBIO FASE";
                if (hunt?.Phase == HuntPhase.InspectReport) return "SEGNALE ALLEATO  /  VERIFICA";
                if (mobileHunter)
                {
                    if (RecoveryLeft > 0f) return "TRACKER  /  RECUPERO";
                    if (Ramming) return Launched ? "IMPATTO  /  SCHIVA" : "CARICA  /  CAMBIA CORSIA";
                    if (trailing && hunt.Phase == HuntPhase.Pursue) return "TRACKER DIETRO  /  ACCELERA";
                    if (Charging) return "TRACKER  /  TIRO  ·  SCHIVA";
                    return hunt.Phase switch
                    {
                        HuntPhase.Investigate => "TRACKER  /  RUMORE RILEVATO",
                        HuntPhase.Alert => "TRACKER  /  AVVISTAMENTO",
                        HuntPhase.Pursue => "TRACKER  /  INSEGUIMENTO",
                        HuntPhase.Search => "TRACKER  /  RICERCA",
                        HuntPhase.Return when Mathf.Abs(PursuitOffset) > .05f => "TRACKER  /  RIENTRO",
                        _ => null
                    };
                }
                if (Gun.Pattern == ShotPattern.Seeker && (Charging || bolts.CountActive > 0))
                    return "MISSILE A RICERCA  /  SPARA PER INTERCETTARE";
                if (Charging && Gun.Pattern == ShotPattern.Web) return "RETE  /  SCHIVA";
                if (Charging && Gun.Pattern == ShotPattern.Radial) return "LASER RADIALE  /  SALTA O CERCA UN VARCO";
                return null;
            }
        }
        private Progression.BonusRule drop;
        private string dropId;
        public WeaponDefinition Gun { get; private set; }
        public ElementStats Stats { get; private set; }
        public float Range => Stats?[Stat.Detection] ?? Settings.DetectionRange;
        public int VolleySize => Stats != null && Stats.Has(Stat.BurstSize)
            ? Stats.Integer(Stat.BurstSize) : Gun?.VolleySize ?? 0;

        protected SentryDefinition Settings { get; private set; }
        protected Transform Hull { get; private set; }
        protected Vector3 Anchor { get; private set; }
        public bool Investigating { get; private set; }
        public bool Active { get; private set; }
        public bool Charging => Active && cycle != null && cycle.Charging;
        public bool Locked => Active && cycle != null && cycle.Locked;
        public int PendingShots => Active && cycle != null ? cycle.PendingShots : 0;
        public int ShotsFired { get; private set; }

        public void Configure(SentryDefinition definition, Health health, Transform hull, float entry, float muzzle = .59f,
            WeaponDefinition weapon = null, Progression.BonusRule reward = null, string rewardId = null,
            ElementStats stats = null, SegmentBlueprintDefinition segment = null, Vector3 centre = default)
        {
            if (definition.FixedMount != (this is CorridorTurret))
                throw new System.ArgumentException("Sentry mount and controller must agree.", nameof(definition));
            Settings = definition;
            Stats = stats;
            guardian = stats != null && stats.Has(Stat.PhaseThreshold);
            mobileHunter = Style == PatrolStyle.Hunt;
            if (mobileHunter)
            {
                if (segment == null) throw new System.ArgumentNullException(nameof(segment));
                clearance = stats?[Stat.HuntReach] ?? definition.HuntReach;
                chaseSpeed = stats?[Stat.HuntSpeed] ?? definition.HuntSpeed;
                tailSpeed = stats?[Stat.TailSpeed] ?? definition.TailSpeed;
                if (definition.RamAttack)
                    ram = new RamCharge(stats?[Stat.RamWarning] ?? definition.RamWarning,
                        stats?[Stat.RamSpeed] ?? definition.RamSpeed,
                        stats?.Integer(Stat.RamAttempts) ?? definition.RamAttempts,
                        stats?[Stat.RamRecovery] ?? definition.RamRecovery);
            }
            if (definition.HuntGraph != null)
                hunt = new TrackerBrain(gameObject, definition, mobileHunter ? stats?[Stat.HuntAlert] ?? definition.HuntAlert : definition.Specialist ? definition.HuntAlert : 0f,
                    mobileHunter ? stats?[Stat.HuntMemory] ?? definition.HuntMemory : 0f);
            Gun = weapon ?? definition.Weapon;
            drop = reward;
            dropId = rewardId;
            integrity = health;
            entryX = entry;
            Hull = hull;
            visibility = new EnemyViewBounds(hull != null ? hull : transform);
            muzzleOffset = definition.FixedMount ? definition.BarrelLength : muzzle;
            Anchor = transform.position;
            hitbox = GetComponent<Collider>();
            hitbox.enabled = false;
            body = gameObject.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            if (mobileHunter) navigation = new TrackerNavigation(segment, centre, body, ((BoxCollider)hitbox).size);
            if (Settings.Specialist)
            {
                signal = new SpecialistSignal(transform, Settings.WarningMaterial);
                if (Role == SquadRole.Support)
                    RepairsLeft = stats?.Integer(Stat.RepairCharges) ?? Settings.RepairCharges;
            }
            else
            {
                float spacing = stats != null && stats.Has(Stat.BurstSpacing) ? stats[Stat.BurstSpacing] : Gun.BurstShotInterval;
                cycle = new SentryCycle(stats?[Stat.Warning] ?? Settings.WarningFor(Gun),
                    stats?[Stat.FireInterval] ?? Gun.FireInterval, VolleySize, spacing);
            }
            display = gameObject.AddComponent<SentryDisplay>();
            display.Configure(hull, Settings.WarningMaterial, Settings.FixedMount ||
                Style == PatrolStyle.Crawler, Gun != null && Gun.IsBeam);
            if (Rays > 1)
                display.ConfigureRadial(Settings.WarningMaterial, Gun.Rays, stats?[Stat.BeamRange] ?? Gun.BeamRange);
            if (ram != null) display.ConfigureRam(((BoxCollider)hitbox).size * .5f);
            if (Hull != null) hullForward = Hull.localRotation;
            integrity.Damaged += ShowDamage;
            integrity.Died += OnKilled;
        }

        public virtual void Bind(Health target, Camera gameplayCamera)
        {
            if (player != target || view != gameplayCamera) CancelAim();
            player = target;
            view = gameplayCamera;
        }

        internal void CancelAim()
        {
            if (!resolved && display != null)
            {
                hunt?.Reset();
                trailing = false;
                ram?.Cancel();
                if (mobileHunter && Hull != null) Hull.localRotation = hullForward;
                Investigating = false;
                manoeuvre = 0f;
                ready = false;
                display.HideDestination();
                ResetLink();
                cycle?.Step(0f, false);
                display.Aim(false, 0f, body.position, aim);
            }
        }

        private void OnDisable()
        {
            sightings?.Clear();
            navigation?.Release();
            if (hunt != null && display != null) CancelAim();
        }

        private void Activate()
        {
            if (Settings.Specialist)
            {
                hitbox.enabled = true;
                Active = true;
                return;
            }
            // Reserve bolts only once the player has cleared the safe entry strip.
            var root = new GameObject("Sentry Projectiles");
            root.SetActive(false);
            root.transform.SetParent(transform.parent, false);
            bolts = root.AddComponent<ProjectilePoolFactory>();
            int capacity = Mathf.Max(Gun.Rays, Mathf.Max(2, VolleySize));
            bolts.Configure(Gun.ProjectilePrefab, root.transform, capacity, capacity + 1);
            root.SetActive(true);
            hitbox.enabled = true;
            Active = true;
            AppLog.Development("Sentry", "Encounter active.", this);
        }

        protected void FixedUpdate()
        {
            if (retiring)
            {
                if (visibility.Outside(view)) Destroy(gameObject);
                return;
            }
            if (resolved || Settings == null) return;
            if (player == null || view == null || player.IsDead)
            {
                sightings?.Clear();
                if (Locked || ready || manoeuvre > 0f || hunt != null) CancelAim();
                return;
            }

            Vector3 target = player.transform.position;
            // Patrols remain physical on screen, even during braking and reversing.
            // Trackers stop hunting at the connector, but keep their mesh until it leaves the frame.
            if (mobileHunter ? target.x >= navigation.EndX :
                target.x >= Anchor.x + 1.5f && visibility.Outside(view))
            {
                Finish(false);
                return;
            }

            if (mobileHunter && player.HasSpawnProtection)
            {
                // Check both the spawn reservation and the actual moving unit.
                if (Anchor.x - target.x <= clearance + 3f || body.position.x - target.x <= 3f) Finish(false);
                else CancelAim();
                return;
            }

            ram?.Recover(Time.fixedDeltaTime);
            Investigating = Hear(out Vector3 sound);
            if (mobileHunter)
                Investigating &= navigation.IsCombat(target.x) && navigation.IsCombat(sound.x);
            if (!Active)
            {
                if (target.x < entryX && !Investigating)
                {
                    return;
                }
                Activate();
            }

            if (Settings.Specialist)
            {
                UpdateSpecialist(target, sound);
                return;
            }
            if (mobileHunter && !navigation.IsCombat(target.x))
            {
                if (Ramming) CancelAim();
                if (cycle.Locked) CancelAim();
                Investigating = false;
                if (target.x < navigation.StartX) { CancelAim(); return; }
            }
            if (Ramming)
            {
                DriveCharge();
                return;
            }

            if (guardian)
            {
                if (!SecondPhase && integrity.CurrentHealth <= integrity.MaximumHealth * Stats[Stat.PhaseThreshold])
                {
                    // Discard the previous aim and destination. The next attack needs a full warning.
                    CancelAim();
                    SecondPhase = true;
                    phasePause = Stats[Stat.PhasePause];
                }
                else phasePause = Mathf.Max(0f, phasePause - Time.fixedDeltaTime);
            }

            // A volley owns one world-space aim point. No tracking after the warning starts.
            bool locked = cycle.Locked;
            Vector3 point = locked ? aim : target;
            Vector3 axis = Settings.FixedMount
                ? Vector3.ProjectOnPlane(point - body.position, Vector3.up).normalized : Vector3.left;
            Vector3 origin = body.position + axis * muzzleOffset;
            float distance = body.position.x - target.x;
            bool ahead = distance >= (Stats?[Stat.MinimumShotDistance] ?? Settings.MinimumShotDistance);
            bool onscreen = (ahead || mobileHunter) && Visible();
            bool usable = !mobileHunter || navigation.IsCombat(target.x) && navigation.IsCombat(body.position.x);
            bool sees = (ahead || mobileHunter) && !player.HasSpawnProtection && target.x >= entryX &&
                (body.position - target).sqrMagnitude <= Range * Range && view.isActiveAndEnabled &&
                (onscreen || (mobileHunter && (distance < 0f || trailing))) &&
                ClearPath(ahead && !mobileHunter ? origin : body.position, target);
            bool canTarget = sees && ahead && usable && onscreen &&
                (!(Settings.FixedMount || Gun.IsBeam) || !locked || ClearPath(origin, point));
            bool turn = locked || squad == null || squad.CanStart(this, Time.fixedTime);
            canTarget &= turn;
            if (hunt != null)
            {
                bool home = !mobileHunter || (body.position - Anchor).sqrMagnitude < .0001f;
                Vector3 end = default;
                bool canRam = turn && ram != null && ram.Ready && !locked && usable && sees && onscreen &&
                    CanCommit(target, out end);
                Vector3 contact = default;
                bool reported = sightings != null && usable && !player.HasSpawnProtection &&
                    sightings.Read(this, Time.fixedTime, out contact);
                hunt.Step(Time.fixedDeltaTime, sees, target, Investigating, sound, home, canRam,
                    ChangingPhase || RecoveryLeft > 0f, reported, contact);
                Investigating = hunt.Phase == HuntPhase.Investigate || hunt.Phase == HuntPhase.InspectReport;
                if (Investigating) sound = hunt.Target;
                if (hunt.Phase == HuntPhase.Recover)
                {
                    if (guardian) body.MovePosition(Vector3.MoveTowards(body.position, Anchor,
                        Stats[Stat.PatrolRadius] * Time.fixedDeltaTime / Stats[Stat.PhasePause]));
                    else if (sees) Orient(target);
                    return;
                }
                if (sees && usable && (hunt.CanAim || hunt.Phase == HuntPhase.Charge))
                    sightings?.Confirm(this, target, Time.fixedTime);
                if (hunt.Phase == HuntPhase.Charge)
                {
                    trailing = end.x > body.position.x;
                    squad?.Fired(this);
                    ram.Begin(end);
                    Orient(end);
                    display.RamLane(0f, body.position, end);
                    return;
                }
                if (mobileHunter && sees) trailing = target.x > body.position.x;
                if (hunt.Phase == HuntPhase.Patrol) trailing = false;
                canTarget &= hunt.CanAim;
            }
            if (!locked && !cycle.CoolingDown && (Style == PatrolStyle.Blink || Style == PatrolStyle.Intercept))
            {
                if (!canTarget)
                {
                    if (manoeuvre > 0f || ready) CancelAim();
                }
                else if (!ready)
                {
                    // Move first, then acquire and telegraph from the final position.
                    Prepare(target);
                    return;
                }
            }
            bool fire = cycle.Step(Time.fixedDeltaTime, canTarget);
            if (!locked && cycle.Charging)
            {
                aim = target;
                Face(axis);
                if (mobileHunter) Orient(target);
            }

            display.Aim(cycle.Locked, cycle.Progress, origin, aim);
            if (fire)
            {
                ready = false;
                for (int i = 0; i < Gun.Rays; ++i)
                {
                    bool radial = Gun.Pattern == ShotPattern.Radial;
                    var direction = radial ? RayDirection(i, Gun.Rays) : (aim - origin).normalized;
                    if (bolts.TrySpawn(new ProjectileSpawnRequest(radial ? body.position : origin, direction,
                        gameObject, CombatFaction.Enemy, Gun, Stats, player.transform))) ShotsFired++;
                }
                squad?.Fired(this);
                display.Recoil();
            }
            else if (!cycle.Locked)
            {
                if (mobileHunter && hunt.Phase != HuntPhase.Patrol)
                    FollowTrail();
                else Patrol(body, Anchor, Investigating, sound);
            }
        }

        private void FollowTrail()
        {
            bool returning = hunt.Phase == HuntPhase.Return;
            Vector3 destination = returning ? Anchor : hunt.Target;
            // Keep a gap behind the sphere. A rear impact requires a separate telegraphed charge.
            if (trailing && !returning && !Investigating)
                destination.x = Mathf.Max(body.position.x, destination.x - TailGap);
            Orient(destination);
            if (ram != null && hunt.Phase == HuntPhase.Alert) return;
            if (!trailing && hunt.Phase == HuntPhase.Pursue && squad != null && !squad.CanStart(this, Time.fixedTime))
                return;
            navigation.Move(destination, player.transform,
                (trailing || returning ? tailSpeed : chaseSpeed) * Time.fixedDeltaTime);
        }

        private void ResetLink()
        {
            partner = null;
            repairElapsed = 0f;
            signal?.Show(null);
        }

        private void UpdateSpecialist(Vector3 target, Vector3 sound)
        {
            bool sees = !player.HasSpawnProtection && target.x >= entryX && target.x < body.position.x &&
                (body.position - target).sqrMagnitude <= Range * Range && Visible() && ClearPath(body.position, target);
            hunt.Step(Time.fixedDeltaTime, sees, target, Investigating, sound, true);
            Patrol(body, Anchor, Investigating, sound);
            var ally = squad?.Partner(this);
            if (ally == null || player.HasSpawnProtection || (Role == SquadRole.Scout && !hunt.CanAim))
            {
                ResetLink();
                return;
            }
            if (partner != ally) repairElapsed = 0f;
            partner = ally;
            if (Role == SquadRole.Scout)
                sightings.Confirm(this, hunt.Target, Time.fixedTime);
            else if (Role == SquadRole.Support)
            {
                if (RepairsLeft == 0) { ResetLink(); return; }
                repairElapsed += Time.fixedDeltaTime;
                if (repairElapsed >= (Stats?[Stat.RepairSeconds] ?? Settings.RepairSeconds))
                {
                    if (partner.HullHealth.Repair(1f)) --RepairsLeft;
                    ResetLink();
                    return;
                }
            }
            signal.Show(partner);
        }

        private void Orient(Vector3 point)
        {
            if (Hull == null) return;
            Vector3 heading = Vector3.ProjectOnPlane(point - body.position, Vector3.up);
            if (heading.sqrMagnitude > .001f)
                Hull.localRotation = Quaternion.FromToRotation(Vector3.left, heading.normalized) * hullForward;
        }

        private bool CanCommit(Vector3 target, out Vector3 end)
        {
            end = default;
            float dx = target.x - body.position.x;
            if (dx < 0f ? dx > -8.5f : dx < 2.5f) return false;
            // Lock a straight line. No homing, turning, teleporting or crossing connectors.
            float limit = dx < 0f ? navigation.CombatEntry + .85f : navigation.CombatExit - .85f;
            float run = Mathf.Min(Mathf.Abs(limit - body.position.x), 18f);
            if (run < Mathf.Abs(dx) || !navigation.EscapeAvailable(target)) return false;
            Vector3 delta = target - body.position;
            delta.y = 0f;
            // From behind, line up before committing. Clip the ray without redirecting it.
            if (dx > 0f && Mathf.Abs(delta.z) > .55f) return false;
            float scale = run / Mathf.Abs(dx);
            Vector3 clipped = navigation.Inside(body.position + delta * scale);
            if (Mathf.Abs(delta.z) > .001f)
                scale = Mathf.Min(scale, (clipped.z - body.position.z) / delta.z);
            if (scale < .999f) return false;
            end = body.position + delta * scale;
            return navigation.Clear(end - body.position, player.transform);
        }

        private void DriveCharge()
        {
            if (!ram.Moving && (!Visible() || !navigation.IsCombat(player.transform.position.x)))
            {
                CancelAim();
                return;
            }
            // Stop after passing the sphere. Running to the far wall would lose contact at cruise speed.
            // No steering toward the new player position during a committed run.
            float passed = (body.position.x - player.transform.position.x) * (trailing ? 1f : -1f);
            if ((body.position - ram.End).sqrMagnitude <= .0001f || (ram.Moving && passed >= TailGap))
            {
                EndRunUp();
                return;
            }
            var next = ram.Step(body.position, Time.fixedDeltaTime);
            if (trailing && !ram.Moving)
            {
                // Coast on the locked line during the warning, never close the safety gap.
                float room = player.transform.position.x - body.position.x - TailGap;
                if (room > 0f)
                    next = Vector3.MoveTowards(body.position, ram.End, Mathf.Min(room, tailSpeed * Time.fixedDeltaTime));
            }
            display.RamLane(ram.Progress, body.position, ram.End);
            if (navigation.Clear(next - body.position, player.transform)) body.MovePosition(next);
            else EndRunUp();
        }

        private void EndRunUp()
        {
            // A miss never calls Finish or awards a drop. Reacquire through the normal sensors.
            ram.Cancel();
            display.Aim(false, 0f, body.position, default);
            trailing = player.transform.position.x > body.position.x;
        }

        public static Vector3 RayDirection(int i, int count) =>
            Quaternion.AngleAxis(i * (360f / count), Vector3.up) * Vector3.left;

        private void Prepare(Vector3 target)
        {
            float radius = PatrolSpan;
            float pace = Stats?[Stat.PatrolSpeed] ?? Settings.PatrolSpeed;
            bool blink = Style == PatrolStyle.Blink;
            if (manoeuvre == 0f)
            {
                flank = blink ? radius * blinkSide :
                    Mathf.Clamp(target.z - Anchor.z, -radius, radius);
                if (!blink && Mathf.Abs(flank - (body.position.z - Anchor.z)) < radius * .35f)
                    flank = (target.z >= Anchor.z ? 1f : -1f) * radius;
            }
            manoeuvre += Time.fixedDeltaTime;
            Vector3 destination = Anchor + Vector3.forward * flank;
            if (blink)
            {
                display.Destination(destination);
                if (manoeuvre < Settings.BlinkWarning) return;
                display.HideDestination();
                // Do not blink onto the player, even while the vehicle accelerates.
                if (body.position.x - target.x < 2.2f) { CancelAim(); return; }
                body.position = destination;
                blinkSide = -blinkSide;
            }
            else
            {
                float step = pace * Mathf.Clamp01(manoeuvre / .12f) * Time.fixedDeltaTime;
                body.MovePosition(Vector3.MoveTowards(body.position, destination, step));
                if (manoeuvre < .32f && (body.position - destination).sqrMagnitude > step * step) return;
            }
            manoeuvre = 0f;
            ready = true;
        }

        protected virtual bool Hear(out Vector3 sound)
        {
            sound = default;
            return false;
        }

        protected virtual void Patrol(Rigidbody source, Vector3 home, bool alerted, Vector3 sound) { }
        protected virtual void Face(Vector3 direction) { }

        private bool Visible()
        {
            if (!view.isActiveAndEnabled)
            {
                return false;
            }

            Vector3 point = view.WorldToViewportPoint(body.position);
            if (point.z <= 0f || point.x <= 0.04f || point.x >= 0.96f || point.y <= 0.06f || point.y >= 0.94f)
            {
                return false;
            }

            return !Physics.Linecast(view.transform.position, body.position, out RaycastHit hit,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || hit.collider == hitbox;
        }

        private bool ClearPath(Vector3 origin, Vector3 target)
        {
            return !Physics.Linecast(origin, target, out RaycastHit hit, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore) || hit.collider.GetComponentInParent<Health>() == player;
        }

        protected void OnCollisionEnter(Collision collision)
        {
            if (!Active || resolved || player == null || player.IsDead || (mobileHunter && (player.HasSpawnProtection ||
                !navigation.IsCombat(player.transform.position.x) || !navigation.IsCombat(body.position.x))) ||
                collision.rigidbody == null ||
                collision.rigidbody.gameObject != player.gameObject)
            {
                return;
            }

            // Ramming consumes this sentry, even if a recent bolt is still granting immunity.
            hitbox.enabled = false;
            player.ApplyDamage(new DamagePacket(Stats?[Stat.ContactDamage] ?? Settings.ContactDamage, gameObject, CombatFaction.Enemy,
                body.position, Vector3.left, Settings.ImpactType, Settings.ContactExtras));
            integrity.ForceDeath(player.gameObject, CombatFaction.Player, Settings.ImpactType);
        }

        private void ShowDamage(DamageResult damage)
        {
            if (damage.HealthDamage > 0f)
            {
                display.Recoil();
            }
        }

        private void OnKilled(DamagePacket damage)
        {
            if (resolved) return;
            if (drop != null && player != null && player.TryGetComponent<RunBonuses>(out var state))
                state.Release(dropId, drop, transform.parent, body.position);
            Finish(true);
        }

        private void Finish(bool destroyed)
        {
            if (!destroyed) CancelAim();
            resolved = true;
            ResetLink();
            ram?.Cancel();
            navigation?.Release();
            Investigating = false;
            Active = false;
            hitbox.enabled = false;
            if (bolts != null)
            {
                bolts.gameObject.SetActive(false);
                Destroy(bolts.gameObject);
            }
            AppLog.Info("Sentry", $"Encounter ended. Destroyed={destroyed}, shots={ShotsFired}.", this);
            if (!destroyed)
            {
                retiring = true;
                return;
            }
            display.Collapse();
            Destroy(gameObject, 0.2f);
        }
    }
}
