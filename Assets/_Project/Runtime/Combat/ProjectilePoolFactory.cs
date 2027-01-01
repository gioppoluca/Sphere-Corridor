using SphereCorridor.Foundation;
using UnityEngine;
using UnityEngine.Pool;

namespace SphereCorridor.Combat
{
    /// <summary>One scene-owned pool for the projectile prefab used by the weapon.</summary>
    public sealed class ProjectilePoolFactory : MonoBehaviour, IProjectileFactory
    {
        private const string LogSubsystem = "Combat";

        [Header("Projectile")]
        [SaintsField.Required("Assign the projectile prefab.")]
        [SerializeField] private ProjectileInstance projectilePrefab;
        [SerializeField, Tooltip("Optional parent. Defaults to the factory transform.")]
        private Transform inactiveRoot;

        [Header("Pool capacity")]
        [SerializeField, Min(0)] private int prewarmCount = 12;
        [SaintsField.ValidateInput(nameof(CapacityError), order = -1)]
        [SerializeField, Min(1), Tooltip("Limits idle instances only. Shots in flight are never capped.")]
        private int maximumRetained = 32;

        private Presentation.VFX.PulseSparks sparks;
        internal void Spark(Vector3 point, Vector3 direction, in Pulse pulse)
        {
            sparks ??= new Presentation.VFX.PulseSparks(transform);
            sparks.Play(point, direction, pulse);
        }

        private Presentation.ImpactRings impacts;
        internal void Impact(Vector3 point, Material light, bool large)
        {
            impacts ??= new Presentation.ImpactRings(transform);
            impacts.Play(point, light, large);
        }

        private void LateUpdate() => impacts?.Tick();

        private ObjectPool<ProjectileInstance> pool;
        private System.Collections.Generic.Dictionary<ProjectileInstance, ProjectilePoolFactory> variants;

        internal void RecallAll()
        {
            sparks?.Clear();
            if (variants != null)
                foreach (var other in variants.Values) other.RecallAll();
            Transform root = inactiveRoot == null ? transform : inactiveRoot;
            foreach (var shot in root.GetComponentsInChildren<ProjectileInstance>())
            {
                if (shot.IsInFlightFor(this))
                {
                    shot.Recall();
                }
            }
        }

        // Optional telemetry for a pool firing across one boundary, in world space.
        internal Plane? EntryPlane { get; set; }
        internal int Entries { get; private set; }
        internal int Intercepted { get; private set; }

        internal bool RecordEntry(Vector3 position, bool contact)
        {
            if (!EntryPlane.HasValue) return false;
            if (EntryPlane.Value.GetSide(position)) Entries++;
            else if (contact) Intercepted++;
            else return false;
            return true;
        }

        public bool IsReady => pool != null;
        public int CountAll => pool?.CountAll ?? 0;
        public int CountActive => pool?.CountActive ?? 0;
        public int CountInactive => pool?.CountInactive ?? 0;
        public int Prewarmed { get; private set; }
        public int RetentionLimit { get; private set; }
        public int PeakActive { get; private set; }
        public int CreatedAfterPrewarm { get; private set; }

        private string CapacityError => prewarmCount < 0 || maximumRetained < 1 || prewarmCount > maximumRetained
            ? "Prewarm must be between zero and Maximum Retained. Retain at least one projectile."
            : string.Empty;

        /// <summary>Assign the prefab and capacity before the scene or fixture is activated.</summary>
        public void Configure(ProjectileInstance prefab, Transform poolRoot, int initialCount, int retainedLimit)
        {
            if (IsReady)
            {
                throw new System.InvalidOperationException("Configure the projectile pool before activation.");
            }

            projectilePrefab = prefab;
            inactiveRoot = poolRoot;
            prewarmCount = Mathf.Max(0, initialCount);
            maximumRetained = Mathf.Max(1, retainedLimit);
        }

        private void Awake()
        {
            if (projectilePrefab == null || CapacityError.Length != 0)
            {
                AppLog.Error(LogSubsystem, projectilePrefab == null
                    ? "Projectile prefab is missing from the pool." : CapacityError, this);
                return;
            }

            RetentionLimit = maximumRetained;
            pool = new ObjectPool<ProjectileInstance>(
                createFunc: CreateInstance,
                actionOnRelease: ResetInstance,
                actionOnDestroy: DestroyInstance,
                collectionCheck: true,
                defaultCapacity: prewarmCount,
                maxSize: RetentionLimit);

            // Capacity alone creates no GameObjects. Hold every lease until all are distinct.
            if (prewarmCount > 0)
            {
                var reserve = new ProjectileInstance[prewarmCount];
                for (int i = 0; i < reserve.Length; i++)
                {
                    reserve[i] = pool.Get();
                }
                foreach (ProjectileInstance projectile in reserve)
                {
                    pool.Release(projectile);
                }
            }

            Prewarmed = pool.CountInactive;
            CreatedAfterPrewarm = 0;
            AppLog.Info(LogSubsystem, $"Projectile pool prewarmed with {Prewarmed} instances.", this);
        }

        public bool TrySpawn(in ProjectileSpawnRequest request)
        {
            if (!IsReady || projectilePrefab == null || request.Weapon == null)
            {
                AppLog.Error(LogSubsystem, "Projectile pool or spawn request is incomplete.", this);
                return false;
            }

            // The scene prefab prewarms the common case. A different prefab selected in
            // the table owns an independent pool, never a mixture of returned instances.
            var prefab = request.Weapon.ProjectilePrefab;
            if (prefab == null) return false;
            if (prefab != projectilePrefab)
            {
                variants ??= new System.Collections.Generic.Dictionary<ProjectileInstance, ProjectilePoolFactory>();
                if (!variants.TryGetValue(prefab, out var other))
                {
                    var child = new GameObject("Projectiles " + prefab.name);
                    child.SetActive(false);
                    child.transform.SetParent(transform, false);
                    other = child.AddComponent<ProjectilePoolFactory>();
                    other.Configure(prefab, child.transform, 0, RetentionLimit);
                    child.SetActive(true);
                    variants.Add(prefab, other);
                }
                return other.TrySpawn(request);
            }

            ProjectileInstance projectile = pool.Get();
            PeakActive = Mathf.Max(PeakActive, pool.CountActive);
            projectile.Launch(request);
            return true;
        }

        /// <summary>Reject stale or foreign returns before they can corrupt the counts in a player.</summary>
        public void Release(ProjectileInstance projectile)
        {
            if (!IsReady || projectile == null || !projectile.IsInFlightFor(this))
            {
                AppLog.Warning(LogSubsystem, "Ignored a duplicate or foreign projectile return.", this);
                return;
            }

            pool.Release(projectile);
        }

        private ProjectileInstance CreateInstance()
        {
            var projectile = Instantiate(projectilePrefab, inactiveRoot == null ? transform : inactiveRoot);
            projectile.gameObject.SetActive(false);
            projectile.ConfigurePool(this);
            CreatedAfterPrewarm++;
            return projectile;
        }

        private void ResetInstance(ProjectileInstance projectile)
        {
            projectile.ResetForPool(inactiveRoot == null ? transform : inactiveRoot);
        }

        private static void DestroyInstance(ProjectileInstance projectile)
        {
            if (projectile != null)
            {
                Destroy(projectile.gameObject);
            }
        }

        private void OnDestroy()
        {
            // In-flight shots are scene children. Dispose only the inactive reserve.
            pool?.Dispose();
            pool = null;
        }
    }
}
