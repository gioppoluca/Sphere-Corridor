using System;
using System.Collections.Generic;
using System.IO;
using SphereCorridor.Combat;
using SphereCorridor.Corridor.Grid;
using SphereCorridor.Enemies;
using UnityEngine;
using static SphereCorridor.Corridor.Generation.ElementParameter;

namespace SphereCorridor.Corridor.Generation
{
    // Serialized values. Append new keys without changing the existing numbers.
    public enum ElementParameter
    {
        BaseRisk, Weight, Quota, Cooldown, DropPercent, Integrity, Damage, ContactDamage,
        Detection, Warning, FireInterval, ShotSpeed, ShotLifetime, BeamRange, BurstSize, BurstSpacing,
        PatrolRadius, PatrolSpeed, MinimumShotDistance, TravelTime = 20, HoldTime,
        ClosedTime, OpenTime, Grip, SpeedGain, Duration, SoundRadius, Amount, SpeedFactor, LaunchSpeed, TurnRate, TrackingTime, SlowTime, LockTime,
        HuntReach, HuntSpeed, HuntAlert, HuntMemory, TailSpeed, RamWarning, RamSpeed, RamAttempts, RamRecovery, PhaseThreshold, PhasePause, PhaseRadius, RepairCharges, RepairSeconds
    }

    public enum GrowthFormula { Constant, Linear, Steps, Quadratic }

    [Serializable]
    public sealed class LevelModifier
    {
        [SerializeField] private bool enabled;
        [SerializeField] private ElementParameter parameter;
        [SerializeField] private GrowthFormula formula;
        [SerializeField, Min(1)] private int startLevel = 1;
        [SerializeField, Min(1)] private int capLevel = 20;
        [SaintsField.FieldShowIf(nameof(formula), GrowthFormula.Steps, order = -1)]
        [SerializeField, Min(1)] private int stepLevels = 5;
        [SerializeField] private float amount;
        [SerializeField] private bool percent;

        internal bool Enabled => enabled;
        internal ElementParameter Parameter => parameter;

        internal double Delta(int level, double original)
        {
            if (startLevel < 1 || (formula != GrowthFormula.Constant && capLevel < startLevel) ||
                (formula == GrowthFormula.Steps && stepLevels < 1) || !Enum.IsDefined(typeof(GrowthFormula), formula) ||
                float.IsNaN(amount) || float.IsInfinity(amount))
                throw new InvalidOperationException("Formula o intervallo di livelli non valido.");
            if (level < startLevel) return 0;
            double n = Math.Min(level, capLevel) - startLevel;
            double factor = formula switch
            {
                GrowthFormula.Constant => 1,
                GrowthFormula.Linear => n,
                GrowthFormula.Steps => Math.Floor(n / stepLevels),
                GrowthFormula.Quadratic => n * n,
                _ => throw new InvalidOperationException()
            };
            return factor * amount * (percent ? original / 100d : 1d);
        }

        internal static void Write(BinaryWriter writer, LevelModifier[] modifiers)
        {
            if (modifiers != null)
                foreach (var m in modifiers)
                {
                    if (m == null || !m.enabled) continue;
                    writer.Write(true); writer.Write((int)m.parameter); writer.Write((int)m.formula);
                    writer.Write(m.startLevel); writer.Write(m.amount); writer.Write(m.percent);
                    if (m.formula != GrowthFormula.Constant) writer.Write(m.capLevel);
                    if (m.formula == GrowthFormula.Steps) writer.Write(m.stepLevels);
                }
            writer.Write(false);
        }
    }

    /// <summary>One read-only projection per catalog entry and level. Never edits the assets.</summary>
    public sealed class ElementStats
    {
        private readonly Dictionary<ElementParameter, double> values = new Dictionary<ElementParameter, double>();
        public string Id { get; }
        public int Level { get; }
        public IEnumerable<ElementParameter> Parameters => values.Keys;
        public bool Has(ElementParameter key) => values.ContainsKey(key);
        public float this[ElementParameter key] => (float)values[key];
        public float Read(ElementParameter key, float fallback) =>
            values.TryGetValue(key, out double value) ? (float)value : fallback;
        public int Integer(ElementParameter key) => checked((int)values[key]);
        public ClosingWallSettings Walls { get; private set; }

        private ElementStats(string id, int level)
        {
            if (level < 1) throw new ArgumentOutOfRangeException(nameof(level));
            Id = id;
            Level = level;
        }

        private void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException($"{Id} · L{Level} · {message}");
        }

        private void Apply(LevelModifier[] modifiers)
        {
            if (modifiers == null || modifiers.Length == 0) return;
            var deltas = new Dictionary<ElementParameter, double>();
            foreach (var m in modifiers)
            {
                if (m == null || !m.Enabled) continue;
                var key = m.Parameter;
                Require(Has(key), $"Parametro non applicabile: {key}");
                deltas.TryGetValue(key, out double previous);
                try { deltas[key] = previous + m.Delta(Level, values[key]); }
                catch (InvalidOperationException ex)
                {
                    throw new InvalidOperationException($"{Id} · {key} · {ex.Message}", ex);
                }
            }
            foreach (var entry in deltas)
            {
                var key = entry.Key;
                double result = values[key] + entry.Value;
                bool integer = key == BaseRisk || key == Weight || key == Quota || key == Cooldown ||
                    key == DropPercent || key == BurstSize || key == RamAttempts || key == RepairCharges || key == Amount;
                if (integer) result = Math.Round(result, MidpointRounding.AwayFromZero);
                Require(result >= 0 && result <= (integer ? (double)int.MaxValue : float.MaxValue),
                    $"Valore fuori intervallo: {key}");
                values[key] = result;
                if (key != Weight && key != Cooldown && key != DropPercent && key != PatrolRadius &&
                    key != PatrolSpeed && key != ContactDamage && key != BaseRisk)
                    Require(this[key] > 0, $"Valore nullo: {key}");
            }
        }

        internal static ElementStats ForRule(HazardRule rule, int level, LevelModifier[] modifiers)
        {
            var s = new ElementStats(rule.Id, level);
            var v = s.values;
            v[BaseRisk] = rule.AuthoredCost;
            v[Weight] = rule.BaseWeight(level);
            v[Quota] = rule.AuthoredQuota;
            v[Cooldown] = rule.AuthoredCooldown;
            switch (rule.Source)
            {
                case SegmentPlaceableDefinition item:
                    if (item.HealthDefinition != null) v[Integrity] = item.HealthDefinition.MaximumHealth;
                    if (item.Sentry != null)
                    {
                        v[DropPercent] = rule.AuthoredDrop;
                        s.AddEnemy(item.Sentry, rule.Weapon);
                    }
                    if (item.ImpactDamageType != null) v[ContactDamage] = item.ImpactCost;
                    if (item.IsDevice && item.Device != Mechanism.Reflector)
                    {
                        v[Warning] = item.WarningSeconds;
                        v[ClosedTime] = item.ClosedSeconds;
                        v[OpenTime] = item.OpenSeconds;
                        if (item.HazardType != null) v[Damage] = item.HazardDamage;
                    }
                    if (item.Retracts)
                    {
                        v[Warning] = item.WarningSeconds;
                        v[ClosedTime] = item.ClosedSeconds;
                        v[TravelTime] = item.TravelSeconds;
                        v[OpenTime] = item.OpenSeconds;
                    }
                    break;
                case FloorTileDefinition tile:
                    switch (tile.Effect)
                    {
                        case FloorEffect.Electric: v[Damage] = tile.Damage; break;
                        case FloorEffect.Brake: v[SpeedFactor] = tile.SpeedFactor; v[Duration] = tile.Seconds; break;
                        case FloorEffect.Launcher: v[LaunchSpeed] = tile.LaunchSpeed; break;
                        case FloorEffect.Slippery: v[Grip] = tile.Grip; break;
                        case FloorEffect.Propulsion: v[SpeedGain] = tile.SpeedGain; break;
                        case FloorEffect.Alarm: v[SoundRadius] = tile.SoundRadius; v[Duration] = tile.Seconds; break;
                        case FloorEffect.Disruptor:
                        case FloorEffect.Phase:
                        case FloorEffect.Fragile: v[Duration] = tile.Seconds; break;
                    }
                    break;
                case BoundaryTileDefinition wall:
                    if (rule.Exterior != null)
                    {
                        v[Integrity] = rule.Exterior.Health.MaximumHealth;
                        v[ContactDamage] = v[DropPercent] = 0;
                        v[Detection] = rule.Exterior.DetectionRange;
                        v[MinimumShotDistance] = ExteriorDroneDefinition.MuzzleDistance;
                        v[PatrolSpeed] = rule.Exterior.Speed;
                        s.AddWeapon(rule.Weapon);
                    }
                    if (wall.PanelHealth != null) v[Integrity] = wall.PanelHealth.MaximumHealth;
                    if (wall.IsClosingWall)
                    {
                        var pair = wall.ClosingWall;
                        v[Detection] = pair.TriggerDistance;
                        v[Warning] = pair.WarningSeconds;
                        v[TravelTime] = pair.TravelSeconds;
                        v[HoldTime] = pair.HoldSeconds;
                        v[Damage] = pair.Damage;
                    }
                    break;
            }
            s.Apply(modifiers);
            s.Require(s.Integer(BaseRisk) >= rule.MinimumRisk && s.Integer(BaseRisk) <= int.MaxValue - (rule.Weapon?.RiskBonus ?? 0),
                "Rischio non valido.");
            if (rule.Source is SegmentPlaceableDefinition obj && obj.Sentry != null)
                s.CheckEnemy(obj.Sentry, rule.Weapon);
            if (rule.Exterior != null)
            {
                var wall = (BoundaryTileDefinition)rule.Source;
                s.Require(s[Warning] >= .75f && s.Integer(BurstSize) >= 3 && s.Integer(BurstSize) <= 16 &&
                    s[BurstSpacing] >= .05f && s[PatrolSpeed] > 0 && s[ShotLifetime] <= 3 &&
                    s[FireInterval] >= s[Warning] + (s.Integer(BurstSize) - 1) * s[BurstSpacing] + 1 &&
                    s[ContactDamage] == 0 && s[DropPercent] == 0 &&
                    s[MinimumShotDistance] == ExteriorDroneDefinition.MuzzleDistance &&
                    DamageModifiers.Calculate(s[Damage], rule.Weapon.Extras.Bonus, rule.Weapon.Extras.Percent) > 0 &&
                    rule.Exterior.Fits(s, rule.Weapon.ProjectilePrefab.CollisionRadius, wall.Height, wall.Thickness, .02f),
                    "Passaggio esterno non valido. Verificare luce, portata, raffica, pausa e velocità.");
            }
            if (rule.Source is BoundaryTileDefinition pairWall && pairWall.IsClosingWall)
            {
                s.Walls = pairWall.ClosingWall.Resolve(s);
                s.Require(s.Walls.IsValid && s.Walls.Fits(SegmentLayoutProfile.Lanes), "Corsa o tempi pareti non validi.");
            }
            if (rule.Source is SegmentPlaceableDefinition device && device.IsDevice && device.Device != Mechanism.Reflector)
                s.Require(s[Warning] >= .8f && s[Warning] <= 10 && s[ClosedTime] >= .5f && s[ClosedTime] <= 15 &&
                    s[OpenTime] >= 1 && s[OpenTime] <= 20 && (!s.Has(Damage) || s[Damage] <= 100),
                    "Tempi o danni del meccanismo fuori intervallo.");
            if (rule.Source is FloorTileDefinition phase && phase.Effect == FloorEffect.Phase)
                s.Require(s[Duration] >= .8f && s[Duration] <= 8, "Ciclo della piattaforma non valido.");
            s.Require(s.Integer(Cooldown) <= 4096, "Pausa superiore alla lunghezza massima del livello.");
            s.Require(!s.Has(SpeedFactor) || (s[SpeedFactor] >= .1f && s[SpeedFactor] <= .9f &&
                s[Duration] <= 3), "Frenatura fuori intervallo.");
            s.Require(!s.Has(LaunchSpeed) || (s[LaunchSpeed] >= 4 && s[LaunchSpeed] <= 16), "Lancio fuori intervallo.");
            s.Require(!s.Has(Grip) || (s[Grip] >= .05f && s[Grip] < 1), "Aderenza fuori intervallo.");
            s.Require(!s.Has(Duration) || s[Duration] <= 30, "Durata oltre 30 s.");
            s.Require(!s.Has(SoundRadius) || s[SoundRadius] <= 80, "Raggio sonoro oltre 80 m.");
            s.Require(!s.Has(SpeedGain) || s[SpeedGain] <= 20, "Spinta oltre 20 m/s.");
            s.Require(!(rule.Source is FloorTileDefinition) || !s.Has(Damage) || s[Damage] <= 100,
                "Danno della tile oltre 100.");
            return s;
        }

        internal static ElementStats ForGuardian(string id, int level, SentryDefinition patrol, HealthDefinition health,
            int risk, LevelModifier[] modifiers, float phaseThreshold, float phasePause, float phaseRadius)
        {
            var s = new ElementStats(id, level);
            s.values[BaseRisk] = risk;
            s.values[Integrity] = health.MaximumHealth;
            s.values[DropPercent] = 0;
            s.AddEnemy(patrol, patrol.Weapon);
            s.values[PhaseThreshold] = phaseThreshold;
            s.values[PhasePause] = phasePause;
            s.values[PhaseRadius] = phaseRadius;
            s.Apply(modifiers);
            s.CheckEnemy(patrol, patrol.Weapon);
            s.Require(s[PhaseThreshold] >= .1f && s[PhaseThreshold] <= .9f &&
                s[PhasePause] >= .5f && s[PhasePause] <= 3f && s[PhaseRadius] >= .4f && s[PhaseRadius] <= 1f,
                "Fase del guardiano fuori intervallo.");
            return s;
        }

        internal static ElementStats ForBonus(string id, int level, int weight, int amount, LevelModifier[] modifiers)
        {
            var s = new ElementStats(id, level);
            s.values[Weight] = weight;
            s.values[Amount] = amount;
            s.Apply(modifiers);
            return s;
        }

        private void AddEnemy(SentryDefinition enemy, WeaponDefinition gun)
        {
            values[ContactDamage] = enemy.ContactDamage;
            values[Detection] = enemy.DetectionRange;
            if (enemy.Specialist)
            {
                values[PatrolRadius] = enemy.PatrolRadius;
                values[PatrolSpeed] = enemy.PatrolSpeed;
                if (enemy.Role == SquadRole.Support)
                {
                    values[RepairCharges] = enemy.RepairCharges;
                    values[RepairSeconds] = enemy.RepairSeconds;
                }
                return;
            }
            values[MinimumShotDistance] = enemy.MinimumShotDistance;
            AddWeapon(gun);
            if (enemy.Style == PatrolStyle.Hunt)
            {
                values[HuntReach] = enemy.HuntReach;
                values[HuntSpeed] = enemy.HuntSpeed;
                values[HuntAlert] = enemy.HuntAlert;
                values[HuntMemory] = enemy.HuntMemory;
                values[TailSpeed] = enemy.TailSpeed;
                if (enemy.RamAttack)
                {
                    values[RamWarning] = enemy.RamWarning;
                    values[RamSpeed] = enemy.RamSpeed;
                    values[RamAttempts] = enemy.RamAttempts;
                    values[RamRecovery] = enemy.RamRecovery;
                }
            }
            if (!enemy.FixedMount)
            {
                values[PatrolRadius] = enemy.PatrolRadius;
                values[PatrolSpeed] = enemy.PatrolSpeed;
            }
        }

        private void AddWeapon(WeaponDefinition gun)
        {
            values[Warning] = gun.MinimumWarning;
            values[Damage] = gun.Damage;
            values[FireInterval] = gun.FireInterval;
            values[ShotLifetime] = gun.ProjectileLifetime;
            if (gun.Pattern == ShotPattern.Seeker)
            {
                values[TurnRate] = gun.TurnRate;
                values[TrackingTime] = gun.TrackingTime;
            }
            if (gun.Pattern == ShotPattern.Web)
            {
                values[SlowTime] = gun.SlowTime;
                values[LockTime] = gun.LockTime;
            }
            if (gun.IsBeam) values[BeamRange] = gun.BeamRange;
            else values[ShotSpeed] = gun.ProjectileSpeed;
            if (gun.FireMode == WeaponFireMode.Burst)
            {
                values[BurstSize] = gun.BurstShotCount;
                values[BurstSpacing] = gun.BurstShotInterval;
            }
        }

        private void CheckEnemy(SentryDefinition enemy, WeaponDefinition gun)
        {
            if (enemy.Specialist)
            {
                Require(gun == null && this[Detection] > 0f && this[Detection] <= 40 &&
                    (!Has(RepairCharges) || (Integer(RepairCharges) >= 1 && Integer(RepairCharges) <= 5 &&
                    this[RepairSeconds] >= .5f && this[RepairSeconds] <= 4f)), "Specialista non valido.");
                return;
            }
            Require(!Has(TurnRate) || (this[TurnRate] <= 120 && this[TrackingTime] <= this[ShotLifetime]),
                "Guida del missile non valida.");
            Require(!Has(SlowTime) || (this[SlowTime] <= 3 && this[LockTime] <= 1.5f),
                "Durata della rete non valida.");
            if (enemy.Style == PatrolStyle.Hunt)
                Require(SentryDefinition.ValidHunt(this[HuntReach], this[HuntSpeed], this[HuntAlert],
                    this[HuntMemory], this[TailSpeed]), "Parametri di caccia fuori intervallo.");
            if (enemy.RamAttack)
                Require(SentryDefinition.ValidRam(this[RamWarning], this[RamSpeed],
                    Integer(RamAttempts), this[RamRecovery]) && this[ContactDamage] > 0,
                    "Carica di impatto non valida.");
            Require(this[Warning] >= .75f && this[FireInterval] >= this[Warning], "Preavviso o cadenza non validi.");
            Require(this[MinimumShotDistance] >= 1 && this[Detection] > this[MinimumShotDistance] &&
                (!enemy.FixedMount || this[MinimumShotDistance] > enemy.BarrelLength), "Distanza di tiro non valida.");
            Require(!Has(BeamRange) || this[BeamRange] >= this[Detection], "Portata laser insufficiente.");
            Require(!Has(BurstSize) || (Integer(BurstSize) >= 2 && Integer(BurstSize) <= 5 && this[BurstSpacing] >= .06f),
                "Raffica non valida.");
            Require(!Has(DropPercent) || Integer(DropPercent) <= 100, "Probabilità oltre 100%.");
            Require(DamageModifiers.Calculate(this[Damage], gun.Extras.Bonus, gun.Extras.Percent) > 0,
                "Danno effettivo non valido.");
        }
    }
}
