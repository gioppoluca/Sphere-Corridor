using SphereCorridor.Foundation;
using SphereCorridor.Progression;
using SphereCorridor.Movement;
using UnityEngine;

namespace SphereCorridor.Combat
{
    /// <summary>
    /// Converts logical fire intent into single, burst, or automatic cadence. It knows
    /// only the factory contract and therefore remains independent from pooling details.
    /// </summary>
    public sealed class PlayerWeaponController : MonoBehaviour
    {
        private const string LogSubsystem = "Combat";

        [Header("Weapon and input")]
        [SaintsField.Required("Assign the weapon definition.")]
        [SerializeField] private WeaponDefinition definition;
        [SaintsField.Required("Assign the player input reader.")]
        [SerializeField] private PlayerInputReader input;

        [Header("Projectile spawning")]
        [SaintsField.Required("Assign the projectile origin.")]
        [SerializeField] private Transform muzzle;
        [SaintsField.Required("Assign a projectile factory.")]
#if UNITY_EDITOR
        [SaintsField.ValidateInput(nameof(FactoryValidationMessage), order = -1)]
#endif
        [SerializeField] private MonoBehaviour projectileFactory;

        [Header("Ownership")]
        [SerializeField] private CombatFaction faction = CombatFaction.Player;

        private PlayerMovementMotor motor;
        private IProjectileFactory factory;
        [Header("Equipment ring")]
        [SerializeField] private RingArsenal arsenal;
        [SerializeField] private Transform[] mounts;
        private readonly RingWeapon[] installed = new RingWeapon[RingArsenal.Count];
        private readonly RingTrigger[] triggers = new RingTrigger[RingArsenal.Count];
        private readonly MissileAcquisition targeting = new MissileAcquisition();
        private bool configurationValid;
        public bool HasArsenal { get; private set; }
        public RingArsenal Arsenal => arsenal;
        public Transform Socket(int slot) => mounts[slot];
        public RingWeapon Equipped(int slot) => installed[slot];
        public int AuxiliaryShots { get; private set; }
        public event System.Action<int, RingWeapon> ModuleChanged;
        public event System.Action<int> Emitted;

        public void CancelBurst()
        {
            System.Array.Clear(triggers, 0, triggers.Length);
        }

        public void BindRing(RingArsenal profile, Transform[] sockets)
        {
            arsenal = profile;
            mounts = sockets;
        }

        public bool Equip(int slot, RingWeapon kind)
        {
            if (!HasArsenal || slot < 0 || slot >= installed.Length ||
                (kind == RingWeapon.Empty ? slot == 0 : arsenal.Gun(kind) == null)) return false;
            if (installed[slot] == kind) return true;
            installed[slot] = kind;
            triggers[slot].Cancel();
            ModuleChanged?.Invoke(slot, kind);
            return true;
        }

        public void ApplyPreset(bool demo)
        {
            if (!HasArsenal) return;
            var preset = arsenal.Preset(demo);
            for (int i = 0; i < installed.Length; i++) Equip(i, preset.At((RingSocket)i));
        }

        public int ShotsFired { get; private set; }

#if UNITY_EDITOR || DEBUG
        private Pulse preview;
        private bool FrontPlasma => HasArsenal && ActiveWeapon == arsenal.Gun(RingWeapon.Plasma);
        public string PreviewStatus => !preview.Active ? "VFX off" :
            $"VFX {preview.Kind} P{preview.Power} | {preview.Speed:0.#} m/s | " +
            (FrontPlasma ? "front plasma" : "waiting for front plasma");

        public string PreviewShot(PulseKind kind, int power, int speed = 0)
        {
            if (kind == PulseKind.None)
            {
                preview = default;
            }
            else
            {
                if (!HasArsenal || arsenal.Pulses == null) return "Check RingArsenal and PulseLibrary.";
                if (!arsenal.Pulses.TryResolve(kind, power, speed, out var next))
                    return "Check power 1-3, speed 8-80 or 0, and preset. Setting unchanged.";
                preview = next;
            }
            return PreviewStatus;
        }

        public string PreviewSpeed(int speed) => preview.Active
            ? PreviewShot(preview.Kind, preview.Power, speed) : "Select vfx.shot sonic 1 or vfx.shot bolt 1 first.";

        // Transient per-weapon state. A new run always starts with the normal weapon.
        public int DebugSpreadDegrees { get; private set; }
        public int DebugSideShots { get; private set; }

        public void SetDebugSpread(int degrees)
        {
            DebugSpreadDegrees = Mathf.Clamp(degrees, 0, 89);
        }

#endif

        private BonusInventory inventory;
        internal void BindInventory(BonusInventory value) => inventory = value;
        public WeaponDefinition ActiveWeapon => inventory?.Get(BonusKind.Laser) > 0
            ? inventory.Catalog.LaserWeapon : HasArsenal ? arsenal.Gun(installed[0]) : definition;

        private void FireSideShot(in ProjectileSpawnRequest centre, int degrees, int slot)
        {
            Vector3 direction = Quaternion.AngleAxis(degrees, Vector3.up) * centre.Direction;
            Vector3 origin = HasArsenal && mounts[slot].gameObject.activeInHierarchy
                ? mounts[slot].position : centre.Position;
            if (Emit(slot, centre.Weapon, origin, direction))
            {
#if UNITY_EDITOR || DEBUG
                DebugSideShots++;
#endif
            }
        }

        public WeaponDefinition Definition => definition;
        public IProjectileFactory Factory => factory;

        /// <summary>Assigns generated scene dependencies through stable contracts.</summary>
        public void Configure(
            WeaponDefinition weaponDefinition,
            PlayerInputReader inputReader,
            Transform firingTransform,
            MonoBehaviour factoryComponent,
            CombatFaction owningFaction)
        {
            definition = weaponDefinition;
            input = inputReader;
            muzzle = firingTransform;
            projectileFactory = factoryComponent;
            faction = owningFaction;
        }

        /// <summary>Validates once and resolves the serialized factory component to its interface.</summary>
        private void Awake()
        {
            motor = GetComponent<PlayerMovementMotor>();
            factory = projectileFactory as IProjectileFactory;
            string reason = string.Empty;
            configurationValid = definition != null && input != null && muzzle != null && factory != null &&
                                 definition.IsValid(out reason);
            if (!configurationValid)
            {
                string detail = definition == null ? "Weapon definition is missing." : reason;
                AppLog.Error(LogSubsystem, $"Weapon configuration is invalid: {detail}", this);
                enabled = false;
                return;
            }

            if (arsenal != null)
            {
                HasArsenal = arsenal.IsValid() && mounts != null && mounts.Length == RingArsenal.Count &&
                    System.Array.TrueForAll(mounts, socket => socket != null);
                if (!HasArsenal) AppLog.Error(LogSubsystem, "Incomplete equipment ring. Check the eight mounts.", this);
                else ApplyPreset(false);
            }
            AppLog.Info(LogSubsystem, $"Weapon '{definition.StableId}' initialized in {definition.FireMode} mode.", this);
        }

        /// <summary>Evaluates input edges and held state without allocating per frame.</summary>
        private void Update()
        {
            if (!configurationValid || Time.timeScale <= 0f)
            {
                return;
            }

            bool pressed = input.ConsumeFirePressed();
            var port = motor == null ? null : motor.Station;
            if (port != null && port.Cycle.Attached)
            {
                for (int i = 0; i < triggers.Length; i++) triggers[i].Cancel();
                if (input.FireHeld && port.Shoot(factory, gameObject, faction, false)) ShotsFired++;
                return;
            }
            if (port != null && input.FireHeld && inventory?.Get(BonusKind.Broadside) > 0 &&
                port.Shoot(factory, gameObject, faction, true))
                inventory.Spend(BonusKind.Broadside, 1);
            FireRing(pressed, input.FireHeld);
        }

        private void FireRing(bool pressed, bool held)
        {
            for (int i = 0; i < (HasArsenal ? installed.Length : 1); ++i)
            {
                var gun = i == 0 ? ActiveWeapon : arsenal.Gun(installed[i]);
                if (gun == null || (i != 0 && !mounts[i].gameObject.activeInHierarchy)) continue;
                if (!triggers[i].Ready(gun, Time.time, pressed, held)) continue;
                bool fired = i == 0 ? FireOneShot() : Emit(i, gun, mounts[i].position, Aim(mounts[i]));
                if (!fired) { triggers[i].Cancel(); continue; }
                triggers[i].Fired(gun, Time.time);
                if (i != 0) AuxiliaryShots++;
            }
        }

        internal Corridor.CorridorSegmentStreamer ActiveCorridor { get; set; }

        private Vector3 Aim(Transform source)
        {
            Vector3 axis = source.forward;
            if (ActiveCorridor?.Route?.Bend is Corridor.Generation.RoadShape bend)
            {
                float at = source.position.x - ActiveCorridor.BendStart;
                if (at >= 0 && at < bend.ProjectedLength)
                {
                    var forward = new Vector3(1f, 0f, bend.Sample(at).LateralSlope).normalized;
                    axis = Quaternion.FromToRotation(Vector3.right, forward) * axis;
                }
            }
            return axis;
        }

        private ProjectileSpawnRequest Request(WeaponDefinition gun, Vector3 origin, Vector3 direction, Pulse pulse = default)
        {
            var target = gun.Pattern == ShotPattern.Seeker
                ? targeting.Select(transform, origin, direction, gun) : null;
            return new ProjectileSpawnRequest(origin, direction, gameObject, faction, gun, target: target, pulse: pulse);
        }

        private bool Emit(int slot, WeaponDefinition gun, Vector3 origin, Vector3 direction)
        {
            if (!factory.TrySpawn(Request(gun, origin, direction))) return false;
            Emitted?.Invoke(slot);
            return true;
        }

        private bool FireOneShot()
        {
            var gun = ActiveWeapon;
            bool laser = inventory?.Get(BonusKind.Laser) > 0;
            bool spread = inventory?.Get(BonusKind.Spread) > 0;
            Pulse pulse = default;
#if UNITY_EDITOR || DEBUG
            if (preview.Active && FrontPlasma) pulse = preview;
#endif
            var request = Request(gun, muzzle.position, Aim(muzzle), pulse);
            if (!factory.TrySpawn(request))
            {
                AppLog.Warning(LogSubsystem, "Projectile factory rejected a shot.", this);
                return false;
            }

            ShotsFired++;
            Emitted?.Invoke(0);
            int angle = spread ? inventory.Catalog.SpreadDegrees : 0;
#if UNITY_EDITOR || DEBUG
            if (angle == 0) angle = DebugSpreadDegrees;
#endif
            if (angle > 0)
            {
                FireSideShot(request, angle, (int)RingSocket.FrontStarboard);
                FireSideShot(request, -angle, (int)RingSocket.FrontPort);
            }
            if (laser) inventory.Spend(BonusKind.Laser, 1);
            if (spread) inventory.Spend(BonusKind.Spread, 1);
            AppLog.Development(LogSubsystem, $"Fired {gun.StableId} shot #{ShotsFired}.", this);
            return true;
        }

#if UNITY_EDITOR
        private string FactoryValidationMessage =>
            projectileFactory == null || projectileFactory is IProjectileFactory
                ? string.Empty
                : "The assigned component must implement IProjectileFactory.";
#endif
    }
}
