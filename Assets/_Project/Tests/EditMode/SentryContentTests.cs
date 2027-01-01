using NUnit.Framework;
using SphereCorridor.Combat;
using SphereCorridor.Corridor.Grid;
using UnityEditor;
using UnityEngine;

namespace SphereCorridor.Tests.EditMode
{
    public sealed class SentryContentTests
    {
        [Test]
        public void DroneHasOneRiskCostAcrossTwoCells()
        {
            const string root = "Assets/_Project/";
            var grid = AssetDatabase.LoadAssetAtPath<SegmentBlueprintDefinition>(
                root + "Definitions/Segments/SentryRangeGrid.asset");
            Assert.That(grid.IsValid(out string reason), Is.True, reason);
            var entry = grid.GetContentCell(11, 2).Definition;
            Assert.That(entry.FootprintWidthCells, Is.EqualTo(2));
            Assert.That(grid.GetContentCell(11, 3).Definition, Is.Null);
            Assert.That(grid.GetContentRisk(out int tier), Is.EqualTo(3f));
            Assert.That(tier, Is.EqualTo(1));
            Assert.That(entry.Pressure.Combat, Is.Positive);
            Assert.That(entry.HealthDefinition.Faction, Is.EqualTo(CombatFaction.Enemy));
            Assert.That(entry.Sentry.Weapon.ProjectileSpeed, Is.EqualTo(11f));
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(root + "Art/Models/Enemies/SentryDrone.fbx");
            Assert.That(model.GetComponentsInChildren<Collider>(true), Is.Empty);
            var size = model.GetComponentInChildren<MeshFilter>().sharedMesh.bounds.size;
            Assert.That(Vector3.Distance(size, entry.LocalScale), Is.LessThan(0.04f));
        }
    }
}
