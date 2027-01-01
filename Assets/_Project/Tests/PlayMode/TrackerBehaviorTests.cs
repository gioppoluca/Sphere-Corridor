#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using SphereCorridor.Enemies;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace SphereCorridor.Tests.PlayMode
{
    public sealed class TrackerBehaviorTests
    {
        private GameObject root;
        private SentryDefinition definition;

        [SetUp]
        public void SetUp()
        {
            definition = AssetDatabase.LoadAssetAtPath<SentryDefinition>(
                "Assets/_Project/Definitions/Combat/TrackerPatrol.asset");
            Assert.IsNotNull(definition);
            Assert.IsTrue(definition.IsValid, "Verify TrackerBehavior and the graph binding on TrackerPatrol.");
            root = new GameObject("Tracker decision tests");
        }

        [TearDown]
        public void TearDown() => Object.Destroy(root);

        [UnityTest]
        public IEnumerator GraphPrioritisesSightThenMemoryThenNoiseAndCanCommit()
        {
            var brain = new TrackerBrain(root, definition, .2f, .65f);
            void Sample(float dt, bool visible, bool heard, bool home, HuntPhase expected, bool ram = false)
            {
                brain.Step(dt, visible, Vector3.right, heard, Vector3.left, home, ram);
                Assert.AreEqual(expected, brain.Phase);
                Assert.AreEqual(expected == HuntPhase.Pursue, brain.CanAim);
            }
            Sample(.1f, false, false, true, HuntPhase.Patrol);
            Sample(.1f, false, true, false, HuntPhase.Investigate);
            Sample(.1f, true, true, false, HuntPhase.Alert, true);
            for (int i = 0; i < 300; ++i) Sample(.12f, true, true, false, HuntPhase.Pursue);
            Sample(.1f, false, true, false, HuntPhase.Search);
            Assert.AreEqual(Vector3.right, brain.Target);
            Sample(.7f, false, true, false, HuntPhase.Investigate);
            Assert.AreEqual(Vector3.left, brain.Target);
            Sample(.1f, false, false, false, HuntPhase.Return);
            Sample(.1f, false, false, true, HuntPhase.Patrol);
            Sample(.21f, true, false, false, HuntPhase.Charge, true);
            yield return null;
        }

        [UnityTest]
        public IEnumerator AReportDoesNotGrantSightAndRecoveryOverridesEvenAConfirmedCharge()
        {
            var brain = new TrackerBrain(root, definition, .2f, .65f);
            brain.Step(.5f, false, Vector3.one, false, default, true, true, false, true, Vector3.left);
            Assert.AreEqual(HuntPhase.InspectReport, brain.Phase);
            Assert.AreEqual(Vector3.left, brain.Target);
            Assert.IsFalse(brain.CanAim);
            brain.Step(.5f, true, Vector3.one, false, default, false, true, true);
            Assert.AreEqual(HuntPhase.Recover, brain.Phase);
            Assert.IsFalse(brain.CanAim);
            brain.Step(.1f, false, default, false, default, false, false, false, true, Vector3.left);
            Assert.AreEqual(HuntPhase.Search, brain.Phase);
            Assert.AreEqual(Vector3.one, brain.Target);
            yield return null;
        }

        [UnityTest]
        public IEnumerator InstancesStayIndependentAndTheRenderLoopDoesNotTickThem()
        {
            root.SetActive(false);
            var first = new TrackerBrain(root, definition, .15f, .4f);
            var second = new TrackerBrain(root, definition, .3f, .4f);
            root.SetActive(true);
            first.Step(.18f, true, Vector3.right, false, default, false);
            second.Step(.18f, false, default, true, Vector3.left, false);
            Assert.AreEqual(HuntPhase.Pursue, first.Phase);
            Assert.AreEqual(HuntPhase.Investigate, second.Phase);
            Assert.IsTrue(first.CanAim);
            yield return null;
            yield return null;
            Assert.AreEqual(.4f, first.Remaining, .00001f);
            first.Reset();
            Assert.AreEqual(Vector3.zero, first.Target);
            Assert.IsFalse(first.CanAim);
            Assert.AreEqual(Vector3.left, second.Target);
            second.Step(.18f, true, Vector3.right, false, default, false);
            Assert.AreEqual(HuntPhase.Alert, second.Phase);
        }
    }
}
#endif
