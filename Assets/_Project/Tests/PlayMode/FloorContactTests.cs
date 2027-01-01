#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using SphereCorridor.Combat;
using SphereCorridor.Corridor;
using SphereCorridor.Corridor.Grid;
using SphereCorridor.Enemies;
using SphereCorridor.Foundation;
using SphereCorridor.Movement;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using SphereCorridor.Corridor.Generation;
using UnityEngine.TestTools;

namespace SphereCorridor.Tests.PlayMode
{
    public sealed class FloorContactTests
    {
        private Scene scene;
        private FieldInfo transfer;
        private float original;
        private MovementLabRespawner run;
        private PlayerMovementMotor motor;
        private Health hull;
        private Rigidbody body;
        private GameObject level;
        private Gamepad pad;

        private void Buttons(bool interact = false, bool fire = false)
        {
            if (pad == null) pad = InputSystem.AddDevice<Gamepad>();
            var state = new GamepadState();
            if (interact) state = state.WithButton(GamepadButton.East);
            if (fire) state = state.WithButton(GamepadButton.West);
            InputSystem.QueueStateEvent(pad, state);
            InputSystem.Update();
        }

        private IEnumerator Load(int seed, int levelNumber = 9)
        {
            original = Time.timeScale;
            Time.timeScale = 1f;
            var settings = AssetDatabase.LoadAssetAtPath<CorridorRunDefinition>(
                "Assets/_Project/Definitions/Generation/StandardRun.asset");
            transfer = typeof(GameBootstrap).GetField("pendingCourse", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.That(transfer.GetValue(null), Is.Null);
            transfer.SetValue(null, settings.GeneratePlayable(levelNumber, 1, seed));
            yield return SceneManager.LoadSceneAsync(SceneIds.GameplayPath, LoadSceneMode.Additive);
            scene = SceneManager.GetSceneByPath(SceneIds.GameplayPath);
            yield return null;
            level = scene.GetRootGameObjects().Single(o => o.name == "Level");
            run = level.GetComponentInChildren<MovementLabRespawner>();
            motor = run.GetComponent<PlayerMovementMotor>();
            hull = run.GetComponent<Health>();
            body = run.GetComponent<Rigidbody>();
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if (pad != null && pad.added) InputSystem.RemoveDevice(pad);
            transfer?.SetValue(null, null);
            if (scene.IsValid() && scene.isLoaded) yield return SceneManager.UnloadSceneAsync(scene);
            Time.timeScale = original;
        }

        [UnityTest]
        public IEnumerator ChangingDisplayDoesNotResetAnActiveFence()
        {
            yield return Load(9, 30);
            StringAssert.Contains("Approaching", run.ApproachTile("pulse_fence"));
            var device = level.GetComponentsInChildren<DeckMechanism>().Single(d =>
                d.Kind == Mechanism.PulseFence && d.GetComponentInParent<CorridorSegmentInstance>().SequenceNumber == 1);
            body.constraints = RigidbodyConstraints.FreezeAll;
            var display = level.GetComponentInChildren<CorridorSegmentStreamer>().Indicators;
            display.SetMode("off");
            for (int i = 0; i < 140 && !device.Live; ++i) yield return new WaitForFixedUpdate();
            Assert.IsTrue(device.Live);
            string clock = device.Clock;
            Assert.IsNotNull(clock);
            display.SetMode("on");
            Assert.AreEqual(clock, device.Clock);
            Assert.IsTrue(device.GetComponent<BoxCollider>().enabled);
            for (int i = 0; i < 140 && device.Live; ++i) yield return new WaitForFixedUpdate();
            Assert.IsFalse(device.Live);
        }

        [UnityTest]
        public IEnumerator FenceRequiresGroundContactAndStaysOpen()
        {
            yield return Load(56, 24);
            StringAssert.Contains("Approaching", run.ApproachTile("switch_fence"));
            var device = level.GetComponentsInChildren<DeckMechanism>().Single(d =>
                d.Kind == Mechanism.SwitchFence && d.GetComponentInParent<CorridorSegmentInstance>().SequenceNumber == 1);
            float[] heights = { 2f, .6f, 2f };
            for (int step = 0; step < heights.Length; ++step)
            {
                body.position = device.transform.TransformPoint(new Vector3(-2, heights[step], 0));
                body.linearVelocity = Vector3.zero;
                Physics.SyncTransforms();
                yield return new WaitForFixedUpdate();
                Assert.AreEqual(step != 0, device.Disabled);
                Assert.AreEqual(step == 0, device.Live);
            }
            Assert.IsTrue(device.Disabled);
            Assert.IsFalse(device.GetComponent<BoxCollider>().enabled);
        }

        [UnityTest]
        public IEnumerator PhaseTileRestoresItsPhysicalSupportAfterAGap()
        {
            yield return Load(199, 24);
            var panel = Panel(FloorEffect.Phase);
            var box = panel.GetComponent<BoxCollider>();
            Assert.IsNotNull(box);
            body.position = panel.transform.position + new Vector3(-7f, .6f, 0);
            body.constraints = RigidbodyConstraints.FreezeAll;
            Physics.SyncTransforms();
            for (int i = 0; i < 160 && !panel.Collapsed; i++) yield return new WaitForFixedUpdate();
            Assert.IsTrue(panel.Collapsed);
            Assert.IsFalse(box.enabled);
            for (int i = 0; i < 160 && panel.Collapsed; i++) yield return new WaitForFixedUpdate();
            Assert.IsFalse(panel.Collapsed);
            Assert.IsTrue(box.enabled);
        }

        [UnityTest]
        public IEnumerator RollingCrusherIgnoresOtherHealthAndKillsTheBoundPlayer()
        {
            yield return Load(44, 35);
            StringAssert.Contains("Approaching", run.ApproachTile("rolling_crusher"));
            var device = level.GetComponentsInChildren<DeckMechanism>().Single(d =>
                d.Kind == Mechanism.Roller && d.GetComponentInParent<CorridorSegmentInstance>().SequenceNumber == 1);
            var witness = new GameObject("Bystander");
            witness.transform.SetParent(device.transform, false);
            witness.transform.localPosition = Vector3.up * .6f;
            witness.AddComponent<SphereCollider>().isTrigger = true;
            var other = witness.AddComponent<Health>();
            other.Configure(AssetDatabase.LoadAssetAtPath<HealthDefinition>(
                "Assets/_Project/Definitions/Combat/PlayerHealth.asset"));
            float before = other.CurrentHealth;
            body.constraints = RigidbodyConstraints.FreezeAll;
            body.position = witness.transform.position;
            Physics.SyncTransforms();
            bool killed = false;
            hull.Died += _ => killed = true;
            for (int i = 0; i < 30; i++) yield return new WaitForFixedUpdate();
            Assert.IsFalse(killed);
            for (int i = 0; i < 180 && !killed; i++) yield return new WaitForFixedUpdate();
            Assert.IsTrue(killed);
            Assert.AreEqual(before, other.CurrentHealth);
        }

        private IEnumerator Dock(int levelNumber, int seed)
        {
            yield return Load(seed, levelNumber);
            var outcome = run.ApproachStation();
            StringAssert.Contains("Interact", outcome);
            for (int i = 0; i < 80; i++)
            {
                yield return new WaitForFixedUpdate();
                if (motor.Station != null && motor.Station.InRange(body.position, motor.IsGrounded)) break;
            }
            Assert.IsNotNull(motor.Station);
            Assert.IsFalse(motor.Docked);
            Buttons(interact: true);
            yield return new WaitForFixedUpdate();
            Buttons();
            for (int i = 0; i < 40 && motor.Docked && motor.Station.Cycle.State == StationState.Aligning; i++)
                yield return new WaitForFixedUpdate();
            Assert.IsTrue(motor.Docked);
            Assert.AreEqual(StationState.Covered, motor.Station.Cycle.State);
        }

        [UnityTest]
        public IEnumerator FixedMountCoversAndReleasesIntoTheLane()
        {
            yield return Dock(18, 39);
            var port = motor.Station;
            var gate = port.GetComponentInParent<BoundaryOpening>();
            Assert.IsFalse(gate.Admits(-port.Axis));
            Assert.IsFalse(gate.Admits(port.Axis));
            var mount = Muzzle();
            Assert.Greater(Vector3.Dot(mount.forward, port.Axis), .99f);
            float x = body.position.x;
            float hp = hull.CurrentHealth;
            yield return new WaitForSeconds(1.95f);
            Assert.AreEqual(x, body.position.x, .03f);
            Assert.AreEqual(hp, hull.CurrentHealth);
            Assert.AreEqual(0, port.Shots);
            Buttons(interact: true);
            yield return new WaitForFixedUpdate();
            Buttons();
            yield return new WaitForSeconds(.32f);
            Assert.IsFalse(motor.Docked);
            Assert.AreEqual(StationExit.Disengaged, port.Cycle.Result);
            Assert.IsTrue(gate.Admits(-port.Axis));
            Assert.IsFalse(gate.Admits(port.Axis));
            Assert.Greater(Vector3.Dot(mount.forward, Vector3.right), .99f);
            Assert.IsTrue(hull.IsProtected);
            Assert.IsFalse(hull.HasSpawnProtection);
        }

        private Transform Muzzle() =>
            body.transform.Find("Equipment Ring/Pulse Emitter/Plasma Muzzle");

        [UnityTest]
        public IEnumerator RailMovesAndTheRealBeamCanStopVespa()
        {
            yield return Dock(24, 32);
            var port = motor.Station;
            var drone = port.GetComponent<ExteriorDrone>();
            float start = body.position.x;
            yield return new WaitForSeconds(.45f);
            Assert.Greater(body.position.x, start + .05f);
            Assert.AreEqual(0f, Vector3.Dot(Vector3.right, port.Axis), .001f);
            Buttons(fire: true);
            for (int i = 0; i < 165 && !drone.Destroyed; i++) yield return new WaitForFixedUpdate();
            Buttons();
            Assert.Greater(port.Shots, 0);
            Assert.IsTrue(drone.Destroyed);
            yield return new WaitForSeconds(.4f);
            Assert.IsFalse(motor.Docked);
            Assert.AreEqual(StationExit.Neutralised, port.Cycle.Result);
        }

        [UnityTest]
        public IEnumerator BroadsideUsesAChargeAtTheWindowWithoutDocking()
        {
            yield return Load(24, 26);
            run.GiveBonus("broadside");
            const Progression.BonusKind kind = Progression.BonusKind.Broadside;
            Assert.AreEqual(5f, run.Bonuses.Inventory.Get(kind));
            StringAssert.Contains("Exterior approach", run.ApproachExterior());
            var drone = level.GetComponentsInChildren<ExteriorDrone>().Single(d =>
                d.GetComponentInParent<CorridorSegmentInstance>().SequenceNumber == 1);
            Buttons(fire: true);
            for (int i = 0; i < 130 && !drone.Destroyed; ++i)
            {
                yield return new WaitForFixedUpdate();
                Assert.IsFalse(motor.Docked);
            }
            Buttons();
            Assert.IsTrue(drone.Destroyed);
            Assert.AreEqual(1, drone.Station.Shots);
            Assert.AreEqual(4f, run.Bonuses.Inventory.Get(kind));
            Assert.IsFalse(drone.GetComponentInParent<BoundaryOpening>().Admits(drone.Station.Axis));
        }

        [UnityTest]
        public IEnumerator DeathUnhooksTheRingAndCancelsTheGateOverride()
        {
            yield return Dock(24, 91);
            var port = motor.Station;
            Assert.IsTrue(hull.ForceDeath(null, CombatFaction.Environment, null));
            for (int i = 0; i < 4; ++i) yield return new WaitForFixedUpdate();
            Assert.IsFalse(motor.Docked);
            Assert.AreEqual(StationExit.Interrupted, port.Cycle.Result);
            Assert.IsTrue(port.GetComponentInParent<BoundaryOpening>().Admits(-port.Axis));
            Assert.AreEqual(0, port.GetComponent<ExteriorDrone>().ActiveShots);
        }

        private FloorPanel Panel(FloorEffect effect) =>
            level.GetComponentsInChildren<FloorPanel>().Where(p => p.Tile.Effect == effect &&
                p.GetComponentInParent<CorridorSegmentInstance>().SequenceNumber == 1)
                .OrderBy(p => p.transform.position.x).First();

        private void Stand(FloorPanel panel, float height = .6f)
        {
            body.position = panel.transform.position + Vector3.up * height;
            body.linearVelocity = Vector3.zero;
        }

        [UnityTest]
        public IEnumerator CurvedPanelsHaveSeparateSupportAndTheGapHasNone()
        {
            yield return Load(15, 20);
            var stream = level.GetComponentInChildren<CorridorSegmentStreamer>();
            Assert.That(stream.Split, Is.Null);
            StringAssert.Contains("Approaching", stream.ApproachReturn(true));
            yield return new WaitForFixedUpdate();
            var route = stream.Route;
            var grid = stream.LiveSegments.Single(s => s.SequenceNumber == route.BendIndex)
                .GetComponent<GridSegmentAssembler>();
            var road = route.Bend;
            var tiles = grid.GetComponentsInChildren<FloorPanel>();
            Assert.That(tiles.Length, Is.GreaterThan(0));
            foreach (var tile in tiles)
            {
                var support = tile.GetComponent<MeshCollider>();
                Assert.That(tile.GetComponentsInChildren<MeshFilter>()
                    .Count(m => m.sharedMesh == support.sharedMesh), Is.EqualTo(1));
                Assert.That(support.sharedMesh.vertexCount, Is.EqualTo(6));
            }
            var deck = grid.GetComponentsInChildren<MeshCollider>();
            foreach (var h in route.Ordinary(route.BendIndex).Placements)
            {
                if (!(h.Rule.Source is FloorTileDefinition floor)) continue;
                foreach (float dx in new[] { -.75f, 0f, .75f })
                {
                    float x = road.Centre(h.Column) + dx;
                    var ray = new Ray(new Vector3(stream.BendStart + x, .5f, road.LaneZ(x, h.Lane)), Vector3.down);
                    var hits = deck.Where(d => d.Raycast(ray, out _, .6f)).ToArray();
                    Assert.That(hits.Length, Is.EqualTo(floor.IsWalkable ? 1 : 0));
                    if (floor.IsWalkable)
                        Assert.That(hits[0].GetComponent<FloorPanel>().Tile, Is.SameAs(floor));
                }
            }
            var ice = tiles.Single(p => p.Tile.Effect == FloorEffect.Slippery);
            Stand(ice);
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(ice.Grip, motor.Grip);
        }

        [UnityTest]
        public IEnumerator BrakeReducesSpeedOnceThenReleases()
        {
            yield return Load(14, 15);
            var plate = Panel(FloorEffect.Brake);
            Stand(plate);
            body.linearVelocity = Vector3.right * 7f;
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(.4f, motor.ForwardFactor, .001f);
            Assert.Less(motor.CurrentSpeed, 4f);
            Assert.AreEqual(1f, motor.Grip);
            yield return new WaitForSeconds(plate.Duration + .1f);
            Assert.AreEqual(1f, motor.ForwardFactor);
        }

        [UnityTest]
        public IEnumerator LauncherLeavesTheDeckWithoutJumpInput()
        {
            yield return Load(25, 16);
            var plate = Panel(FloorEffect.Launcher);
            Stand(plate);
            yield return new WaitForFixedUpdate();
            Assert.Greater(motor.VerticalSpeed, plate.LaunchSpeed - 1f);
            yield return new WaitForSeconds(.3f);
            Assert.Greater(body.position.y - plate.transform.position.y, 2f);
        }

        [UnityTest]
        public IEnumerator WebUsesHealthEffectsAndSurvivesOnlyForItsConfiguredWindow()
        {
            yield return Load(20, 15);
            var gun = AssetDatabase.LoadAssetAtPath<WeaponDefinition>("Assets/_Project/Definitions/Combat/WeaverWeapon.asset");
            var shot = new ProjectileSpawnRequest(body.position, Vector3.left, null, CombatFaction.Enemy, gun);
            var packet = new DamagePacket(shot.Payload, null, CombatFaction.Enemy, body.position, Vector3.left, gun.DamageType);
            Assert.IsTrue(run.DebugShield(2));
            hull.ApplyDamage(packet);
            yield return new WaitForSeconds(.15f);
            Assert.AreEqual(1f, motor.WebFactor);
            Assert.IsTrue(run.DebugShield(0));
            hull.ApplyDamage(packet);
            yield return new WaitForSeconds(gun.SlowTime * .5f);
            Assert.That(motor.WebFactor, Is.InRange(.3f, .7f));
            yield return new WaitForSeconds(gun.SlowTime * .5f + .08f);
            Assert.AreEqual(0f, motor.WebFactor);
            yield return new WaitForSeconds(gun.LockTime);
            Assert.AreEqual(1f, motor.WebFactor);
        }

        [UnityTest]
        public IEnumerator ElectricNeedsContactAndCannotRepeatWhileParked()
        {
            yield return Load(1);
            var tile = Panel(FloorEffect.Electric);
            float initial = hull.CurrentHealth;
            Stand(tile, 1.7f);
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(initial, hull.CurrentHealth);
            for (int tick = 0; tick < 42; tick++)
            {
                Stand(tile);
                yield return new WaitForFixedUpdate();
            }
            Assert.AreEqual(initial - tile.Tile.Damage, hull.CurrentHealth);
            Stand(tile, 1.7f);
            yield return new WaitForFixedUpdate();
            Stand(tile);
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(initial - 2 * tile.Tile.Damage, hull.CurrentHealth);
        }

        [UnityTest]
        public IEnumerator GripRecoversAndImpulseOccursOnlyOnEntry()
        {
            yield return Load(1);
            var ice = Panel(FloorEffect.Slippery);
            var boost = Panel(FloorEffect.Propulsion);
            Stand(ice);
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(ice.Tile.Grip, motor.Grip);
            Stand(boost);
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(1f, motor.Grip);
            Assert.Greater(motor.CurrentSpeed, 3f);
            Stand(boost);
            yield return new WaitForFixedUpdate();
            Assert.Less(motor.CurrentSpeed, 1f);
        }

        [UnityTest]
        public IEnumerator BrokenPanelRemovesOnlyItsOwnSupport()
        {
            yield return Load(1);
            var tile = Panel(FloorEffect.Fragile);
            Stand(tile);
            yield return new WaitForFixedUpdate();
            Assert.IsTrue(tile.Armed);
            Assert.IsTrue(tile.GetComponent<BoxCollider>().enabled);
            for (int i = 0; i < 40 && !tile.Collapsed; i++) yield return new WaitForFixedUpdate();
            Assert.IsTrue(tile.Collapsed);
            Assert.IsFalse(tile.GetComponent<BoxCollider>().enabled);
            Assert.IsTrue(Panel(FloorEffect.Propulsion).GetComponent<BoxCollider>().enabled);
        }

        [UnityTest]
        public IEnumerator DisruptorCannotDamageAnUnshieldedSphere()
        {
            yield return Load(5);
            float initial = hull.CurrentHealth;
            Assert.IsNull(hull.Shield);
            Stand(Panel(FloorEffect.Disruptor));
            yield return new WaitForFixedUpdate();
            Assert.IsTrue(hull.ShieldSuppressed);
            Assert.IsNull(hull.Shield);
            Assert.AreEqual(initial, hull.CurrentHealth);
        }

        [UnityTest]
        public IEnumerator DisruptorNeverRechargesAnEmptyShield()
        {
            yield return Load(5);
            float initial = hull.CurrentHealth;
            Assert.IsTrue(run.DebugShield(3));
            var type = AssetDatabase.LoadAssetAtPath<DamageTypeDefinition>(
                "Assets/_Project/Definitions/Combat/ElectricDamage.asset");
            hull.Shield.Absorb(type, 3f, out _);
            Assert.IsTrue(hull.Shield.IsDepleted);
            Stand(Panel(FloorEffect.Disruptor));
            yield return new WaitForFixedUpdate();
            Assert.IsTrue(hull.ShieldSuppressed);
            Assert.AreEqual(initial, hull.CurrentHealth);
            motor.enabled = false;
            body.constraints = RigidbodyConstraints.FreezeAll;
            yield return new WaitForSeconds(3.2f);
            Assert.IsFalse(hull.ShieldSuppressed);
            Assert.IsTrue(hull.Shield.IsDepleted);
        }

        [UnityTest]
        public IEnumerator FieldBypassesShieldThenRestoresExistingCharge()
        {
            yield return Load(5);
            Assert.IsTrue(run.DebugShield(3));
            Stand(Panel(FloorEffect.Disruptor));
            yield return new WaitForFixedUpdate();
            Assert.IsTrue(hull.ShieldSuppressed);
            var type = AssetDatabase.LoadAssetAtPath<DamageTypeDefinition>(
                "Assets/_Project/Definitions/Combat/ElectricDamage.asset");
            var hit = new DamagePacket(1, null, CombatFaction.Environment, body.position, Vector3.up, type);
            Assert.AreEqual(1f, hull.ApplyDamage(hit).HealthDamage);
            Assert.AreEqual(3f, hull.Shield.CurrentCapacity);
            motor.enabled = false;
            body.constraints = RigidbodyConstraints.FreezeAll;
            yield return new WaitForSeconds(3.2f);
            Assert.IsFalse(hull.ShieldSuppressed);
            Assert.AreEqual(0f, hull.ApplyDamage(hit).HealthDamage);
            Assert.AreEqual(2f, hull.Shield.CurrentCapacity);
        }

        [UnityTest]
        public IEnumerator UnselectedTrackerDoesNotEnterTheLiveCorridor() => ChooseTrackerBranch(0);

        [UnityTest]
        public IEnumerator SelectedTrackerBelongsToTheChosenSegment() => ChooseTrackerBranch(1);

        private IEnumerator ChooseTrackerBranch(int choice)
        {
            yield return Load(77, 22);
            var stream = level.GetComponentInChildren<CorridorSegmentStreamer>();
            var split = stream.Split;
            int next = split.ForkIndex + 1;
            StringAssert.Contains("Split ahead", stream.ApproachFork());
            Assert.AreEqual(next, stream.CreatedSegmentCount);
            body.position = new Vector3(split.CommitX - .18f, .6f, split.Side * choice * 2f);
            body.linearVelocity = Vector3.right * 7f;
            for (int tick = 0; tick < 300 && stream.CreatedSegmentCount <= next; ++tick)
                yield return new WaitForFixedUpdate();
            Assert.AreEqual(choice, split.Choice);
            var live = stream.LiveSegments.Single(s => s.SequenceNumber == next);
            Assert.AreEqual(choice, live.GetComponentsInChildren<SentryDrone>()
                .Count(unit => unit.Style == PatrolStyle.Hunt));
        }

        [UnityTest]
        public IEnumerator NoiseDrawsTrackerForwardBeforeAnyShot()
        {
            yield return Load(34, 22);
            var panel = Panel(FloorEffect.Alarm);
            var unit = panel.GetComponentInParent<CorridorSegmentInstance>().GetComponentInChildren<SentryDrone>();
            Assert.AreEqual(PatrolStyle.Hunt, unit.Style);
            Stand(panel);
            for (int i = 0; i < 7; i++) yield return new WaitForFixedUpdate();
            Assert.Greater(motor.AlarmRemaining, 0f);
            Assert.IsTrue(unit.Investigating);
            Assert.Less(unit.PursuitOffset, -.1f);
            Assert.GreaterOrEqual(unit.PursuitOffset, -4f);
            Assert.AreEqual(0, unit.ShotsFired);
            Assert.IsTrue(hull.ForceDeath(null, CombatFaction.Environment, null));
            Assert.AreEqual(0f, motor.AlarmRemaining);
        }

        [UnityTest]
        public IEnumerator AlarmPullsPatrolTowardNoiseWithoutAnyInstantShot()
        {
            yield return Load(5);
            var panel = Panel(FloorEffect.Alarm);
            Assert.IsNotNull(panel.GetComponent<AudioSource>().clip);
            var drone = panel.GetComponentInParent<CorridorSegmentInstance>().GetComponentInChildren<SentryDrone>();
            Assert.IsNotNull(drone);
            float start = drone.GetComponent<Rigidbody>().position.z;
            Stand(panel);
            for (int i = 0; i < 9; i++) yield return new WaitForFixedUpdate();
            Assert.Greater(motor.AlarmRemaining, 0);
            Assert.IsTrue(drone.Investigating);
            float end = drone.GetComponent<Rigidbody>().position.z;
            Assert.Less(Mathf.Abs(end - panel.transform.position.z), Mathf.Abs(start - panel.transform.position.z));
            Assert.AreEqual(0, drone.ShotsFired);
            Assert.IsTrue(hull.ForceDeath(null, CombatFaction.Environment, null));
            Assert.AreEqual(0f, motor.AlarmRemaining);
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(1f, motor.Grip);
        }
    }
}
#endif
