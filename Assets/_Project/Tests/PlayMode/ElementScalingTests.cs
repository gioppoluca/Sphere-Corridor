#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using SphereCorridor.Combat;
using SphereCorridor.Corridor;
using SphereCorridor.Corridor.Generation;
using SphereCorridor.Corridor.Grid;
using SphereCorridor.Enemies;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace SphereCorridor.Tests.PlayMode
{
    public sealed class ElementScalingTests
    {
        [UnityTest]
        public IEnumerator LiveDroneAndItsShotUseTheResolvedLevelWithoutChangingWeaponAssets()
        {
            var run = AssetDatabase.LoadAssetAtPath<CorridorRunDefinition>(
                "Assets/_Project/Definitions/Generation/StandardRun.asset");
            var profile = Object.Instantiate(run.LevelProfile);
            var hazards = Object.Instantiate(profile.Hazards);
            var stage = new GameObject("Level scaling range");
            stage.transform.position = Vector3.up * 950f;
            SegmentBlueprintDefinition grid = null;
            try
            {
                var data = new SerializedObject(profile);
                data.FindProperty("hazards").objectReferenceValue = hazards;
                data.ApplyModifiedPropertiesWithoutUndo();
                var rule = hazards.Entries.Single(x => x.Id == "sentry_drone");
                string Increase(ElementParameter key) =>
                    "{\"parameter\":" + (int)key + ",\"enabled\":true,\"formula\":0,\"amount\":1,\"startLevel\":19}";
                JsonUtility.FromJsonOverwrite("{\"modifiers\":[" + Increase(ElementParameter.Integrity) + "," +
                    Increase(ElementParameter.Damage) + "," + Increase(ElementParameter.ShotLifetime) + "]}", rule);
                var level = GeneratedLevel.Generate(profile, run.Layout, run.Traversal, 19, 1, 18);
                var segment = level.Segments[0];
                var expected = segment.Placements.Single(x => x.Rule.Id == rule.Id).Rule.Stats;
                grid = segment.CreateBlueprint();
                var assembler = stage.AddComponent<GridSegmentAssembler>();
                Assert.IsTrue(assembler.ConfigureAndBuild(grid));
                var drone = stage.GetComponentInChildren<SentryDrone>();
                Assert.IsNotNull(drone);
                Assert.AreSame(expected, drone.Stats);
                var hp = drone.GetComponent<Health>();
                Assert.AreEqual(4f, hp.CurrentHealth);
                Assert.AreEqual(4f, hp.MaximumHealth);
                var shot = new ProjectileSpawnRequest(drone.transform.position, Vector3.left, drone.gameObject,
                    CombatFaction.Enemy, drone.Gun, drone.Stats);
                Assert.AreEqual(2f, shot.Payload.Amount);
                Assert.AreEqual(3f, shot.Lifetime);
                Assert.AreEqual(1f, rule.Weapon.Damage);
                Assert.AreEqual(2f, rule.Weapon.ProjectileLifetime);
                yield return null;
            }
            finally
            {
                Object.Destroy(stage);
                Object.Destroy(grid);
                Object.Destroy(hazards);
                Object.Destroy(profile);
            }
        }
    }
}
#endif
