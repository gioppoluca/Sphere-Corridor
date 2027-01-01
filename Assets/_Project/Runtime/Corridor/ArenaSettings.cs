using Stat = SphereCorridor.Corridor.Generation.ElementParameter;
using SphereCorridor.Corridor.Generation;
using SphereCorridor.Combat;
using SphereCorridor.Corridor.Grid;
using SphereCorridor.Enemies;
using UnityEngine;

namespace SphereCorridor.Corridor
{
    public sealed class GuardianPlan
    {
        public SegmentPlaceableDefinition Hull { get; }
        public SentryDefinition Patrol { get; }
        public ElementStats Stats { get; }
        public Progression.BonusRule Reward { get; }

        internal GuardianPlan(ArenaSettings settings, LevelBudgetPlan plan, bool final)
        {
            Hull = settings.HullAt(final, plan.Level);
            Patrol = settings.PatrolAt(final, plan.Level);
            Stats = settings.Resolve(final, plan.Level);
            var rng = plan.Stream(final ? 0x52000001 : 0x52000000);
            if (rng.Next(100) < Stats.Integer(Stat.DropPercent))
                Reward = plan.Rewards.Choose(ref rng);
        }
    }

    /// <summary>Read-only encounter tuning carried by the run definition, outside the ordinary hazard budget.</summary>
    [System.Serializable]
    public sealed class ArenaSettings
    {
        [SerializeField] private SegmentPlaceableDefinition hull;
        [SerializeField] private SentryDefinition patrol;
        [SerializeField] private HealthDefinition midHealth;
        [SerializeField] private HealthDefinition finalHealth;
        [SerializeField, Min(0)] private int midRisk = 6;
        [SerializeField, Min(0)] private int finalRisk = 10;
        [SerializeField, Range(1f, 11f)] private float movementSpeed = 8f;
        [SerializeField, Range(1f, 2f)] private float modelScale = 1.65f;

        [SerializeField, Range(.1f, .9f)] private float phaseThreshold = .5f;
        [SerializeField, Range(.5f, 3f)] private float phasePause = 1f;
        [SerializeField, Range(.4f, 1f)] private float phaseRadius = .65f;

        [SerializeField] private LevelModifier[] midModifiers = System.Array.Empty<LevelModifier>();
        [SerializeField] private LevelModifier[] finalModifiers = System.Array.Empty<LevelModifier>();

        [System.Serializable]
        public sealed class Challenger
        {
            public SegmentPlaceableDefinition model;
            public SentryDefinition tactics;
        }

        [SerializeField, Min(1)] private int rotationFromLevel = 15;
        [SerializeField, Min(1)] private int rotationStep = 5;
        [SerializeField] private Challenger[] challengers = System.Array.Empty<Challenger>();

        // The last slot in each rotation belongs to the original guardian.
        private Challenger Select(bool final, int level)
        {
            if (challengers == null || challengers.Length == 0 || level < rotationFromLevel) return null;
            if (rotationStep <= 0 || rotationFromLevel < 1)
                throw new System.InvalidOperationException("Rotazione guardiani non valida.");
            int index = ((level - rotationFromLevel) / rotationStep + (final ? 0 : 1)) % (challengers.Length + 1);
            if (index == challengers.Length) return null;
            var option = challengers[index];
            if (option?.model == null || option.tactics == null || option.model.Sentry == null ||
                option.tactics.FixedMount || option.model.Sentry.Style != option.tactics.Style ||
                option.model.VisualModel == null || option.model.LocalScale.x * modelScale > 4f)
                throw new System.InvalidOperationException("Guardiano non valido in posizione " + index);
            return option;
        }

        public SegmentPlaceableDefinition HullAt(bool final, int level) => Select(final, level)?.model ?? hull;
        public SentryDefinition PatrolAt(bool final, int level) => Select(final, level)?.tactics ?? patrol;

        public ElementStats Resolve(bool final, int level, bool pureBase = false)
        {
            var patrol = PatrolAt(final, level);
            var hull = HullAt(final, level);
            if (patrol == null || !patrol.IsValid || patrol.Specialist || patrol.HuntGraph == null || hull == null || Guardian(final) == null)
                throw new System.InvalidOperationException("Configurazione guardiano incompleta o incompatibile.");
            var stats = ElementStats.ForGuardian(final ? "final_guardian" : "mid_guardian",
                level, patrol, Guardian(final), final ? finalRisk : midRisk,
                pureBase ? null : final ? finalModifiers : midModifiers, phaseThreshold, phasePause, phaseRadius);
            if (stats[Stat.Detection] < 35 || stats[Stat.MinimumShotDistance] > 5 ||
                (patrol.Weapon.IsBeam ? stats[Stat.BeamRange] : stats[Stat.ShotSpeed] * stats[Stat.ShotLifetime]) < 35 ||
                stats[Stat.PatrolRadius] + hull.LocalScale.z * modelScale * .5f >= 6 ||
                stats[Stat.PatrolRadius] > 4f)
                throw new System.InvalidOperationException($"{stats.Id} · L{level} · Parametri incompatibili con l’arena.");
            return stats;
        }

        public SegmentPlaceableDefinition Hull => hull;
        public SentryDefinition Patrol => patrol;
        public float MovementSpeed => movementSpeed;
        public float ModelScale => modelScale;
        public long ExtraRisk(Generation.LevelBudgetPlan plan)
        {
            long Cost(bool final) => (long)Resolve(final, plan.Level).Integer(Stat.BaseRisk) +
                PatrolAt(final, plan.Level).Weapon.RiskBonus;
            return (plan.MidBossAfter > 0 ? Cost(false) : 0L) + (plan.FinalBoss ? Cost(true) : 0L);
        }

        public HealthDefinition Guardian(bool final) => final ? finalHealth : midHealth;

        internal void WriteCampaignSettings(System.IO.BinaryWriter w)
        {
            w.Write(phaseThreshold); w.Write(phasePause); w.Write(phaseRadius);
            w.Write(rotationFromLevel); w.Write(rotationStep); w.Write(challengers?.Length ?? 0);
            if (challengers != null)
                foreach (var option in challengers)
                {
                    if (option?.model == null || option.tactics == null || !option.tactics.IsValid)
                        throw new System.InvalidOperationException("Incompleta la tabella dei guardiani.");
                    w.Write(option.model.StableId);
                    w.Write(option.model.LocalScale.x); w.Write(option.model.LocalScale.y); w.Write(option.model.LocalScale.z);
                    var ai = option.tactics;
                    w.Write((int)ai.Style); w.Write(ai.BlinkWarning); w.Write(ai.PatrolSpeed); w.Write(ai.PatrolRadius);
                    w.Write(ai.DetectionRange); w.Write(ai.MinimumShotDistance);
                    LevelFingerprint.Weapon(w, ai.Weapon);
                }
            LevelModifier.Write(w, midModifiers);
            LevelModifier.Write(w, finalModifiers);
            w.Write(midRisk); w.Write(finalRisk); w.Write(modelScale); w.Write(movementSpeed);
            Generation.LevelFingerprint.Health(w, midHealth);
            Generation.LevelFingerprint.Health(w, finalHealth);
            w.Write(hull == null ? "" : hull.StableId);
            w.Write(patrol != null && patrol.Weapon != null);
            if (patrol == null || patrol.Weapon == null) return;
            w.Write(patrol.PatrolRadius); w.Write(patrol.PatrolSpeed); w.Write(patrol.TelegraphSeconds);
            w.Write(patrol.DetectionRange); w.Write(patrol.MinimumShotDistance);
            Generation.LevelFingerprint.Weapon(w, patrol.Weapon);
        }

        public bool IsValid(bool final, WeaponDefinition starter)
        {
            var health = Guardian(final);
            return midRisk >= 0 && finalRisk >= 0 && health != null && health.Faction == CombatFaction.Enemy && health.MaximumHealth > 0f &&
                starter != null && starter.IsValid(out _) && health.GetDamageMultiplier(starter.DamageType) > 0f &&
                starter.NominalDamage > 0f && starter.ProjectileLifetime * starter.ProjectileSpeed >= 5f &&
                hull != null && hull.VisualModel != null && hull.LocalScale.x > 0f && hull.LocalScale.z > 0f &&
                hull.LocalScale.y * modelScale >= .56f && hull.LocalScale.x * modelScale <= 4f &&
                patrol != null && !patrol.FixedMount && patrol.IsValid && patrol.DetectionRange >= 35f &&
                patrol.Weapon.ProjectileLifetime * patrol.Weapon.ProjectileSpeed >= 35f &&
                patrol.PatrolRadius + hull.LocalScale.z * modelScale * .5f < 6f &&
                patrol.PatrolRadius <= 4f && patrol.MinimumShotDistance <= 5f &&
                movementSpeed >= 1f && movementSpeed <= 11f && modelScale >= 1f && modelScale <= 2f;
        }
    }
}
