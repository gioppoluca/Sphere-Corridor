using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SphereCorridor.Combat;
using SphereCorridor.Corridor;
using SphereCorridor.Corridor.Generation;
using SphereCorridor.Progression;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SphereCorridor.Tests.EditMode
{
    public sealed class BonusTests
    {
        private CorridorRunDefinition run;
        private BonusCatalog catalog;

        [SetUp]
        public void SetUp()
        {
            run = AssetDatabase.LoadAssetAtPath<CorridorRunDefinition>(
                "Assets/_Project/Definitions/Generation/StandardRun.asset");
            catalog = run.LevelProfile.Hazards.Bonuses;
        }

        [Test]
        public void SameSeedCarriesSameRewardAndGunIntoTheBlueprint()
        {
            var course = run.GeneratePlayable(19, 1, 14);
            var first = course.Ordinary(1);
            var replay = run.GeneratePlayable(19, 1, 14).Ordinary(1);
            Assert.AreEqual(first.Reward.Id, replay.Reward.Id);
            Assert.AreEqual(first.RewardIndex, replay.RewardIndex);
            var enemy = first.Placements[first.RewardIndex];
            var normal = course.Level.Plan.Rules.Single(x => x.Id == "sentry_drone");
            Assert.AreEqual("sentry_laser", enemy.Rule.Id);
            Assert.IsTrue(enemy.Rule.Weapon.IsBeam);
            Assert.AreEqual(6, normal.BaseCost);
            Assert.AreEqual(3, enemy.Rule.BaseCost);
            Assert.AreEqual(enemy.Rule.BaseCost + enemy.Rule.Weapon.RiskBonus, enemy.Rule.Cost);
            Assert.AreEqual(5, enemy.Rule.Cost);
            var grid = first.CreateBlueprint();
            try
            {
                Assert.AreEqual(first.Placements.Where(h => h.Rule.Source is SphereCorridor.Corridor.Grid.SegmentPlaceableDefinition)
                    .Sum(h => h.Rule.Cost), grid.GetContentRisk(out _));
                var cell = grid.GetContentCell(enemy.Column, enemy.Lane);
                Assert.AreSame(enemy.Rule.Weapon, cell.Weapon);
                Assert.AreSame(first.Reward, cell.Reward);
                Assert.IsNotEmpty(cell.RewardId);
            }
            finally { Object.DestroyImmediate(grid); }
        }

        [Test]
        public void OnlyEligibleEnemiesCarryDropsAndNoRiskIsDiscounted()
        {
            Assert.AreEqual(0, catalog.AllowancePercent(1));
            int drops = 0;
            for (int seed = 1; seed <= 8; seed++)
            {
                var level = run.GeneratePlayable(19, 1, seed).Level;
                foreach (var segment in level.Segments)
                {
                    Assert.AreEqual(segment.Budget - segment.Remaining, segment.Placements.Sum(h => h.Rule.Cost));
                    if (segment.Reward == null) { Assert.AreEqual(-1, segment.RewardIndex); continue; }
                    var carrier = segment.Placements[segment.RewardIndex].Rule;
                    Assert.IsNotNull(carrier.Weapon);
                    Assert.Greater(carrier.DropPercent, 0);
                    drops++;
                }
            }
            Assert.Greater(drops, 0);
        }

        [Test]
        public void DisablingRewardsChangesRunIdentityButNeverTheFloorPlan()
        {
            var profile = Object.Instantiate(run.LevelProfile);
            var hazards = Object.Instantiate(profile.Hazards);
            var empty = Object.Instantiate(catalog);
            try
            {
                JsonUtility.FromJsonOverwrite("{\"maximumChance\":0}", empty);
                var binding = new SerializedObject(hazards);
                binding.FindProperty("bonuses").objectReferenceValue = empty;
                binding.ApplyModifiedPropertiesWithoutUndo();
                binding = new SerializedObject(profile);
                binding.FindProperty("hazards").objectReferenceValue = hazards;
                binding.ApplyModifiedPropertiesWithoutUndo();
                var original = GeneratedLevel.Generate(run.LevelProfile, run.Layout, run.Traversal, 19, 1, 5);
                var revised = GeneratedLevel.Generate(profile, run.Layout, run.Traversal, 19, 1, 5);
                Assert.IsTrue(original.Segments.Any(x => x.Reward != null));
                Assert.IsFalse(revised.Segments.Any(x => x.Reward != null));
                Assert.AreEqual(original.LayoutHash, revised.LayoutHash);
                Assert.AreNotEqual(original.RunHash, revised.RunHash);
                Assert.AreEqual(original.UnspentRisk, revised.UnspentRisk);
            }
            finally
            {
                Object.DestroyImmediate(profile);
                Object.DestroyImmediate(hazards);
                Object.DestroyImmediate(empty);
            }
        }

        [Test]
        public void ChangingTransferInATableChangesTheNextInventory()
        {
            var copy = Object.Instantiate(catalog);
            try
            {
                var fan = copy.Find(BonusKind.Spread);
                var shield = copy.Find(BonusKind.Shield);
                JsonUtility.FromJsonOverwrite("{\"levelTransfer\":0}", fan);
                JsonUtility.FromJsonOverwrite("{\"levelTransfer\":1}", shield);
                var state = new BonusInventory(copy);
                state.Add(fan);
                state.Add(shield);
                state.Spend(BonusKind.Shield, .5f);
                var next = new BonusInventory(copy, state.ForNextLevel());
                Assert.AreEqual(0, next.Get(BonusKind.Spread));
                Assert.AreEqual(shield.Amount - .5f, next.Get(BonusKind.Shield));
            }
            finally { Object.DestroyImmediate(copy); }
        }

        [Test]
        public void EverySocketKeepsItsOwnCadenceAcrossSwaps()
        {
            var plasma = AssetDatabase.LoadAssetAtPath<WeaponDefinition>(
                "Assets/_Project/Definitions/Combat/PlayerPlasmaWeapon.asset");
            var laser = catalog.LaserWeapon;
            var first = new RingTrigger();
            var other = new RingTrigger();
            Assert.IsTrue(first.Ready(plasma, 2f, true, true));
            first.Fired(plasma, 2f);
            Assert.IsTrue(other.Ready(laser, 2f, false, true));
            first.Cancel();
            Assert.IsFalse(first.Ready(laser, 2f, true, true));
            Assert.IsTrue(first.Ready(laser, 2f + plasma.FireInterval, false, true));
            Assert.IsFalse(first.Ready(laser, 4f, false, false));
        }

        [Test]
        public void WaveAndSeekerReadSeparateParametersFromTheTable()
        {
            var table = ScriptableObject.CreateInstance<WeaponTable>();
            var gun = ScriptableObject.CreateInstance<WeaponDefinition>();
            try
            {
                var wave = new WeaponRow();
                var missile = new WeaponRow();
                JsonUtility.FromJsonOverwrite(@"{""stableId"":""wave"",""pattern"":4,""waveWidth"":1.55}", wave);
                JsonUtility.FromJsonOverwrite(@"{""stableId"":""missile"",""pattern"":2,""acquisitionAngle"":34,""acquisitionRange"":21}", missile);
                table.Initialize(wave, missile);
                gun.Bind(table, wave.StableId);
                Assert.AreEqual(ShotPattern.Wave, gun.Pattern);
                Assert.AreEqual(1.55f, gun.WaveWidth);
                gun.Bind(table, missile.StableId);
                Assert.AreEqual(ShotPattern.Seeker, gun.Pattern);
                Assert.AreEqual(34f, gun.AcquisitionAngle);
                Assert.AreEqual(21f, gun.AcquisitionRange);
                Assert.AreEqual(0f, gun.WaveWidth);
            }
            finally { Object.DestroyImmediate(table); Object.DestroyImmediate(gun); }
        }

        [Test]
        public void WeaponBindingReadsTheTableAndRejectsDuplicateKeys()
        {
            var table = ScriptableObject.CreateInstance<WeaponTable>();
            var gun = ScriptableObject.CreateInstance<WeaponDefinition>();
            try
            {
                var row = new WeaponRow();
                table.Initialize(row);
                gun.Bind(table, row.StableId);
                JsonUtility.FromJsonOverwrite("{\"damage\":3.5,\"fireInterval\":0.5,\"riskBonus\":7}", row);
                Assert.AreEqual(3.5f, gun.Damage);
                Assert.AreEqual(.5f, gun.FireInterval);
                Assert.AreEqual(7, gun.RiskBonus);
                table.Initialize(row, row);
                Assert.IsNull(table.Find(row.StableId));
                Assert.IsFalse(gun.IsValid(out _));
            }
            finally { Object.DestroyImmediate(table); Object.DestroyImmediate(gun); }
        }

        [Test]
        public void RejectsOverdraftAndUnknownOrDuplicatedBalances()
        {
            var row = catalog.Find(BonusKind.Laser);
            var bag = new BonusInventory(catalog);
            Assert.IsTrue(bag.Add(row));
            for (int i = 0; i < row.Capacity; i++) bag.Add(row);
            Assert.IsFalse(bag.Add(row));
            Assert.AreEqual(row.Capacity, bag.Get(row.Kind));
            Assert.Throws<ArgumentOutOfRangeException>(() => bag.Spend(row.Kind, row.Capacity + 1));
            var value = new BonusBalance(row.Id, 1f);
            Assert.Throws<InvalidDataException>(() => new BonusInventory(catalog, new[] { value, value }));
            Assert.Throws<InvalidDataException>(() => new BonusInventory(catalog, new[] { new BonusBalance("?", 1) }));
            Assert.Throws<InvalidDataException>(() => new BonusInventory(catalog, new[] { new BonusBalance(row.Id, .5f) }));
            bag.Spend(row.Kind, row.Capacity);
            Assert.IsEmpty(bag.ForNextLevel());
        }
    }
}
