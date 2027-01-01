using System.Collections;
using System.Linq;
using System.Text.RegularExpressions;
using IngameDebugConsole;
using NUnit.Framework;
using SphereCorridor.Combat;
using SphereCorridor.Corridor;
using SphereCorridor.Diagnostics;
using SphereCorridor.Foundation;
using SphereCorridor.Movement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SphereCorridor.Tests.PlayMode
{
    public sealed class DevelopmentConsoleTests
    {
        private Scene bootstrap;
        private Scene current;
        private float originalScale;
        private bool ownsBootstrap;
        private Keyboard keyboard;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            originalScale = Time.timeScale;
            ownsBootstrap = GameBootstrap.Instance == null && DebugLogManager.Instance == null;
            if (ownsBootstrap)
            {
                yield return SceneManager.LoadSceneAsync(SceneIds.BootstrapPath, LoadSceneMode.Additive);
                bootstrap = SceneManager.GetSceneByPath(SceneIds.BootstrapPath);
            }
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            var console = DebugLogManager.Instance;
            if (console != null && console.IsLogWindowVisible)
            {
                console.HideLogWindow();
            }
            if (keyboard != null && keyboard.added)
            {
                InputSystem.RemoveDevice(keyboard);
            }
            Time.timeScale = originalScale;
            if (current.isLoaded)
            {
                yield return SceneManager.UnloadSceneAsync(current);
            }
            if (ownsBootstrap)
            {
                if (console != null)
                {
                    Object.Destroy(console.gameObject);
                }
                if (GameBootstrap.Instance != null)
                {
                    Object.Destroy(GameBootstrap.Instance.gameObject);
                }
                if (bootstrap.isLoaded)
                {
                    yield return SceneManager.UnloadSceneAsync(bootstrap);
                }
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator ConsoleSurvivesSceneChangesAndRestoresPause()
        {
            var console = DebugLogManager.Instance;
            Assert.That(console, Is.Not.Null);
            Assert.That(console.IsLogWindowVisible, Is.False);
            yield return Load(SceneIds.MainMenuPath);
            Time.timeScale = 0f;
            keyboard = InputSystem.AddDevice<Keyboard>();
            yield return Toggle();
            Assert.That(console.IsLogWindowVisible, Is.True);
            Command("game.info", "Unity ");
            Command("run.info", "No active run");
            Command("pool.status", "No active run");
            yield return Toggle();
            Assert.That(console.IsLogWindowVisible, Is.False);
            Assert.That(Time.timeScale, Is.Zero);

            Time.timeScale = 0.5f;
            yield return SceneManager.UnloadSceneAsync(current);
            yield return Load(SceneIds.GameplayPath);
            Assert.That(DebugLogManager.Instance, Is.SameAs(console));
            var level = current.GetRootGameObjects().Single(root => root.name == "Level");
            var motor = level.GetComponentInChildren<PlayerMovementMotor>();
            var reader = motor.GetComponent<PlayerInputReader>();
            var weapon = motor.GetComponent<PlayerWeaponController>();
            var stream = level.GetComponentInChildren<CorridorSegmentStreamer>();
            int created = stream.CreatedSegmentCount;
            int shots = weapon.ShotsFired;
            Vector3 position = motor.transform.position;
            console.ShowLogWindow();
            Assert.That(Time.timeScale, Is.Zero);
            Assert.That(reader.IsSuspended, Is.True);
            Command("run.info", @"Seed 2201[\s\S]*Graph 18 nodes \| 18 edges");
            Command("fork.status", "Split pending.*drop");
            Command("arena.status", "Outside arena");
            Command("arena.approach", "No upcoming arena");
            Command("run.plan", "A  launch_bay.*traversal_001.*traversal_013.*arrival_bay");
            Command("run.segment 1", "Traversal 1.*Risk 8/8");
            Command("wall.probe", "firing_window.*straight IN PASS OUT STOP");
            Command("drone.status", "No exterior drone");
            Command("balance.show vespa", "vespa L11.*risk 4.*unlock L14");
            Command("campaign.plan 6 1 balanced 2201", "Plan .*6 stages.*balanced");
            Command("campaign.stage 5", "05 .*traversal.*BOSS");
            Command("campaign.play 7", "Course unchanged");
            Command("campaign.plan 0 1 calm 2201", "Plan unchanged");
            Command("campaign.status", "6 stages.*balanced");
            Command("run.start 0 1 3", "Course unchanged");
            Assert.That(stream.CreatedSegmentCount, Is.EqualTo(created));
            Command("corridor.status", "Active 3");
            Command("player.status", "Grounded");
            Command("combat.status", "Integrity");
            Command("player.lives 2", "Lives 2");
            Command("player.lives 3", "Lives 3");
            Command("damage.bonus 2 10", "Next shot 3");
            Command("damage.percent 100 10", "Next shot 6");
            Command("damage.clear", "Next shot 1");
            Command("pool.status", "Total 12.*Prewarm 12.*Max retained 32.*Created after prewarm 0");
            Command("input.status", "Devices");
            AppLog.Info("Tests", "console-log-probe");
            yield return null;
            yield return null;
            Assert.That(console.GetAllLogs().Split(new[] { "console-log-probe" },
                System.StringSplitOptions.None).Length, Is.EqualTo(2));
            Assert.That(weapon.ShotsFired, Is.EqualTo(shots));
            Assert.That(motor.transform.position, Is.EqualTo(position));
            Assert.That(stream.CreatedSegmentCount, Is.EqualTo(created));
            console.HideLogWindow();
            Assert.That(Time.timeScale, Is.EqualTo(0.5f));
            Assert.That(reader.IsSuspended, Is.False);
            Assert.That(stream.enabled, Is.True);
            yield return SceneManager.UnloadSceneAsync(current);
            yield return Load(SceneIds.MainMenuPath);
            Assert.That(DebugLogManager.Instance, Is.SameAs(console));
            Command("corridor.status", "No active run");
            Command("pool.status", "No active run");
        }

#if UNITY_EDITOR || DEBUG
        [UnityTest]
        public IEnumerator PulseCommandsValidateAndReset()
        {
            yield return Load(SceneIds.GameplayPath);
            Command("vfx.status", "VFX off");
            Command("vfx.shot sonic 3", "Sonic P3.*32 m/s");
            Command("vfx.speed 24", "Sonic P3.*24 m/s");
            Command("vfx.shot bolt 4", "Setting unchanged");
            Command("vfx.status", "Sonic P3.*24 m/s");
            Command("vfx.shot bolt 2", "Bolt P2.*48 m/s");
            Command("vfx.off", "VFX off");
        }

        [UnityTest]
        public IEnumerator HazardHelpCanBeOverriddenWithoutChangingCourse()
        {
            yield return Load(SceneIds.GameplayPath);
            var level = current.GetRootGameObjects().Single(root => root.name == "Level");
            var stream = level.GetComponentInChildren<CorridorSegmentStreamer>();
            var identity = stream.RunIdentity;
            var expected = stream.RunDefinition.Campaign.CreateIndicators(stream.RunTier);
            Command("hazard.hints status", "auto");
            Command("hazard.hints on", "warnings on.*timers on");
            Assert.IsTrue(stream.Indicators.Warnings && stream.Indicators.Timers);
            Command("hazard.hints timers", "warnings off.*timers on");
            Command("hazard.hints warnings", "warnings on.*timers off");
            Command("hazard.hints animations", "warnings off.*timers off.*animations on");
            Assert.IsTrue(stream.Indicators.Animations);
            Command("hazard.hints off", "warnings off.*timers off");
            Assert.IsFalse(stream.Indicators.Warnings || stream.Indicators.Timers || stream.Indicators.Animations);
            Command("hazard.hints auto", "auto");
            Assert.AreEqual(expected.Status, stream.Indicators.Status);
            Assert.AreEqual(identity, stream.RunIdentity);
        }

        [UnityTest]
        public IEnumerator StackedBonusesUseOneChargePerVolleyThenReturnToPlasma()
        {
            yield return Load(SceneIds.GameplayPath);
            var level = current.GetRootGameObjects().Single(root => root.name == "Level");
            var weapon = level.GetComponentInChildren<PlayerWeaponController>();
            var bag = weapon.GetComponent<RunBonuses>().Inventory;
            Command("bonus.give laser", "Laser");
            Command("bonus.give spread", "Tiro obliquo");
            Command("bonus.status", "KeepRemaining");
            Assert.IsTrue(weapon.ActiveWeapon.IsBeam);
            int count = (int)bag.Get(SphereCorridor.Progression.BonusKind.Laser);
            int fan = (int)bag.Get(SphereCorridor.Progression.BonusKind.Spread);
            for (int i = 0; i < count; i++) weapon.SendMessage("FireOneShot", SendMessageOptions.RequireReceiver);
            Assert.AreEqual(0, bag.Get(SphereCorridor.Progression.BonusKind.Laser));
            Assert.AreEqual(Mathf.Max(0, fan - count), bag.Get(SphereCorridor.Progression.BonusKind.Spread));
            Assert.AreSame(weapon.Definition, weapon.ActiveWeapon);
        }

        [UnityTest]
        public IEnumerator SpreadAddsTwoShotsAndIsScopedToGameplay()
        {
            yield return Load(SceneIds.MainMenuPath);
            Command("weapon.spread on", "No active run");
            yield return SceneManager.UnloadSceneAsync(current);
            yield return Load(SceneIds.GameplayPath);
            var level = current.GetRootGameObjects().Single(root => root.name == "Level");
            var weapon = level.GetComponentInChildren<PlayerWeaponController>();
            var pool = (ProjectilePoolFactory)weapon.Factory;
            var console = DebugLogManager.Instance;
            int before = weapon.ShotsFired;
            int initial = pool.CountActive;
            console.ShowLogWindow();
            Command("weapon.spread status", "Spread OFF");
            Command("weapon.spread 30", "Spread ON.*30 degrees");
            Command("weapon.spread 90", "Setting unchanged");
            Assert.That(weapon.DebugSpreadDegrees, Is.EqualTo(30));
            Command("weapon.spread on", "Spread ON.*45 degrees");
            Command("weapon.spread on", "Spread ON.*45 degrees");
            Assert.That(weapon.ShotsFired, Is.EqualTo(before));
            console.HideLogWindow();

            // Work in the same frame, before the next physics step.
            weapon.SendMessage("FireOneShot", SendMessageOptions.RequireReceiver);
            Assert.That(weapon.ShotsFired, Is.EqualTo(before + 1));
            Assert.That(weapon.DebugSideShots, Is.EqualTo(2));
            Assert.That(pool.CountActive, Is.EqualTo(initial + 3));
            Command("combat.status", "Side shots 2");
            Command("weapon.spread off", "Spread OFF");
            weapon.SendMessage("FireOneShot", SendMessageOptions.RequireReceiver);
            Assert.That(pool.CountActive, Is.EqualTo(initial + 4));
            Assert.That(weapon.DebugSideShots, Is.EqualTo(2));

            Command("weapon.spread on", "Spread ON");
            yield return SceneManager.UnloadSceneAsync(current);
            yield return Load(SceneIds.GameplayPath);
            Command("weapon.spread status", "Spread OFF.*Side shots 0");
        }
#endif

        private IEnumerator Toggle()
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.F12));
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
        }

        private IEnumerator Load(string path)
        {
            yield return SceneManager.LoadSceneAsync(path, LoadSceneMode.Additive);
            current = SceneManager.GetSceneByPath(path);
            yield return null;
        }

        private static void Command(string name, string expected)
        {
            LogAssert.Expect(LogType.Log, new Regex("Returned: .*(" + expected + ")"));
            DebugLogConsole.ExecuteCommand(name);
        }
    }
}
