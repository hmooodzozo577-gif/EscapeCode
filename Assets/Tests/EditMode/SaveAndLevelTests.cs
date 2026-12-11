using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace EscapeCode.Tests
{
    public class SaveDataTests
    {
        string tempDir;

        [SetUp]
        public void SetUp()
        {
            tempDir = Path.Combine(Path.GetTempPath(), "escapecode_tests_" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true);
        }

        [Test]
        public void DefaultsUnlockOnlyLevelOne()
        {
            var d = new SaveData();
            d.Sanitize();
            Assert.AreEqual(1, d.highestUnlockedLevel);
            Assert.AreEqual(SaveData.LevelCount, d.completedLevels.Length);
            Assert.AreEqual(SaveData.CurrentVersion, d.version);
        }

        [Test]
        public void RoundTripThroughJson()
        {
            var d = new SaveData { language = "ar", highestUnlockedLevel = 3, musicVolume = 0.25f, fullscreen = false };
            d.completedLevels[0] = true;
            d.completedLevels[1] = true;
            string path = Path.Combine(tempDir, "save.json");
            File.WriteAllText(path, JsonUtility.ToJson(d));
            var loaded = SaveManager.LoadFromPath(path, out string msg);
            Assert.AreEqual("ok", msg);
            Assert.AreEqual("ar", loaded.language);
            Assert.AreEqual(3, loaded.highestUnlockedLevel);
            Assert.IsTrue(loaded.completedLevels[1]);
            Assert.AreEqual(0.25f, loaded.musicVolume, 0.0001f);
            Assert.IsFalse(loaded.fullscreen);
        }

        [Test]
        public void CorruptedFileFallsBackToDefaultsAndIsBackedUp()
        {
            string path = Path.Combine(tempDir, "save.json");
            File.WriteAllText(path, "{ this is not json ");
            var loaded = SaveManager.LoadFromPath(path, out string msg);
            Assert.AreEqual(1, loaded.highestUnlockedLevel);
            Assert.IsTrue(File.Exists(path + ".corrupt"), msg);
        }

        [Test]
        public void OutOfRangeValuesAreSanitized()
        {
            string path = Path.Combine(tempDir, "save.json");
            File.WriteAllText(path, "{\"version\":1,\"highestUnlockedLevel\":99,\"masterVolume\":7.5,\"language\":\"xx\",\"completedLevels\":[true]}");
            var loaded = SaveManager.LoadFromPath(path, out _);
            Assert.AreEqual(SaveData.LevelCount, loaded.highestUnlockedLevel);
            Assert.AreEqual(1f, loaded.masterVolume);
            Assert.AreEqual("", loaded.language);
            Assert.AreEqual(SaveData.LevelCount, loaded.completedLevels.Length);
            Assert.IsTrue(loaded.completedLevels[0]);
        }

        [Test]
        public void CompletingALevelUnlocksTheNext()
        {
            var d = new SaveData();
            d.completedLevels[2] = true;
            d.Sanitize();
            Assert.GreaterOrEqual(d.highestUnlockedLevel, 4);
        }
    }

    public class LevelDataTests
    {
        static LevelMap Load(int n)
        {
            var asset = AssetDatabase.LoadAssetAtPath<TextAsset>($"Assets/Levels/Data/Level{n:00}.txt");
            Assert.IsNotNull(asset, $"Level{n:00}.txt missing");
            return LevelMap.Parse(asset.text);
        }

        [TestCase(1), TestCase(2), TestCase(3), TestCase(4), TestCase(5)]
        public void MapIsStructurallyValid(int n)
        {
            var map = Load(n);
            var errors = map.Validate();
            Assert.IsEmpty(errors, string.Join("\n", errors));
            Assert.AreEqual(n, map.Number);
        }

        [TestCase(1), TestCase(2), TestCase(3), TestCase(4), TestCase(5)]
        public void LevelIsSolvable(int n)
        {
            var result = PuzzleSolver.Solve(Load(n));
            Assert.IsTrue(result.Solved, $"Level {n} unsolvable ({result.ExploredStates} states)");
        }

        [Test]
        public void LevelsMatchTheDesignSpecification()
        {
            Assert.AreEqual(1, Load(1).ChipsRequired);
            Assert.AreEqual(1, Load(2).FindCells('B').Count);
            Assert.AreEqual(1, Load(2).FindCells('O').Count);
            Assert.IsTrue(Load(3).Has('D'));
            Assert.AreEqual(25f, Load(4).TimerSeconds); // playtest change: 60 s of the design → 25 s
            Assert.IsFalse(Load(4).Has('D'));
            var l5 = Load(5);
            Assert.AreEqual(2, l5.ChipsRequired);
            Assert.AreEqual(1, l5.FindCells('B').Count);
            Assert.AreEqual(1, l5.FindCells('O').Count);
            Assert.IsTrue(l5.Has('D'));
            Assert.AreEqual(0f, l5.TimerSeconds);
            Assert.IsTrue(l5.FinalGate);
            // Level 5 combines every mechanic: the most objects of all rooms
            int Objects(LevelMap m) => m.FindCells('C').Count + m.FindCells('B').Count + m.FindCells('O').Count + m.FindCells('D').Count;
            for (int n = 1; n <= 4; n++) Assert.Greater(Objects(l5), Objects(Load(n)), $"level {n}");
        }

        [TestCase(1), TestCase(2), TestCase(3), TestCase(4), TestCase(5)]
        public void DesignLevelsUseTheTwoLayerFormat(int n)
        {
            var map = Load(n);
            Assert.IsTrue(map.TwoLayer);
            Assert.AreEqual(20, map.Width);
            Assert.AreEqual(11, map.Height);
            Assert.AreEqual(2, map.FindCells('G').Count, "gate door row");
            Assert.AreEqual(2, map.FindCells('X').Count, "exit row behind the door");
        }

        [Test]
        public void TileRuleMatchesTheDesignEngine()
        {
            var map = Load(1);
            Assert.AreEqual("wall_cap_nw_0", map.TileKey(0, 0));            // top-left outer corner
            Assert.AreEqual("wall_face_light_0", map.TileKey(1, 1));        // 'L' wall face above floor
            Assert.AreEqual("tile_floor_standard", map.TileKey(2, 1));
            Assert.AreEqual("tile_floor_exit", map.TileKey(2, 9));          // 'x' marking in front of the gate
            Assert.AreEqual("tile_floor_spawn", map.TileKey(8, 3));         // 's' under ECHO
        }

        [Test]
        public void EveryTileUsedByTheLevelsExists()
        {
            for (int n = 1; n <= 5; n++)
            {
                var map = Load(n);
                for (int r = 0; r < map.Height; r++)
                for (int c = 0; c < map.Width; c++)
                {
                    string key = map.TileKey(r, c);
                    if (key == null) continue;
                    bool exists = System.IO.File.Exists($"Assets/Art/Environment/Tiles/Walls/{key}.png")
                                  || System.IO.File.Exists($"Assets/Art/Environment/Tiles/Source/{key}.png");
                    Assert.IsTrue(exists, $"level {n} cell ({r},{c}) needs missing tile {key}");
                }
            }
        }

        [Test]
        public void DronesStartBetweenTheirPatrolPoints()
        {
            foreach (int n in new[] { 3, 5 })
            {
                var map = Load(n);
                Assert.IsTrue(map.DroneHasStart);
                Assert.AreEqual(2, map.DroneWaypoints().Count);
                Assert.IsTrue(map.DroneStart().HasValue);
            }
        }

        [Test]
        public void Level2RequiresPushingTheCrate()
        {
            var result = PuzzleSolver.Solve(Load(2));
            Assert.Greater(result.PushCount, 0);
        }

        [Test]
        public void SolverRejectsAnImpossibleMap()
        {
            var map = LevelMap.Parse("@number=9\n@chips=0\n####XX####\n####GG####\n#..#..#.O#\n#P.#..#B.#\n##########");
            Assert.IsFalse(PuzzleSolver.Solve(map).Solved);
        }
    }

    public class ProjectValidationTests
    {
        [Test]
        public void GeneratedProjectPassesValidation()
        {
            var report = EscapeCode.EditorTools.LevelValidator.ValidateAll();
            Assert.IsTrue(report.Ok, string.Join("\n", report.Errors));
        }
    }
}
