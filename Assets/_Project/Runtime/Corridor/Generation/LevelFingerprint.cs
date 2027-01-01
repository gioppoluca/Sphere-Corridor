using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using SphereCorridor.Combat;
using SphereCorridor.Corridor.Grid;

namespace SphereCorridor.Corridor.Generation
{
    /// <summary>Versioned, culture-independent encoding. No JSON whitespace, names of objects or Unity instance IDs.</summary>
    internal static class LevelFingerprint
    {
        internal static string Hash(Action<BinaryWriter> write)
        {
            using var stream = new MemoryStream();
            using var writer = new BinaryWriter(stream, new UTF8Encoding(false, true), true);
            write(writer);
            writer.Flush();
            stream.Position = 0;
            using var sha = SHA256.Create();
            return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "").ToLowerInvariant();
        }

        internal static string Rules(LevelGenerationProfile profile, SegmentLayoutProfile layout,
            TraversalProfile traversal, LevelBudgetPlan plan) => Hash(w =>
        {
            w.Write("SC/rules/1");
            if (plan.Stage != null) w.Write(plan.Stage.GameplayKey);
            profile.WriteSettings(w);
            w.Write(profile.Hazards.StructureSeedVersion);
            w.Write(layout.EntryColumns); w.Write(layout.ExitColumns); w.Write(layout.ClearanceColumns);
            Floor(w, layout.Floor);
            Wall(w, layout.Wall);
            w.Write(traversal != null);
            if (traversal != null) traversal.WriteSettings(w);
            profile.Hazards.Bonuses.Write(w);
            w.Write(plan.Rules.Count);
            foreach (var rule in plan.Rules)
            {
                w.Write(rule.Id); w.Write(rule.Cost); w.Write(rule.MinimumLevel); w.Write(rule.MinimumTier);
                rule.WriteWeights(w); w.Write(rule.DropPercent);
                w.Write(rule.MaximumPerSegment); w.Write(rule.CooldownSegments);
                var p = rule.Pressure;
                w.Write(p.Movement); w.Write(p.Combat); w.Write(p.Speed); w.Write(p.Environment); w.Write(p.Resource);
                switch (rule.Source)
                {
                    case FloorTileDefinition floor:
                        w.Write("floor"); Floor(w, floor);
                        break;
                    case BoundaryTileDefinition wall:
                        w.Write("wall"); Wall(w, wall);
                        w.Write(rule.Exterior != null);
                        if (rule.Exterior != null)
                        {
                            var flight = rule.Exterior;
                            w.Write(flight.FarPercent); w.Write(flight.DetectionRange);
                            w.Write(flight.FlybyFrom); w.Write(flight.FlybyPercent);
                            w.Write(flight.Speed); w.Write(flight.Slope);
                            w.Write(rule.Weapon.ProjectilePrefab.CollisionRadius);
                            Health(w, flight.Health);
                            flight.Stations.Write(w);
                            Weapon(w, rule.Weapon);
                        }
                        break;
                    case SegmentPlaceableDefinition item:
                        w.Write("object");
                        w.Write(item.FootprintLengthCells); w.Write(item.FootprintWidthCells);
                        w.Write(layout.CanTurn(item)); w.Write(item.BlocksNavigation);
                        w.Write((int)item.FallbackShape); w.Write(item.PrefabOverride != null);
                        var scale = item.LocalScale;
                        var offset = item.LocalOffset;
                        w.Write(scale.x); w.Write(scale.y); w.Write(scale.z);
                        w.Write(offset.x); w.Write(offset.y); w.Write(offset.z);
                        if (item.IsDevice)
                        {
                            w.Write((int)item.Device);
                            if (item.Device == Mechanism.Reflector) item.ReturnShot.Write(w);
                            if (item.TriggeredCycle) w.Write(item.ActivationDistance);
                            w.Write(item.WarningSeconds); w.Write(item.ClosedSeconds); w.Write(item.OpenSeconds);
                            w.Write(item.HazardDamage); w.Write(item.HazardType == null ? "" : item.HazardType.StableId);
                            w.Write(item.HazardExtras.Bonus); w.Write(item.HazardExtras.Percent);
                            var extra = item.HazardExtras.AdditionalEffects;
                            w.Write(extra?.Length ?? 0);
                            if (extra != null) foreach (var effect in extra) w.Write(effect == null ? "" : effect.name);
                        }
                        w.Write(item.ImpactCost);
                        w.Write(item.ImpactDamageType == null ? "" : item.ImpactDamageType.StableId);
                        Health(w, item.HealthDefinition);
                        w.Write(item.Retracts);
                        if (item.Retracts)
                        {
                            w.Write(item.WarningSeconds); w.Write(item.OpenSeconds);
                            w.Write(item.ClosedSeconds); w.Write(item.TravelSeconds);
                        }
                        var drone = item.Sentry;
                        w.Write(drone != null);
                        if (drone != null)
                        {
                            w.Write(drone.PatrolRadius); w.Write(drone.PatrolSpeed); w.Write(drone.TelegraphSeconds);
                            w.Write(drone.ContactDamage); w.Write(drone.ImpactType.StableId);
                            w.Write(drone.DetectionRange); w.Write(drone.MinimumShotDistance);
                            w.Write(drone.FixedMount); w.Write((int)drone.Style); w.Write(drone.BlinkWarning);
                            if (drone.FixedMount) w.Write(drone.BarrelLength);
                            if (drone.Specialist) w.Write(drone.HuntAlert);
                            if (drone.Style == Enemies.PatrolStyle.Hunt)
                            {
                                w.Write(drone.HuntReach); w.Write(drone.HuntSpeed); w.Write(drone.HuntAlert);
                                w.Write(drone.HuntMemory); w.Write(drone.TailSpeed);
                                w.Write(drone.RamAttack);
                                if (drone.RamAttack)
                                {
                                    w.Write(drone.RamWarning); w.Write(drone.RamSpeed);
                                    w.Write(drone.RamAttempts); w.Write(drone.RamRecovery);
                                }
                            }
                            w.Write((int)drone.Role);
                            if (drone.Role == Enemies.SquadRole.Support)
                            {
                                w.Write(drone.RepairCharges);
                                w.Write(drone.RepairSeconds);
                            }
                            if (!drone.Specialist) Weapon(w, rule.Weapon);
                        }
                        break;
                    default: throw new InvalidOperationException("Unsupported generation layer.");
                }
            }
        });

        private static void Floor(BinaryWriter w, FloorTileDefinition floor)
        {
            w.Write(floor.StableId); w.Write((int)floor.TraversalKind);
            w.Write(floor.SurfaceElevation); w.Write(floor.Thickness);
            floor.WriteEffect(w);
        }

        private static void Wall(BinaryWriter w, BoundaryTileDefinition wall)
        {
            w.Write(wall.StableId); w.Write((int)wall.Kind); w.Write(wall.LatchDepth);
            w.Write(wall.Height); w.Write(wall.Thickness); w.Write(wall.BlocksActors);
            w.Write(wall.ExposesEdge); w.Write(wall.BlocksProjectiles); Health(w, wall.PanelHealth);
            if (wall.Kind == BoundaryKind.Reflector) wall.ReturnShot.Write(w);
            if (wall.IsClosingWall)
            {
                var pair = wall.ClosingWall;
                w.Write(pair.TriggerDistance);
                w.Write(pair.WarningSeconds); w.Write(pair.TravelSeconds); w.Write(pair.HoldSeconds);
                w.Write(pair.Damage); w.Write(pair.DamageType.StableId);
                w.Write(pair.Extras.Bonus); w.Write(pair.Extras.Percent);
                var effects = pair.Extras.AdditionalEffects;
                w.Write(effects?.Length ?? 0);
                if (effects != null)
                    foreach (var effect in effects) w.Write(effect == null ? "" : effect.name);
            }
        }

        internal static void Health(BinaryWriter w, HealthDefinition health)
        {
            w.Write(health != null);
            if (health == null) return;
            w.Write(health.MaximumHealth); w.Write(health.InvulnerabilitySeconds);
            w.Write((int)health.Faction); w.Write(health.AllowFriendlyFire);
            var resistances = health.Resistances ?? Array.Empty<DamageResistanceEntry>();
            w.Write(resistances.Length);
            foreach (var resistance in resistances)
            {
                w.Write(resistance.DamageType == null ? "" : resistance.DamageType.StableId);
                w.Write(resistance.Multiplier);
            }
        }

        internal static void Weapon(BinaryWriter w, WeaponDefinition weapon)
        {
            w.Write(weapon.StableId); w.Write(weapon.DamageType.StableId); w.Write(weapon.Damage);
            w.Write(weapon.Extras.Bonus); w.Write(weapon.Extras.Percent);
            var effects = weapon.Extras.AdditionalEffects;
            w.Write(effects?.Length ?? 0);
            if (effects != null)
                foreach (var effect in effects) w.Write(effect == null ? "" : effect.name);
            w.Write((int)weapon.FireMode); w.Write(weapon.FireInterval);
            w.Write(weapon.IsBeam); w.Write(weapon.BeamRange); w.Write(weapon.MinimumWarning); w.Write(weapon.RiskBonus);
            w.Write(weapon.BurstShotCount); w.Write(weapon.BurstShotInterval);
            w.Write(weapon.ProjectileSpeed); w.Write(weapon.ProjectileLifetime);
            w.Write((int)weapon.Pattern); w.Write(weapon.Rays);
            w.Write(weapon.SlowTime); w.Write(weapon.LockTime);
            w.Write(weapon.TurnRate); w.Write(weapon.TrackingTime);
            w.Write(weapon.Trajectory is StraightProjectileTrajectoryDefinition);
        }
    }
}
