using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace EscapeCode.Tests
{
    /// <summary>
    /// Play-mode tests that load the real level scenes and drive ECHO through the gameplay code.
    /// They use a separate save profile so player progress is never touched.
    /// </summary>
    public class GameplayPlayModeTests
    {
        [UnitySetUp]
        public IEnumerator SetUp()
        {
            SaveManager.UseProfile("escapecode_playmode_tests.json", true);
            LocalizationManager.SetLanguage(Language.English, false);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            InputReader.OverrideMove = null;
            SecurityDrone.IgnorePlayer = false;
            Time.timeScale = 1f;
            SaveManager.UseProfile(SaveManager.DefaultFileName, false);
            yield return null;
        }

        static IEnumerator LoadLevel(int n)
        {
            GameManager.SkipNextIntro = false;
            SceneManager.LoadScene(SceneNames.Level(n));
            float t = 0f;
            while ((LevelManager.Instance == null || LevelManager.Instance.levelNumber != n) && t < 10f)
            {
                t += Time.unscaledDeltaTime;
                yield return null;
            }
            yield return null;
            Assert.IsNotNull(LevelManager.Instance, $"Level {n} did not load");
        }

        [UnityTest]
        public IEnumerator Level1_StartsWithIntroAndCompletesWithAutopilot()
        {
            yield return LoadLevel(1);
            var level = LevelManager.Instance;
            Assert.AreEqual(LevelState.Intro, level.State);
            level.BeginPlay();
            var result = new AutoPilotResult();
            yield return AutoPilot.Play(level, result, 60f);
            Assert.IsTrue(result.Completed, result.Error);
            Assert.IsTrue(SaveManager.IsCompleted(1));
            Assert.IsTrue(SaveManager.IsUnlocked(2));
        }

        [UnityTest]
        public IEnumerator Level2_CratePuzzleCompletes()
        {
            yield return LoadLevel(2);
            var level = LevelManager.Instance;
            level.BeginPlay();
            Assert.IsFalse(level.gates[0].IsOpen);
            var result = new AutoPilotResult();
            yield return AutoPilot.Play(level, result, 90f);
            Assert.IsTrue(result.Completed, result.Error);
            Assert.IsTrue(level.objectives.PlatesComplete);
        }

        [UnityTest]
        public IEnumerator Crate_CannotBePushedIntoAWall()
        {
            yield return LoadLevel(2);
            var level = LevelManager.Instance;
            level.BeginPlay();
            var crate = PushableCrate.All[0];
            var start = crate.Cell; // (7,4): three free tiles above the bottom wall
            for (int i = 1; i <= 3; i++)
            {
                Assert.IsTrue(crate.TryPush(Vector2Int.down), $"push {i}");
                yield return new WaitForSeconds(0.3f);
                Assert.AreEqual(start + Vector2Int.down * i, crate.Cell);
            }
            Assert.IsFalse(crate.TryPush(Vector2Int.down), "the bottom wall blocks the fourth push");
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(start + Vector2Int.down * 3, crate.Cell);
        }

        [UnityTest]
        public IEnumerator Gate_OpensWithCrateOnPlate_AndClosesWhenItLeaves()
        {
            yield return LoadLevel(2);
            var level = LevelManager.Instance;
            level.BeginPlay();
            var crate = PushableCrate.All[0];       // starts at (7,4); the plate is at (12,6)
            var gate = level.gates[0];
            var pushes = new[] { Vector2Int.right, Vector2Int.right, Vector2Int.right, Vector2Int.right, Vector2Int.right, Vector2Int.up, Vector2Int.up };
            foreach (var dir in pushes)
            {
                Assert.IsTrue(crate.TryPush(dir), $"push {dir} from {crate.Cell}");
                yield return new WaitForSeconds(0.3f);
            }
            Assert.AreEqual(new Vector2Int(12, 6), crate.Cell);
            Assert.IsTrue(level.objectives.PlatesComplete, "plate active");
            Assert.IsTrue(gate.IsOpen, "gate opens with the crate on the plate");
            Assert.IsTrue(crate.TryPush(Vector2Int.right));
            yield return new WaitForSeconds(0.5f);
            Assert.IsFalse(level.objectives.PlatesComplete, "plate released");
            Assert.IsFalse(gate.IsOpen, "gate closes again when the crate leaves the plate");
        }

        [UnityTest]
        public IEnumerator Player_CannotWalkThroughWalls()
        {
            yield return LoadLevel(1);
            var level = LevelManager.Instance;
            level.BeginPlay();
            // spawn (3,2): walk left into the outer wall (x = 0) and up into the top wall row (y = 9)
            InputReader.OverrideMove = Vector2Int.left;
            yield return new WaitForSeconds(1.2f);
            float x = level.player.Body.position.x;
            Assert.Greater(x, 1.2f, "ECHO entered the left wall");
            Assert.Less(x, 1.8f, "ECHO did not reach the wall");
            InputReader.OverrideMove = Vector2Int.zero;
            level.player.Teleport(GridUtil.CellCenter(new Vector2Int(3, 2)));
            yield return new WaitForFixedUpdate();
            InputReader.OverrideMove = Vector2Int.up; // column 3 is open floor up to the wall face row
            yield return new WaitForSeconds(2.2f);
            float y = level.player.Body.position.y;
            Assert.Less(y, 8.95f, "ECHO entered the top wall");
            Assert.Greater(y, 8.3f, "ECHO did not reach the top wall");
            InputReader.OverrideMove = null;
        }

        [UnityTest]
        public IEnumerator ClosedGateBlocksThePlayer()
        {
            yield return LoadLevel(1);
            var level = LevelManager.Instance;
            level.BeginPlay();
            // stand under the gate (x = 9, y = 7) and walk up: the locked door must stop ECHO below y = 9
            level.player.Teleport(GridUtil.CellCenter(new Vector2Int(9, 7)));
            InputReader.OverrideMove = Vector2Int.up;
            yield return new WaitForSeconds(1.2f);
            Assert.Less(level.player.Body.position.y, 8.95f, "ECHO passed a locked gate");
            Assert.AreEqual(LevelState.Playing, level.State);
            InputReader.OverrideMove = null;
        }

        [UnityTest]
        public IEnumerator Level3_DroneContactFailsTheLevel()
        {
            yield return LoadLevel(3);
            var level = LevelManager.Instance;
            level.BeginPlay();
            yield return new WaitForSeconds(0.5f);
            level.player.Teleport(SecurityDrone.All[0].Position);
            float t = 0f;
            while (level.State != LevelState.Failed && t < 3f) { t += Time.deltaTime; yield return null; }
            Assert.AreEqual(LevelState.Failed, level.State);
            Assert.AreEqual(FailReason.Drone, level.LastFailReason);
        }

        [UnityTest]
        public IEnumerator Level3_DroneScanConeSpotsThePlayer()
        {
            yield return LoadLevel(3);
            var level = LevelManager.Instance;
            level.BeginPlay();
            yield return new WaitForSeconds(0.5f);
            var drone = SecurityDrone.All[0];
            // three tiles ahead on the lane: inside the scan cone, well outside the warning ring
            level.player.Teleport(drone.Position + drone.Facing * 3f);
            float t = 0f;
            while (level.State != LevelState.Failed && t < 1f) { t += Time.deltaTime; yield return null; }
            Assert.AreEqual(LevelState.Failed, level.State, "the drone did not spot ECHO inside its scan cone");
            Assert.AreEqual(FailReason.Drone, level.LastFailReason);
        }

        [UnityTest]
        public IEnumerator Level3_DroneSightZone_BehindIsSafe_RingAndConeDetect()
        {
            yield return LoadLevel(3);
            var level = LevelManager.Instance;
            level.BeginPlay();
            yield return new WaitForSeconds(0.5f);
            var drone = SecurityDrone.All[0];
            // two tiles behind the drone: outside the ring and the cone, and it is flying away
            level.player.Teleport(drone.Position - drone.Facing * 2f);
            yield return new WaitForSeconds(1f);
            Assert.AreEqual(LevelState.Playing, level.State, "ECHO behind the drone was spotted");
            Vector2 p = drone.Position, f = drone.Facing, side = new Vector2(-f.y, f.x);
            Assert.IsTrue(drone.Detects(p + f * 3.8f), "the cone reaches almost 4 tiles");
            Assert.IsFalse(drone.Detects(p + f * 4.5f), "the cone ends at 4 tiles");
            Assert.IsFalse(drone.Detects(p + f * 3f + side * 2f), "two rows beside the lane is outside the cone");
            Assert.IsTrue(drone.Detects(p - f * 1.2f), "the ring detects behind the drone");
            Assert.IsTrue(drone.Detects(p + side * 1.2f), "the ring detects beside the drone");
            Assert.IsFalse(drone.Detects(p - f * 1.6f), "the ring ends at 1.25 tiles");
        }

        [UnityTest]
        public IEnumerator Level4_TimerExpiryFailsTheLevel()
        {
            yield return LoadLevel(4);
            var level = LevelManager.Instance;
            Assert.IsNotNull(level.timer);
            Assert.AreEqual(25f, level.timer.duration);
            level.BeginPlay();
            level.timer.SetRemaining(0.5f);
            float t = 0f;
            while (level.State != LevelState.Failed && t < 3f) { t += Time.deltaTime; yield return null; }
            Assert.AreEqual(LevelState.Failed, level.State);
            Assert.AreEqual(FailReason.Time, level.LastFailReason);
        }

        [UnityTest]
        public IEnumerator Pause_FreezesTimerAndDrone()
        {
            yield return LoadLevel(4);
            var level = LevelManager.Instance;
            level.BeginPlay();
            yield return new WaitForSeconds(0.5f);
            level.Pause();
            float before = level.timer.Remaining;
            yield return new WaitForSecondsRealtime(0.8f);
            Assert.AreEqual(before, level.timer.Remaining, 0.0001f);
            Assert.AreEqual(0f, Time.timeScale);
            level.Resume();
            Assert.AreEqual(1f, Time.timeScale);

            yield return LoadLevel(3);
            level = LevelManager.Instance;
            level.BeginPlay();
            yield return new WaitForSeconds(0.5f);
            var drone = SecurityDrone.All[0];
            level.Pause();
            Vector2 p = drone.Position;
            yield return new WaitForSecondsRealtime(0.8f);
            Assert.Less((drone.Position - p).magnitude, 0.001f);
            level.Resume();
        }

        [UnityTest]
        public IEnumerator ChipCollection_UnlocksGate()
        {
            yield return LoadLevel(1);
            var level = LevelManager.Instance;
            level.BeginPlay();
            var chip = Object.FindAnyObjectByType<CodeChip>();
            level.player.Teleport(chip.transform.position);
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(1, level.objectives.CollectedChips);
            Assert.IsTrue(level.gates[0].IsOpen);
            Assert.IsFalse(chip.gameObject.activeSelf);
        }
    }
}
