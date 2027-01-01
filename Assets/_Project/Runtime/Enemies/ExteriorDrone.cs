using SphereCorridor.Combat;
using SphereCorridor.Corridor.Generation;
using SphereCorridor.Corridor.Grid;
using UnityEngine;
using Stat = SphereCorridor.Corridor.Generation.ElementParameter;

namespace SphereCorridor.Enemies
{
    /// <summary>A moving emitter outside one reserved aperture. All bullets start outside the hull.</summary>
    public sealed class ExteriorDrone : MonoBehaviour
    {
        public int Side { get; private set; }
        public float Slope { get; private set; }
        public int Shots { get; private set; }
        public FiringStation Station { get; private set; }
        public bool Destroyed => shell != null && shell.IsDead;
        public float Integrity => shell == null ? 0f : shell.CurrentHealth;
        public float Range => rule.Stats[Stat.Detection];
        public bool IsFlyby => flyby != null;
        public float LaunchX => transform.TransformPoint(Vector3.left * window).x;
        public float WarningLeft => IsFlyby ? 0f : cycle.WarningLeft;
        public StrafePhase Phase => finished ? StrafePhase.Departed : flyby?.Phase ?? cycle.Phase;
        public int Pass => IsFlyby ? (Phase == StrafePhase.Waiting ? 0 : 1) : cycle.Pass;
        public int Entered => pool == null ? 0 : pool.Entries;
        public int Intercepted => pool == null ? 0 : pool.Intercepted;
        public int ActiveShots => pool == null ? 0 : pool.CountActive;
        public bool Alert => !IsFlyby && (Phase == StrafePhase.Warning || Phase == StrafePhase.Firing);
        public Vector3 Direction => transform.TransformDirection(axis);
        public Vector3 Muzzle => transform.TransformPoint(LocalMuzzle);
        private Vector3 LocalMuzzle => new Vector3((flyby?.Offset ?? cycle.Offset) - Slope * centreDistance, .6f,
            Side * ExteriorDroneDefinition.MuzzleDistance);

        private StrafeCycle cycle;
        private FlybyPass flyby;
        private float window;
        private EnemyViewBounds visibility;
        private Health player;
        private Camera view;
        private Health shell;
        private HazardRule rule;
        private Transform insect;
        private Vector3 axis;
        private float centreDistance;
        private ProjectilePoolFactory pool;
        private LineRenderer cue;
        private bool finished;
        private float departure;
        private float approachOffset;
        private float standbyTime;

        internal void Configure(BoundaryOpening opening, HazardRule encounter, int column, float thickness,
            StationKind kind, float flybySpeed, float cellSize, float length)
        {
            Side = opening.Side;
            rule = encounter;
            window = (column + .5f) * cellSize;
            if (flybySpeed > 0f)
                flyby = new FlybyPass(window, length, flybySpeed, rule.Stats[Stat.BurstSpacing]);
            else
                cycle = new StrafeCycle(rule.Stats, kind == StationKind.None ? 0f : rule.Exterior.Stations.ApproachWarning);
            Slope = IsFlyby || (column & 1) == 0 ? 0 : rule.Exterior.Slope;
            centreDistance = ExteriorDroneDefinition.MuzzleDistance - BoundaryGeometry.CoverSetback - thickness * .5f;
            axis = new Vector3(Slope, 0, -Side).normalized;
            var model = IsFlyby ? rule.Exterior.FlybyModel : rule.Exterior.Model;
            insect = Instantiate(model, transform, false).transform;
            visibility = new EnemyViewBounds(insect);
            // The FBX uses the same local -X barrel axis as the enclosed turrets.
            insect.localRotation = Quaternion.FromToRotation(Vector3.left, axis) * insect.localRotation;
            insect.localPosition = LocalMuzzle - axis * ExteriorDroneDefinition.Nose;
            shell = insect.gameObject.AddComponent<Health>();
            shell.Configure(rule.Exterior.Health, maximum: rule.Stats[Stat.Integrity]);
            insect.gameObject.AddComponent<SphereCollider>().radius = .31f;

            if (IsFlyby)
            {
                insect.gameObject.SetActive(false);
                return;
            }
            if (kind != StationKind.None)
            {
                Station = gameObject.AddComponent<FiringStation>();
                Station.Configure(opening, this, rule.Exterior.Stations, kind);
            }

            cue = gameObject.AddComponent<LineRenderer>();
            cue.useWorldSpace = false;
            cue.sharedMaterial = rule.Exterior.Signal;
            cue.positionCount = 5;
            cue.enabled = false;
            cue.startWidth = .09f;
            cue.endWidth = .09f;
            var edge = new Vector3(Slope * (.3f + thickness * .5f), .045f, -Side * .26f);
            var tip = edge + axis * 2.4f;
            var left = Vector3.Cross(Vector3.up, axis) * .44f;
            cue.SetPositions(new[] { edge, tip, tip - axis * .72f + left, tip, tip - axis * .72f - left });
        }

        internal void Bind(Health target, Camera camera)
        {
            player = target;
            view = camera;
            if (Station != null) Station.Bind(target);
        }

        private bool WarningVisible()
        {
            if (view == null || !view.isActiveAndEnabled) return false;
            Vector3 p = view.WorldToViewportPoint(transform.position + transform.forward * (-Side * 1.5f));
            return p.z > 0 && p.x >= .03f && p.x <= .97f && p.y >= .04f && p.y <= .96f;
        }

        private void PreparePool()
        {
            var root = new GameObject("Exterior plasma");
            root.SetActive(false);
            root.transform.SetParent(transform, false);
            pool = root.AddComponent<ProjectilePoolFactory>();
            int count = IsFlyby
                ? Mathf.CeilToInt(rule.Stats[Stat.ShotLifetime] / rule.Stats[Stat.BurstSpacing]) + 2
                : rule.Stats.Integer(Stat.BurstSize);
            pool.Configure(rule.Weapon.ProjectilePrefab, root.transform, count, count);
            pool.EntryPlane = new Plane(-Side * transform.forward, transform.position);
            root.SetActive(true);
        }

        private void FixedUpdate()
        {
            if (player == null || finished || rule == null) return;
            if (shell.IsDead)
            {
                if (Station != null) Station.Cycle.Missed(true);
                insect.gameObject.SetActive(false);
                if (cue != null) cue.enabled = false;
                finished = true;
                return;
            }
            float x = transform.InverseTransformPoint(player.transform.position).x;
            if (IsFlyby)
            {
                // Never restart the run on reverse, respawn or camera changes. Projectiles
                // use their normal swept collision, including shots aimed at solid panels.
                if (Phase == StrafePhase.Departed && (view == null || !view.isActiveAndEnabled)) return;
                bool due = flyby.Step(Time.fixedDeltaTime, !player.IsDead && x >= -window);
                if (Phase == StrafePhase.Waiting) return;
                insect.localPosition = LocalMuzzle - axis * ExteriorDroneDefinition.Nose;
                if (pool == null)
                {
                    insect.gameObject.SetActive(true);
                    PreparePool();
                }
                if (Phase == StrafePhase.Departed)
                {
                    if (visibility.Outside(view))
                    {
                        insect.gameObject.SetActive(false);
                        finished = true;
                    }
                    return;
                }
                if (due) Shoot();
                return;
            }
            if (x > 2f + Slope * 12f)
            {
                if (Station != null) Station.Cycle.Missed(false);
                finished = true;
                cue.enabled = false;
                return;
            }
            // The local guard sweeps back and forth while waiting, then lines up with
            // the start of the first attack. The station still gets the entire warning.
            if (Phase == StrafePhase.Waiting && x < -Range)
            {
                standbyTime += Time.fixedDeltaTime;
                float fade = Mathf.Clamp01((-Range - x) / 5f);
                approachOffset = fade * (1.45f + 1.45f * Mathf.Sin(standbyTime * 1.65f));
                return;
            }
            approachOffset = 0f;
            if (player.IsDead || player.HasSpawnProtection || !WarningVisible())
            {
                if (Phase != StrafePhase.Waiting)
                {
                    if (pool != null) pool.RecallAll();
                    cycle = new StrafeCycle(rule.Stats, Station == null ? 0f : rule.Exterior.Stations.ApproachWarning);
                    cue.enabled = false;
                }
                return;
            }

            bool fire = cycle.Step(Time.fixedDeltaTime, x >= -Range);
            if (Phase == StrafePhase.Waiting) return;
            if (Phase == StrafePhase.Departed)
            {
                if (Station != null) Station.Cycle.Missed(false);
                finished = true;
            }
            cue.enabled = Alert;
            if (pool == null) PreparePool();
            insect.localPosition = LocalMuzzle - axis * ExteriorDroneDefinition.Nose;
            if (fire && pool.CountActive < rule.Stats.Integer(Stat.BurstSize)) Shoot();
        }

        private void Shoot()
        {
            if (pool.TrySpawn(new ProjectileSpawnRequest(Muzzle, Direction, insect.gameObject,
                    CombatFaction.Enemy, rule.Weapon, rule.Stats)))
                Shots++;
        }

        private void Update()
        {
            if (insect == null || !insect.gameObject.activeSelf || cycle == null) return;
            if (finished)
            {
                departure = Mathf.Min(6f, departure + Time.deltaTime);
                if (visibility.Outside(view)) { insect.gameObject.SetActive(false); return; }
            }
            // The muzzle and the model share the exact trajectory while shooting.
            float lift = Phase == StrafePhase.Firing ? 0f : .07f * Mathf.Sin(Time.time * 7f);
            insect.localPosition = LocalMuzzle - axis * ExteriorDroneDefinition.Nose +
                new Vector3(approachOffset, lift + departure * 2f, Side * 8f * departure * departure);
            if (cue.enabled)
            {
                float duration = rule.Stats[Stat.Warning];
                if (Station != null && Pass == 1) duration += rule.Exterior.Stations.ApproachWarning;
                cue.widthMultiplier = Phase == StrafePhase.Warning
                    ? 1f + (1f - Mathf.Clamp01(WarningLeft / duration)) * 1.6f : 1f;
            }
        }
    }
}
