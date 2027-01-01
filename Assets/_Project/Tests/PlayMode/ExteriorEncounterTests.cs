#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using SphereCorridor.Combat;
using SphereCorridor.Corridor;
using SphereCorridor.Corridor.Grid;
using SphereCorridor.Enemies;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace SphereCorridor.Tests.PlayMode
{
    public sealed class ExteriorEncounterTests
    {
        [UnityTest]
        public IEnumerator RaiderCrossesTheSegmentAndLeavesOnlyBeyondTheCamera()
        {
            const string root = "Assets/_Project/Definitions/";
            var run = AssetDatabase.LoadAssetAtPath<CorridorRunDefinition>(root + "Generation/StandardRun.asset");
            var health = AssetDatabase.LoadAssetAtPath<HealthDefinition>(root + "Combat/PlayerHealth.asset");
            float scale = Time.timeScale;
            Time.timeScale = 1;
            try
            {
                foreach (int seed in new[] { 28, 85 })
                {
                    var first = run.GeneratePlayable(16, 1, seed).Ordinary(1);
                    var grid = first.CreateBlueprint();
                    var stage = new GameObject("Raider range");
                    try
                    {
                        stage.transform.position = Vector3.up * 900;
                        var assembler = stage.AddComponent<GridSegmentAssembler>();
                        Assert.IsTrue(assembler.ConfigureAndBuild(grid));
                        var drone = assembler.Exterior;
                        Assert.IsTrue(drone.IsFlyby);
                        Assert.IsNull(drone.Station);
                        var sensor = new GameObject("Pilot");
                        sensor.transform.SetParent(stage.transform, false);
                        var player = sensor.AddComponent<Health>();
                        player.Configure(health);
                        var camera = new GameObject("Flyby view").AddComponent<Camera>();
                        camera.transform.SetParent(stage.transform, false);
                        camera.transform.localPosition = new Vector3(0, 40, 0);
                        camera.orthographic = true;
                        camera.orthographicSize = 30;
                        camera.aspect = 1;
                        camera.transform.rotation = Quaternion.Euler(90, 0, 0);
                        camera.cullingMask = 0;
                        sensor.transform.localPosition = new Vector3(-21, .6f, 0);
                        assembler.BindEncounter(player, camera);
                        yield return new WaitForFixedUpdate();
                        Assert.AreEqual(0, drone.Shots);
                        sensor.transform.localPosition = new Vector3(-19, .6f, 0);
                        yield return new WaitForFixedUpdate();
                        Assert.AreEqual(1, drone.Shots);
                        Assert.IsFalse(drone.Alert);
                        Assert.IsNull(drone.GetComponent<LineRenderer>());
                        Assert.AreEqual(20f, drone.Muzzle.x, .01f);
                        sensor.transform.localPosition = new Vector3(18f, .6f, 0);
                        for (int i = 0; i < 500 && drone.Phase == StrafePhase.Firing; ++i)
                        {
                            float prev = drone.Muzzle.x;
                            yield return new WaitForFixedUpdate();
                            Assert.Less(drone.Muzzle.x, prev);
                        }
                        Assert.AreEqual(StrafePhase.Departed, drone.Phase);
                        Assert.Greater(drone.Shots, 60);
                        Assert.Greater(drone.Entered, 0);
                        Assert.Greater(drone.Intercepted, 0);
                        int count = drone.Shots;
                        yield return new WaitForSeconds(.3f);
                        Assert.AreEqual(count, drone.Shots);
                        var hull = drone.GetComponentInChildren<Health>();
                        Assert.IsNotNull(hull);
                        Assert.IsNotNull(hull.GetComponentInChildren<MeshRenderer>());
                        camera.transform.position += Vector3.right * 70;
                        yield return new WaitForSeconds(.15f);
                        Assert.IsFalse(hull.gameObject.activeSelf);
                    }
                    finally
                    {
                        stage.SetActive(false);
                        Object.Destroy(stage);
                        Object.Destroy(grid);
                    }
                    yield return null;
                }
            }
            finally { Time.timeScale = scale; }
        }

        [UnityTest]
        public IEnumerator ProjectilesEnterBothSidesAndSolidCoverStillStopsThem()
        {
            const string root = "Assets/_Project/Definitions/";
            var run = AssetDatabase.LoadAssetAtPath<CorridorRunDefinition>(root + "Generation/StandardRun.asset");
            var health = AssetDatabase.LoadAssetAtPath<HealthDefinition>(root + "Combat/PlayerHealth.asset");
            float scale = Time.timeScale;
            Time.timeScale = 1;
            try
            {
                foreach (int seed in new[] { 8, 10, 19, 53 })
                {
                    var grid = run.GeneratePlayable(14, 1, seed).Ordinary(1).CreateBlueprint();
                    var stage = new GameObject("Exterior range");
                    try
                    {
                        stage.transform.position = Vector3.up * 900;
                        stage.transform.rotation = Quaternion.Euler(0, 27, 0);
                        var assembler = stage.AddComponent<GridSegmentAssembler>();
                        Assert.IsTrue(assembler.ConfigureAndBuild(grid));
                        var drone = assembler.Exterior;
                        Assert.IsNotNull(drone);
                        Assert.IsNotNull(drone.GetComponentInChildren<MeshRenderer>());
                        Assert.AreEqual(seed == 8 || seed == 19 ? -1 : 1, drone.Side);
                        Assert.Less(Vector3.Dot(drone.Direction, drone.transform.forward * drone.Side), -.9f);
                        var sensor = new GameObject("Pilot");
                        sensor.transform.SetParent(stage.transform, false);
                        var player = sensor.AddComponent<Health>();
                        player.Configure(health);
                        sensor.transform.position = drone.transform.TransformPoint(new Vector3(-10, .6f, -6 * drone.Side));
                        var camera = new GameObject("Test view").AddComponent<Camera>();
                        camera.transform.SetParent(stage.transform, false);
                        camera.transform.position = drone.transform.position + 12 * Vector3.up;
                        camera.transform.rotation = Quaternion.Euler(90, 0, 0);
                        camera.cullingMask = 0;
                        assembler.BindEncounter(player, camera);
                        Health Receiver(float offset)
                        {
                            var target = GameObject.CreatePrimitive(PrimitiveType.Cube);
                            target.transform.SetParent(stage.transform, false);
                            target.transform.localScale = new Vector3(.52f, .95f, .35f);
                            target.transform.position = drone.transform.TransformPoint(
                                new Vector3(offset + drone.Slope * 2.29f, .6f, -2f * drone.Side));
                            var hp = target.AddComponent<Health>();
                            hp.Configure(health);
                            return hp;
                        }
                        var exposed = Receiver(0);
                        var behindWall = Receiver(1.34f);
                        Physics.SyncTransforms();
                        camera.enabled = false;
                        yield return new WaitForSeconds(.1f);
                        Assert.AreEqual(StrafePhase.Waiting, drone.Phase);
                        camera.enabled = true;
                        yield return new WaitForSeconds(.42f);
                        Assert.AreEqual(StrafePhase.Warning, drone.Phase);
                        Assert.AreEqual(0, drone.Shots);
                        yield return new WaitForSeconds(1.6f);
                        Assert.AreEqual(11, drone.Shots);
                        Assert.Greater(drone.Entered, 0);
                        Assert.Greater(drone.Intercepted, 0);
                        Assert.AreEqual(drone.Shots, drone.Entered + drone.Intercepted);
                        Assert.Less(exposed.CurrentHealth, exposed.MaximumHealth);
                        Assert.AreEqual(behindWall.MaximumHealth, behindWall.CurrentHealth);
                        player.Revive(1);
                        yield return new WaitForFixedUpdate();
                        Assert.AreEqual(0, drone.ActiveShots);
                        Assert.AreEqual(StrafePhase.Waiting, drone.Phase);
                    }
                    finally
                    {
                        stage.SetActive(false);
                        Object.Destroy(stage);
                        Object.Destroy(grid);
                    }
                    yield return null;
                }
            }
            finally { Time.timeScale = scale; }
        }
    }
}
#endif
