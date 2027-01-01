using System;
using System.IO;
using System.Linq;
using SphereCorridor.Corridor.Generation;
using NUnit.Framework;
using SphereCorridor.Corridor;
using SphereCorridor.Movement;
using SphereCorridor.Progression;
using UnityEditor;

namespace SphereCorridor.Tests.EditMode
{
    public sealed class CampaignSessionTests
    {
        private string directory;
        private CampaignSave slot;
        private CorridorRunDefinition run;

        [SetUp]
        public void SetUp()
        {
            run = AssetDatabase.LoadAssetAtPath<CorridorRunDefinition>(
                "Assets/_Project/Definitions/Generation/StandardRun.asset");
            directory = Path.Combine(Path.GetTempPath(), "sc-p2-" + Guid.NewGuid().ToString("N"));
            slot = new CampaignSave(directory, false);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }

        private CampaignSession Start(int length, int tier = 1) =>
            CampaignSession.Start(run, slot, length, tier, "balanced", 2201);

        [Test]
        public void BonusCheckpointOnlyRestoresRemainingChargesAndCannotDuplicateThem()
        {
            var game = Start(2);
            var catalog = run.LevelProfile.Hazards.Bonuses;
            var bag = new BonusInventory(catalog);
            var beam = catalog.Find(BonusKind.Laser);
            var fan = catalog.Find(BonusKind.Spread);
            bag.Add(beam);
            bag.Add(fan);
            bag.Add(catalog.Find(BonusKind.Shield));
            bag.Spend(BonusKind.Laser, 1);
            var stage = game.Open().Level.Plan.Stage;
            Assert.IsFalse(game.TryWin(stage, 0, bag));
            Assert.IsEmpty(CampaignSession.Read(run, slot).EntryBonuses);
            Assert.IsTrue(game.TryWin(stage, 1, bag));
            Assert.IsFalse(game.TryWin(stage, 1, bag));
            bag.Spend(BonusKind.Spread, 1);
            var resumed = CampaignSession.Read(run, slot);
            var next = new BonusInventory(catalog, resumed.EntryBonuses);
            Assert.AreEqual(beam.Amount - 1, next.Get(BonusKind.Laser));
            Assert.AreEqual(fan.Amount, next.Get(BonusKind.Spread));
            Assert.AreEqual(0, next.Get(BonusKind.Shield));
            Assert.IsTrue(resumed.TryWin(resumed.Open().Level.Plan.Stage, 3, next));
            Assert.IsEmpty(CampaignSession.Read(run, slot).EntryBonuses);
        }

        [Test]
        public void ContinuousAndFinitePlansApplyTheSameLiveCurvesAcrossSaves()
        {
            var series = new CampaignSave(directory, true);
            var active = CampaignSession.Start(run, series, 1, 1, "balanced", 2201);
            var finite = CampaignPlan.Create(run, 40, 1, "balanced", 2201);
            for (int level = 1; level <= 40; level++)
            {
                if (level == 6 || level == 21) active = CampaignSession.Read(run, series);
                var plan = active.Open().Level.Plan;
                var other = finite.Open(level).Level.Plan;
                Assert.AreEqual(level, plan.Level);
                var sentry = plan.Rules.Single(r => r.Id == "sentry_drone");
                int hp = 3 + Math.Min(4, (level - 1) / 5);
                Assert.AreEqual(hp, sentry.Stats[ElementParameter.Integrity]);
                Assert.AreEqual(hp, sentry.Cost);
                Assert.AreEqual(hp, other.Rules.Single(r => r.Id == sentry.Id).Cost);
                Assert.AreEqual(3, plan.Rules.Single(r => r.Id == "sentry_laser").Stats[ElementParameter.Integrity]);
                Assert.AreEqual(1.2f + Math.Min(10, Math.Max(0, level - 18)) * .05f,
                    plan.Rules.Single(r => r.Id == "closing_wall_trap").Stats.Walls.HoldSeconds, .001f);
                Assert.AreEqual(.2f - .01f * Math.Min(4, Math.Max(0, level - 2) / 5),
                    plan.Rules.Single(r => r.Id == "slippery_tile").Stats[ElementParameter.Grip], .001f);
                Assert.AreEqual(1.6f - .05f * Math.Min(4, Math.Max(0, level - 16) / 5),
                    plan.Rules.Single(r => r.Id == "turret_burst").Stats[ElementParameter.FireInterval], .001f);
                Assert.AreEqual(level < 20 ? 3 : 4,
                    plan.Rules.Single(r => r.Id == "breakaway_rail").Stats[ElementParameter.Integrity]);
                Assert.AreEqual(12 + 2 * Math.Min(4, Math.Max(0, level - 3) / 5),
                    plan.Rewards.Amount(plan.Rewards.Catalog.Find(BonusKind.Laser)));
                Assert.AreEqual(15 + Math.Min(4, Math.Max(0, level - 5) / 5),
                    run.Arena.Resolve(true, level)[ElementParameter.Integrity]);
                Assert.IsTrue(active.TryWin(plan.Stage, 3));
            }
        }

        [Test]
        public void ContinuousSeriesAndHardLivesUseIndependentTransferRules()
        {
            var continuous = new CampaignSave(directory, true);
            var game = CampaignSession.Start(run, continuous, 1, 2, "balanced", 2201);
            var bag = new BonusInventory(run.LevelProfile.Hazards.Bonuses);
            var spread = bag.Catalog.Find(BonusKind.Spread);
            bag.Add(spread);
            Assert.IsTrue(game.TryWin(game.Open().Level.Plan.Stage, 4, bag));
            var next = CampaignSession.Read(run, continuous);
            Assert.AreEqual(4, next.EntryLives);
            Assert.AreEqual(2, next.Open().Level.Plan.Stage.Index);
            Assert.AreEqual(spread.Amount, new BonusInventory(bag.Catalog, next.EntryBonuses).Get(spread.Kind));
        }

        [Test]
        public void HardCarriesExactlyThreePlusTwoMinusOne()
        {
            var game = Start(3, 2);
            var lives = new PlayerLives(game.EntryLives);
            Assert.AreEqual(3, lives.Remaining);
            Assert.IsTrue(lives.TryAdd(2));
            Assert.IsTrue(lives.TryLose());
            Assert.IsFalse(lives.TryAdd(1));
            lives.CompleteRespawn();
            Assert.IsTrue(game.TryWin(game.Open().Level.Plan.Stage, lives.Remaining));
            var resumed = CampaignSession.Read(run, slot);
            Assert.AreEqual(4, resumed.EntryLives);
            Assert.IsTrue(resumed.TryWin(resumed.Open().Level.Plan.Stage, 1));
            Assert.AreEqual(1, CampaignSession.Read(run, slot).EntryLives);
        }

        [Test]
        public void ResetDiscardsBothDeficitAndSurplus()
        {
            for (int tier = 0; tier <= 1; tier++)
            {
                var game = CampaignSession.Start(run, slot, 3, tier, "balanced", 2201, true);
                foreach (int left in new[] { 1, 5 })
                {
                    Assert.IsTrue(game.TryWin(game.Open().Level.Plan.Stage, left));
                    game = CampaignSession.Read(run, slot);
                    Assert.AreEqual(run.StartingLives, game.EntryLives);
                }
            }
        }

        [Test]
        public void NoResurrectionOrOverflow()
        {
            var lives = new PlayerLives(1);
            Assert.IsFalse(lives.TryAdd(int.MaxValue));
            Assert.IsFalse(lives.TryAdd(-1));
            Assert.IsTrue(lives.TryLose());
            Assert.IsFalse(lives.TryAdd(2));
            Assert.IsTrue(lives.Defeated);
        }

        [Test]
        public void OneFiveAndSixStopOnceAfterFinalStage()
        {
            foreach (int length in new[] { 1, 5, 6 })
            {
                var game = CampaignSession.Start(run, slot, length, 1, "balanced", 2201, true);
                for (int i = 1; i <= length; i++)
                {
                    var route = game.Open();
                    Assert.AreEqual(i, game.Index);
                    Assert.AreEqual(i == 5, route.Level.Plan.FinalBoss);
                    Assert.IsTrue(game.TryWin(route.Level.Plan.Stage, 1));
                    Assert.IsFalse(game.TryWin(route.Level.Plan.Stage, 1));
                    game = CampaignSession.Read(run, slot);
                    Assert.AreEqual(i, game.Cleared);
                    Assert.AreEqual(i == length, game.Completed);
                }
                Assert.Throws<InvalidOperationException>(() => game.Open());
            }
        }

        [Test]
        public void RetryUsesSameRouteAndRejectsForeignOrDefeatedAttempts()
        {
            var game = Start(2, 2);
            var first = game.Open();
            var other = CampaignSession.Read(run, slot).Open();
            Assert.IsFalse(game.TryWin(other.Level.Plan.Stage, 5));
            Assert.IsFalse(game.TryWin(first.Level.Plan.Stage, 0));
            Assert.AreSame(first, game.Open());
            Assert.AreEqual(first.Identity, other.Identity);
            Assert.AreEqual(0, CampaignSession.Read(run, slot).Cleared);
        }

        [Test]
        public void ContinuousUsesIndependentCheckpointAndSameStage()
        {
            var finite = Start(2, 3);
            var endless = new CampaignSave(directory, true);
            var series = CampaignSession.Start(run, endless, 1, 3, "balanced", 2201);
            Assert.IsTrue(series.TryWin(series.Open().Level.Plan.Stage, 5));
            Assert.AreEqual(0, CampaignSession.Read(run, slot).Cleared);
            Assert.IsTrue(finite.TryWin(finite.Open().Level.Plan.Stage, 2));
            series = CampaignSession.Read(run, endless);
            Assert.AreEqual(5, series.EntryLives);
            Assert.AreEqual(2, finite.EntryLives);
            Assert.AreEqual(finite.Open().Identity, series.Open().Identity);
            Assert.IsTrue(series.TryWin(series.Open().Level.Plan.Stage, 1));
            Assert.AreEqual(3, CampaignSession.Read(run, endless).Open().Level.Plan.Stage.Index);
        }

        [Test]
        public void StaleWriteAndImplicitOverwriteCannotEraseProgress()
        {
            var game = Start(2);
            var old = CampaignSession.Read(run, slot);
            Assert.IsTrue(game.TryWin(game.Open().Level.Plan.Stage, 1));
            Assert.Throws<IOException>(() => old.TryWin(old.Open().Level.Plan.Stage, 1));
            Assert.AreEqual(0, old.Cleared);
            Assert.Throws<IOException>(() => Start(1));
            Assert.AreEqual(1, CampaignSession.Read(run, slot).Cleared);
        }

        [Test]
        public void FailedWriteCanBeRetriedWithoutLosingBonus()
        {
            var game = Start(2, 2);
            var stage = game.Open().Level.Plan.Stage;
            using (File.Open(Path.Combine(directory, "campaign.json.lock"), FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                Assert.Throws<IOException>(() => game.TryWin(stage, 5));
            Assert.IsTrue(game.Owns(stage));
            Assert.IsTrue(game.TryWin(stage, 5));
            Assert.AreEqual(5, CampaignSession.Read(run, slot).EntryLives);
        }

        [Test]
        public void InvalidCheckpointRequiresExplicitBackupRecovery()
        {
            var game = Start(3, 2);
            Assert.IsTrue(game.TryWin(game.Open().Level.Plan.Stage, 5));
            Assert.IsTrue(game.TryWin(game.Open().Level.Plan.Stage, 2));
            var path = Path.Combine(directory, "campaign.json");
            File.WriteAllText(path, "{}");
            Assert.Throws<InvalidDataException>(() => CampaignSession.Read(run, slot));
            Assert.AreEqual("{}", File.ReadAllText(path));
            Assert.AreEqual(5, CampaignSession.Read(run, slot, true).EntryLives);
            Assert.AreEqual(2, CampaignSession.Read(run, slot).Index);
        }
    }
}
