using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SphereCorridor.Corridor;
using SphereCorridor.Corridor.Generation;
using UnityEditor;

namespace SphereCorridor.Tests.EditMode
{
    public sealed class CampaignTests
    {
        private CorridorRunDefinition run;
        [SetUp]
        public void SetUp() => run = AssetDatabase.LoadAssetAtPath<CorridorRunDefinition>(
            "Assets/_Project/Definitions/Generation/StandardRun.asset");

        [Test]
        public void OnlyEasyHasHudHelpAndAllTiersAnimateIndependently()
        {
            for (int tier = 0; tier <= 3; tier++)
            {
                var defaults = run.Campaign.CreateIndicators(tier);
                Assert.AreEqual(tier == 0, defaults.Warnings);
                Assert.AreEqual(tier == 0, defaults.Timers);
                Assert.IsTrue(defaults.Animations);
                var local = run.Campaign.CreateIndicators(tier);
                local.SetMode("on");
                Assert.IsTrue(local.Warnings && local.Timers);
                local.SetMode("off");
                Assert.IsFalse(local.Warnings || local.Timers || local.Animations);
                local.SetMode("warnings");
                Assert.IsTrue(local.Warnings && !local.Timers && local.Animations);
                local.SetMode("timers");
                Assert.IsTrue(local.Timers && !local.Warnings && !local.Animations);
                local.SetMode("animations");
                Assert.IsTrue(local.Animations && !local.Timers && !local.Warnings);
                string before = local.Status;
                local.SetMode("bad input");
                Assert.AreEqual(before, local.SetMode("status"));
                Assert.AreEqual(tier == 0, defaults.Warnings);
                Assert.AreEqual(tier == 0, defaults.Timers);
                local.SetMode("auto");
                Assert.AreEqual(defaults.Status, local.Status);
            }
        }

        [Test]
        public void SameSettingsReproduceEveryStage()
        {
            var a = CampaignPlan.Create(run, 6, 1, "balanced", 2201);
            var b = CampaignPlan.Load(run, a.ToJson(true));
            Assert.That(a.Identity, Is.EqualTo(b.Identity));
            Assert.That(a.Open(6).Identity, Is.EqualTo(b.Open(6).Identity));
        }

        [Test]
        public void BossCadenceBelongsToTheIndexAndPrefixesAreStable()
        {
            var one = CampaignPlan.Create(run, 1, 1, "balanced", 2201);
            var five = CampaignPlan.Create(run, 5, 1, "balanced", 2201);
            var six = CampaignPlan.Create(run, 6, 1, "balanced", 2201);
            Assert.That(one.Stages.Single().FinalBoss, Is.False);
            Assert.That(five.Stages.Last().FinalBoss, Is.True);
            Assert.That(six.Stages.Single(x => x.FinalBoss).Index, Is.EqualTo(5));
            Assert.That(six.Stages.Last().FinalBoss, Is.False);
            Assert.That(five.Stages.Select(x => x.Seed), Is.EqualTo(six.Stages.Take(5).Select(x => x.Seed)));
            Assert.That(one.Open(1).Identity, Is.EqualTo(six.Open(1).Identity));
            Assert.That(five.Open(5).Graph.Nodes.Count(n => n.Kind == LevelNodeKind.FinalArena), Is.EqualTo(1));
            Assert.That(six.Open(6).Graph.Nodes.Count(n => n.Kind == LevelNodeKind.FinalArena), Is.Zero);
        }

        [Test]
        public void ContinuousEntryAndPreparedStageUseTheSameGenerator()
        {
            var plan = CampaignPlan.Create(run, 20, 2, "tense", -73);
            var continuous = CampaignPlan.AtIndex(run, 20, 2, "tense", -73);
            Assert.That(continuous.Stages.Single().Index, Is.EqualTo(20));
            Assert.That(continuous.Identity, Is.Not.EqualTo(plan.Identity));
            Assert.That(continuous.Open(20).Identity, Is.EqualTo(plan.Open(20).Identity));
            Assert.That(CampaignPlan.Load(run, continuous.ToJson()).Open(20).Identity, Is.EqualTo(plan.Open(20).Identity));
            Assert.Throws<ArgumentOutOfRangeException>(() => continuous.Open(1));
        }

        [Test]
        public void UsesClassicCatalogueAndProtectsTheSelectedEnd()
        {
            var plan = CampaignPlan.Create(run, 18, 1, "calm", 2201);
            Assert.That(plan.Stages.Any(s => s.Situation != "standard"), Is.True);
            foreach (var s in plan.Stages)
            {
                var route = plan.Open(s.Index);
                Assert.That(s.Theme, Is.EqualTo("traversal"));
                Assert.That(s.Mission, Is.EqualTo("reach_finish"));
                Assert.That(route.Level.Plan.Stage, Is.SameAs(s));
                Assert.That(s.OrdinaryCount, Is.EqualTo(route.Level.Segments.Count));
                Assert.That(s.MainRisk, Is.EqualTo(route.Level.Segments.Sum(x => (long)x.Budget) +
                    (route.Branches?.ExtraRisk ?? 0L) + run.Arena.ExtraRisk(route.Level.Plan)));
                foreach (var node in route.Graph.Nodes.Where(n => n.Ordinary != null))
                    foreach (var item in node.Ordinary.Placements)
                        Assert.That(s.Allows(item.Rule.Id), Is.True);
                if (s.Situation == "standard") continue;
                var quiet = s.Situation == "quiet_entry" ? route.Level.Segments.First() : route.Level.Segments.Last();
                Assert.That(quiet.Placements.Any(p => s.IsEnemy(p.Rule.Id)), Is.False);
            }
        }

        [Test]
        public void StandardSituationAllowsDisruptorsRegardlessOfEquipment()
        {
            var plan = CampaignPlan.Create(run, 20, 1, "tense", 2230);
            foreach (int i in new[] { 1, 5, 6, 20 })
            {
                var s = plan.Stages[i - 1];
                var route = plan.Open(i);
                var original = run.GeneratePlayable(i, 1, s.Seed);
                Assert.IsTrue(s.Allows("shield_disruptor_tile"));
                Assert.That(route.Level.LayoutHash, Is.EqualTo(original.Level.LayoutHash));
                Assert.That(route.Graph.Edges.Select(e => e.Id), Is.EqualTo(original.Graph.Edges.Select(e => e.Id)));
            }
        }

        [Test]
        public void DifficultyChangesPressureWithoutWritingBackToTheLevelProfile()
        {
            var original = run.GeneratePlayable(10, 1, 2203).Identity;
            var easy = CampaignPlan.Create(run, 20, 0, "balanced", 25);
            var hard = CampaignPlan.Create(run, 20, 3, "balanced", 25);
            Assert.That(easy.Stages.Last().OrdinaryRisk, Is.LessThan(hard.Stages.Last().OrdinaryRisk));
            Assert.That(easy.Stages.Last().Seed, Is.EqualTo(hard.Stages.Last().Seed));
            var easyGraph = easy.Open(20).Branches;
            Assert.That(easyGraph.Regions.Count, Is.EqualTo(1));
            Assert.That(easyGraph.Regions[0].Branches.Count, Is.EqualTo(2));
            Assert.That(run.GeneratePlayable(10, 1, 2203).Identity, Is.EqualTo(original));
        }

        [Test]
        public void InvalidRequestsAndEditedPlansAreRejected()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => CampaignPlan.Create(run, 0, 1, "balanced", 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => CampaignPlan.Create(run, 1, 4, "balanced", 1));
            Assert.Throws<InvalidOperationException>(() => CampaignPlan.Create(run, 1, 1, "unknown", 1));
            Assert.Throws<InvalidOperationException>(() => CampaignPlan.AtIndex(run, 40840, 1, "balanced", 1));
            var plan = CampaignPlan.Create(run, 5, 1, "balanced", 2201);
            Assert.Throws<ArgumentOutOfRangeException>(() => plan.Open(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => plan.Open(6));
            Assert.Throws<InvalidDataException>(() => CampaignPlan.Load(run, plan.ToJson().Replace("reach_finish", "edited")));
            Assert.Throws<InvalidDataException>(() => CampaignPlan.Load(run, plan.ToJson().Replace(plan.Identity, "edited")));
        }

        [Test]
        public void FutureIncompatibleJunctionFailsWhilePlanning()
        {
            var copy = UnityEngine.Object.Instantiate(run);
            try
            {
                var editor = new SerializedObject(copy);
                editor.FindProperty("splitDeck").objectReferenceValue = null;
                editor.ApplyModifiedPropertiesWithoutUndo();
                Assert.That(CampaignPlan.Create(copy, 5, 1, "balanced", 2201).Stages.Count, Is.EqualTo(5));
                var error = Assert.Throws<InvalidOperationException>(() => CampaignPlan.Create(copy, 6, 1, "balanced", 2201));
                StringAssert.Contains("Tappa 6", error.Message);
            }
            finally { UnityEngine.Object.DestroyImmediate(copy); }
        }

        [Test]
        public void VisualChangesLeaveTheGameUntouchedAndInvalidateOldManifests()
        {
            var copy = UnityEngine.Object.Instantiate(run);
            var profile = UnityEngine.Object.Instantiate(run.Campaign);
            try
            {
                var editor = new SerializedObject(copy);
                editor.FindProperty("campaign").objectReferenceValue = profile;
                editor.ApplyModifiedPropertiesWithoutUndo();
                var initial = CampaignPlan.Create(copy, 20, 1, "balanced", 2201);
                var before = initial.Open(20);
                string json = initial.ToJson();
                UnityEngine.JsonUtility.FromJsonOverwrite(
                    "{\"moods\":[{\"id\":\"balanced\",\"quietWeight\":1,\"preferredAccent\":\"violet\",\"themes\":[{\"id\":\"traversal\",\"weight\":1}]}]}", profile);
                var next = CampaignPlan.Create(copy, 20, 1, "balanced", 2201);
                Assert.That(initial.Stages.Select(x => x.Visual), Is.Not.EqualTo(next.Stages.Select(x => x.Visual)));
                Assert.That(next.Open(20).Identity, Is.EqualTo(before.Identity));
                Assert.Throws<InvalidOperationException>(() => initial.Open(20));
                Assert.Throws<InvalidDataException>(() => CampaignPlan.Load(copy, json));
                UnityEngine.JsonUtility.FromJsonOverwrite("{\"themes\":[]}", profile);
                Assert.Throws<InvalidOperationException>(() => CampaignPlan.Create(copy, 1, 1, "balanced", 1));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(copy);
                UnityEngine.Object.DestroyImmediate(profile);
            }
        }
    }
}
