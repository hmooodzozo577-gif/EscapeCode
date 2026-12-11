using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Tilemaps;

namespace EscapeCode.EditorTools
{
    /// <summary>
    /// Automated level and project validation (menu: EscapeCode > 2. Validate Levels and Scenes).
    /// Map level: shape, single spawn, chip count, gate/exit adjacency, enclosure, drone paths, and a full
    /// puzzle solve proving every level can be completed. Scene level: every required component exists and
    /// is wired, no object spawns inside a wall, drone waypoints are on floor, timers match the design,
    /// no missing scripts and every localization key used by the UI exists in both languages.
    /// </summary>
    public static class LevelValidator
    {
        public class Report
        {
            public readonly List<string> Errors = new List<string>();
            public readonly List<string> Info = new List<string>();
            public bool Ok => Errors.Count == 0;

            public void Log()
            {
                foreach (var i in Info) Debug.Log("[Validate] " + i);
                foreach (var e in Errors) Debug.LogError("[Validate] " + e);
                Debug.Log($"[Validate] {(Ok ? "PASSED" : "FAILED")}: {Errors.Count} error(s), {Info.Count} info line(s)");
            }
        }

        [MenuItem("EscapeCode/2. Validate Levels and Scenes", priority = 2)]
        public static void ValidateMenu()
        {
            var report = ValidateAll();
            report.Log();
            EditorUtility.DisplayDialog("EscapeCode validation", report.Ok
                ? "All levels and scenes passed validation."
                : $"{report.Errors.Count} problem(s) found. See the Console.", "OK");
        }

        public static void BatchValidate()
        {
            var report = ValidateAll();
            report.Log();
            EditorApplication.Exit(report.Ok ? 0 : 2);
        }

        public static Report ValidateAll()
        {
            var report = new Report();
            var config = AssetDatabase.LoadAssetAtPath<GameConfig>(ProjectBuilder.ConfigPath);
            if (config == null)
            {
                report.Errors.Add("GameConfig asset missing - run Build Everything first.");
                return report;
            }
            if (config.localizationTable == null) report.Errors.Add("GameConfig has no localization table.");
            else LocalizationManager.LoadTable(config.localizationTable.text);
            ValidateLocalizationTable(report);
            ValidateConfig(config, report);
            ValidateBuildSettings(report);

            string previous = EditorSceneManager.GetActiveScene().path;
            foreach (var level in config.levels)
            {
                if (level == null || level.map == null)
                {
                    report.Errors.Add("Level entry without map in GameConfig.");
                    continue;
                }
                var map = LevelMap.Parse(level.map.text);
                ValidateMap(level, map, report);
                ValidateLevelScene(level, map, report);
            }
            ValidateUIScene(ProjectBuilder.SceneOrder[0], report, typeof(MainMenuController));
            ValidateUIScene(ProjectBuilder.SceneOrder[ProjectBuilder.SceneOrder.Length - 1], report, typeof(VictoryController));
            if (!string.IsNullOrEmpty(previous) && System.IO.File.Exists(previous) && !Application.isBatchMode)
                EditorSceneManager.OpenScene(previous);
            return report;
        }

        static void ValidateLocalizationTable(Report r)
        {
            int count = 0;
            foreach (var key in LocalizationManager.Keys.ToList())
            {
                count++;
                if (string.IsNullOrWhiteSpace(LocalizationManager.Get(key, Language.English)) || LocalizationManager.Get(key, Language.English) == key)
                    r.Errors.Add($"Localization key '{key}' has no English text.");
                string ar = LocalizationManager.Get(key, Language.Arabic);
                if (string.IsNullOrWhiteSpace(ar)) r.Errors.Add($"Localization key '{key}' has no Arabic text.");
                if (key.EndsWith(".title") || key.StartsWith("menu.") || key.StartsWith("hint."))
                    if (!ArabicShaper.ContainsArabic(ar) && key != "lang.en")
                        r.Errors.Add($"Localization key '{key}' Arabic text contains no Arabic letters.");
            }
            r.Info.Add($"Localization table: {count} keys with English and Arabic text.");
        }

        static void ValidateConfig(GameConfig config, Report r)
        {
            if (config.LevelCount != SaveData.LevelCount) r.Errors.Add($"GameConfig lists {config.LevelCount} levels, expected {SaveData.LevelCount}.");
            if (config.font == null) r.Errors.Add("GameConfig has no TMP font.");
            if (config.particleSprite == null || config.glowSprite == null) r.Errors.Add("GameConfig effect sprites missing.");
            var lib = config.audio;
            foreach (Sfx s in System.Enum.GetValues(typeof(Sfx)))
                if (lib.Get(s) == null) r.Errors.Add("Audio clip missing for " + s);
            if (lib.droneHum == null || lib.musicMenu == null || lib.musicGameplay == null || lib.musicVictory == null)
                r.Errors.Add("Music or drone hum clip missing.");
            foreach (var l in config.levels)
                if (l != null && l.preview == null) r.Errors.Add($"Level {l.number} has no preview sprite.");
        }

        static void ValidateBuildSettings(Report r)
        {
            var scenes = EditorBuildSettings.scenes;
            if (scenes.Length != ProjectBuilder.SceneOrder.Length) r.Errors.Add("Build settings scene count mismatch.");
            for (int i = 0; i < ProjectBuilder.SceneOrder.Length && i < scenes.Length; i++)
            {
                if (scenes[i].path != ProjectBuilder.SceneOrder[i] || !scenes[i].enabled)
                    r.Errors.Add($"Build settings scene {i} should be {ProjectBuilder.SceneOrder[i]} (found {scenes[i].path}).");
                if (!System.IO.File.Exists(ProjectBuilder.SceneOrder[i])) r.Errors.Add("Scene file missing: " + ProjectBuilder.SceneOrder[i]);
            }
            if (scenes.Length > 0 && scenes[0].path != ProjectBuilder.SceneOrder[0]) r.Errors.Add("The build must start at the MainMenu scene.");
        }

        static void ValidateMap(GameConfig.LevelInfo info, LevelMap map, Report r)
        {
            string tag = $"Level {info.number} map";
            foreach (var e in map.Validate()) r.Errors.Add($"{tag}: {e}");
            if (map.Number != info.number) r.Errors.Add($"{tag}: @number={map.Number} does not match catalogue number {info.number}.");
            if (!LocalizationManager.HasKey(map.TitleKey)) r.Errors.Add($"{tag}: title key '{map.TitleKey}' missing.");
            if (!LocalizationManager.HasKey(map.IntroKey)) r.Errors.Add($"{tag}: intro key '{map.IntroKey}' missing.");
            foreach (var h in map.Hints)
            {
                if (!LocalizationManager.HasKey(h.Key)) r.Errors.Add($"{tag}: hint key '{h.Key}' missing.");
                if (!System.Enum.TryParse(h.Trigger, out HintTrigger _)) r.Errors.Add($"{tag}: unknown hint trigger '{h.Trigger}'.");
            }
            // Design rules from the specification
            switch (info.number)
            {
                case 1: Expect(r, tag, map, chips: 1, crates: 0, plates: 0, drone: false, timer: 0); break;
                case 2: Expect(r, tag, map, chips: 0, crates: 1, plates: 1, drone: false, timer: 0); break;
                case 3: Expect(r, tag, map, chips: 1, crates: 0, plates: 0, drone: true, timer: 0); break;
                case 4: Expect(r, tag, map, chips: 1, crates: 0, plates: 0, drone: false, timer: 25); break; // playtest: 60 s → 25 s
                case 5: Expect(r, tag, map, chips: 2, crates: 1, plates: 1, drone: true, timer: 0); break;
            }
            var solution = PuzzleSolver.Solve(map);
            if (!solution.Solved) r.Errors.Add($"{tag}: NOT solvable (explored {solution.ExploredStates} states).");
            else r.Info.Add($"{tag}: solvable in {solution.Moves.Count} steps ({solution.PushCount} pushes): {solution.MoveString()}");
        }

        static void Expect(Report r, string tag, LevelMap map, int chips, int crates, int plates, bool drone, float timer)
        {
            if (map.FindCells('C').Count != chips) r.Errors.Add($"{tag}: expected {chips} chip(s).");
            if (map.FindCells('B').Count != crates) r.Errors.Add($"{tag}: expected {crates} crate(s).");
            if (map.FindCells('O').Count != plates) r.Errors.Add($"{tag}: expected {plates} plate(s).");
            if (map.Has('D') != drone) r.Errors.Add($"{tag}: drone presence should be {drone}.");
            if (!Mathf.Approximately(map.TimerSeconds, timer)) r.Errors.Add($"{tag}: timer should be {timer}s.");
        }

        static void ValidateLevelScene(GameConfig.LevelInfo info, LevelMap map, Report r)
        {
            string path = $"Assets/Scenes/Levels/{info.sceneName}.unity";
            string tag = $"Level {info.number} scene";
            if (!System.IO.File.Exists(path))
            {
                r.Errors.Add($"{tag}: missing {path}");
                return;
            }
            EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            CheckMissingScripts(tag, r);
            CheckLocalizedTexts(tag, r);

            var managers = Object.FindObjectsByType<LevelManager>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (managers.Length != 1)
            {
                r.Errors.Add($"{tag}: expected one LevelManager, found {managers.Length}.");
                return;
            }
            var lm = managers[0];
            if (lm.levelNumber != info.number) r.Errors.Add($"{tag}: LevelManager number {lm.levelNumber} != {info.number}.");
            if (lm.player == null) r.Errors.Add($"{tag}: LevelManager has no player.");
            if (lm.objectives == null) r.Errors.Add($"{tag}: LevelManager has no ObjectiveManager.");
            if (lm.ui == null || lm.ui.hud == null) r.Errors.Add($"{tag}: GameplayUI/HUD not linked.");
            if (lm.mapAsset == null) r.Errors.Add($"{tag}: map asset not linked.");
            if (lm.isFinalLevel != (info.number == SaveData.LevelCount)) r.Errors.Add($"{tag}: isFinalLevel flag wrong.");
            if (Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None).Length != 1) r.Errors.Add($"{tag}: needs exactly one EventSystem.");
            if (Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).Length != 1) r.Errors.Add($"{tag}: needs exactly one camera.");

            var wallsGo = GameObject.Find("Grid/Walls");
            var walls = wallsGo != null ? wallsGo.GetComponent<Tilemap>() : null;
            if (walls == null) r.Errors.Add($"{tag}: Walls tilemap missing.");
            else
            {
                var tc = wallsGo.GetComponent<TilemapCollider2D>();
                if (wallsGo.layer != Layers.Walls || tc == null || !tc.enabled || tc.isTrigger)
                    r.Errors.Add($"{tag}: Walls tilemap must be on the Walls layer with a solid TilemapCollider2D.");
                if (wallsGo.GetComponent<CompositeCollider2D>() != null)
                    r.Errors.Add($"{tag}: Walls tilemap must not use a CompositeCollider2D (paths are not regenerated at runtime).");
            }

            bool InsideWall(Vector3 p) => walls != null && walls.HasTile((Vector3Int)GridUtil.WorldToCell(p));

            // every map cell must be represented by exactly the right tile layer
            var floorGo = GameObject.Find("Grid/Floor");
            var floor = floorGo != null ? floorGo.GetComponent<Tilemap>() : null;
            if (floor == null) r.Errors.Add($"{tag}: Floor tilemap missing.");
            if (floor != null && walls != null)
            {
                int wallCells = 0, floorCells = 0, mismatches = 0;
                for (int row = 0; row < map.Height; row++)
                for (int col = 0; col < map.Width; col++)
                {
                    char ch = map.TerrainAt(row, col);
                    var cell = (Vector3Int)map.ToCell(row, col);
                    // gate cells are drawn on the floor layer so they stop blocking once the gate opens
                    bool wantWall = LevelMap.IsWallTerrain(ch) && ch != 'G';
                    bool wantFloor = !wantWall && ch != ' ';
                    if (wantWall) wallCells++;
                    if (wantFloor) floorCells++;
                    if (walls.HasTile(cell) != wantWall || floor.HasTile(cell) != wantFloor) mismatches++;
                    var wallTile = walls.GetTile(cell) as Tile;
                    var floorTile = floor.GetTile(cell) as Tile;
                    if ((wantWall && (wallTile == null || wallTile.sprite == null)) || (wantFloor && (floorTile == null || floorTile.sprite == null)))
                        mismatches++;
                }
                if (mismatches > 0) r.Errors.Add($"{tag}: {mismatches} map cell(s) do not match the tilemaps.");
                if (walls.GetUsedTilesCount() == 0 || floor.GetUsedTilesCount() == 0) r.Errors.Add($"{tag}: tilemaps are empty.");
                r.Info.Add($"{tag}: tilemaps match the map ({wallCells} wall cells, {floorCells} floor cells).");
            }

            if (lm.player != null)
            {
                var p = lm.player;
                if (!p.CompareTag("Player") || p.gameObject.layer != Layers.Player) r.Errors.Add($"{tag}: player tag/layer wrong.");
                var body = p.GetComponent<Rigidbody2D>();
                if (body == null || body.bodyType != RigidbodyType2D.Dynamic) r.Errors.Add($"{tag}: player needs a dynamic Rigidbody2D.");
                if (InsideWall(p.transform.position)) r.Errors.Add($"{tag}: player spawns inside a wall.");
                if (GridUtil.WorldToCell(p.transform.position) != map.FindCells('P')[0]) r.Errors.Add($"{tag}: player spawn differs from the map.");
            }

            var chips = Object.FindObjectsByType<CodeChip>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (lm.objectives != null && chips.Length != lm.objectives.requiredChips)
                r.Errors.Add($"{tag}: {chips.Length} chips in scene but {lm.objectives.requiredChips} required.");
            foreach (var c in chips) if (InsideWall(c.transform.position)) r.Errors.Add($"{tag}: chip inside wall at {c.transform.position}.");

            var crates = Object.FindObjectsByType<PushableCrate>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var c in crates)
            {
                if (InsideWall(c.transform.position)) r.Errors.Add($"{tag}: crate inside wall.");
                if (c.gameObject.layer != Layers.Crates) r.Errors.Add($"{tag}: crate on wrong layer.");
            }
            var plates = Object.FindObjectsByType<PressurePlate>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (lm.objectives != null && plates.Any(p => !lm.objectives.plates.Contains(p))) r.Errors.Add($"{tag}: a plate is not tracked by the ObjectiveManager.");

            var gates = Object.FindObjectsByType<SecurityGate>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (gates.Length == 0) r.Errors.Add($"{tag}: no SecurityGate.");
            foreach (var g in gates)
            {
                if (g.objectives == null) r.Errors.Add($"{tag}: gate without ObjectiveManager.");
                if (g.blocker == null) r.Errors.Add($"{tag}: gate without blocking collider.");
                if (g.lockedSprite == null || g.openSprite == null || g.openingFrames == null || g.openingFrames.Length == 0
                    || g.openingFrames.Any(f => f == null) || g.closingFrames == null || g.closingFrames.Any(f => f == null))
                    r.Errors.Add($"{tag}: gate sprites / animation frames missing.");
                if (g.finalGate != map.FinalGate) r.Errors.Add($"{tag}: final gate flag does not match the map.");
                if (g.finalGate && (g.finalLampFrames == null || g.finalLampFrames.Length < 2)) r.Errors.Add($"{tag}: final gate lamp frames missing.");
                if (plates.Any(p => !g.plates.Contains(p))) r.Errors.Add($"{tag}: gate does not depend on every plate.");
                if (!g.requireChips && g.plates.Length == 0) r.Errors.Add($"{tag}: gate has no unlock condition.");
                if (g.gameObject.layer != Layers.Gates) r.Errors.Add($"{tag}: gate on wrong layer.");
            }
            if (gates.Any(g => !lm.gates.Contains(g))) r.Errors.Add($"{tag}: LevelManager does not reference every gate.");

            var exits = Object.FindObjectsByType<ExitTrigger>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (exits.Length != 1) r.Errors.Add($"{tag}: expected one exit trigger, found {exits.Length}.");
            foreach (var e in exits)
            {
                var col = e.GetComponent<Collider2D>();
                if (col == null || !col.isTrigger) r.Errors.Add($"{tag}: exit collider must be a trigger.");
                bool besideGate = gates.Any(g => Vector2.Distance(g.transform.position, e.transform.position) <= 1.01f);
                if (!besideGate) r.Errors.Add($"{tag}: exit is not directly behind a gate.");
            }

            var drones = Object.FindObjectsByType<SecurityDrone>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (drones.Length != (map.Has('D') ? 1 : 0)) r.Errors.Add($"{tag}: drone count mismatch.");
            foreach (var d in drones)
            {
                if (d.waypoints == null || d.waypoints.Length < 2) r.Errors.Add($"{tag}: drone needs 2+ waypoints.");
                else
                {
                    for (int i = 0; i < d.waypoints.Length; i++)
                    {
                        var a = d.waypoints[i];
                        var b = d.waypoints[(i + 1) % d.waypoints.Length];
                        if (!d.loop && i == d.waypoints.Length - 1) break;
                        int steps = Mathf.CeilToInt(Vector2.Distance(a, b) * 4f);
                        for (int s = 0; s <= steps; s++)
                            if (InsideWall(Vector2.Lerp(a, b, steps == 0 ? 0 : s / (float)steps)))
                                r.Errors.Add($"{tag}: drone path {a}->{b} crosses a wall.");
                    }
                }
                if (d.speed <= 0f || d.speed > 4f) r.Errors.Add($"{tag}: drone speed {d.speed} outside the beginner-friendly range.");
                var col = d.GetComponent<Collider2D>();
                if (col == null || !col.isTrigger) r.Errors.Add($"{tag}: drone needs a trigger collider.");
                if (d.hum == null || d.hum.clip == null) r.Errors.Add($"{tag}: drone hum audio missing.");
                // the visible surveillance zone must be exactly the detection zone
                var coneSr = d.cone != null ? d.cone.GetComponent<SpriteRenderer>() : null;
                if (coneSr == null || coneSr.sprite == null) r.Errors.Add($"{tag}: drone scan cone sprite missing.");
                else if (Mathf.Abs(coneSr.sprite.bounds.size.x * d.cone.lossyScale.x - d.visionRange) > 0.02f)
                    r.Errors.Add($"{tag}: drone cone sprite does not match visionRange {d.visionRange}.");
                if (d.ring == null || d.ring.sprite == null) r.Errors.Add($"{tag}: drone warning ring sprite missing.");
                else if (Mathf.Abs(d.ring.sprite.bounds.size.x * d.ring.transform.lossyScale.x - 2f * d.alertRadius) > 0.02f)
                    r.Errors.Add($"{tag}: drone ring sprite does not match alertRadius {d.alertRadius}.");
                // ECHO must not start inside the surveillance zone
                var echo = Object.FindAnyObjectByType<PlayerMovement>(FindObjectsInactive.Include);
                Vector2 droneStart = d.hasStartPosition ? d.startPosition : (d.waypoints != null && d.waypoints.Length > 0 ? d.waypoints[0] : (Vector2)d.transform.position);
                if (echo != null && Vector2.Distance(echo.transform.position, droneStart) < d.visionRange + 1f)
                    r.Errors.Add($"{tag}: ECHO spawns within the drone's sight.");
            }

            bool shouldHaveTimer = map.TimerSeconds > 0f;
            if (shouldHaveTimer != (lm.timer != null)) r.Errors.Add($"{tag}: timer presence mismatch.");
            if (lm.timer != null && !Mathf.Approximately(lm.timer.duration, map.TimerSeconds)) r.Errors.Add($"{tag}: timer duration mismatch.");
            if (lm.hints == null || lm.hints.Length != map.Hints.Count) r.Errors.Add($"{tag}: hint list mismatch.");

            r.Info.Add($"{tag}: OK checks run (chips={chips.Length}, crates={crates.Length}, plates={plates.Length}, drones={drones.Length}, timer={(lm.timer != null ? lm.timer.duration : 0)}s).");
        }

        static void ValidateUIScene(string path, Report r, System.Type controller)
        {
            string tag = System.IO.Path.GetFileNameWithoutExtension(path) + " scene";
            if (!System.IO.File.Exists(path))
            {
                r.Errors.Add($"{tag}: missing.");
                return;
            }
            EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            CheckMissingScripts(tag, r);
            CheckLocalizedTexts(tag, r);
            if (Object.FindObjectsByType(controller, FindObjectsInactive.Include, FindObjectsSortMode.None).Length != 1)
                r.Errors.Add($"{tag}: {controller.Name} missing.");
            if (Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None).Length != 1) r.Errors.Add($"{tag}: needs one EventSystem.");
            foreach (var b in Object.FindObjectsByType<UnityEngine.UI.Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (b.targetGraphic == null) r.Errors.Add($"{tag}: button {b.name} has no target graphic.");
            r.Info.Add($"{tag}: UI checks run.");
        }

        static void CheckMissingScripts(string tag, Report r)
        {
            foreach (var go in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go) > 0)
                    r.Errors.Add($"{tag}: missing script on '{go.name}'.");
        }

        static void CheckLocalizedTexts(string tag, Report r)
        {
            foreach (var t in Object.FindObjectsByType<LocalizedText>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!string.IsNullOrEmpty(t.key) && !LocalizationManager.HasKey(t.key))
                    r.Errors.Add($"{tag}: LocalizedText '{t.name}' uses unknown key '{t.key}'.");
                var label = t.GetComponent<TMP_Text>();
                if (label != null && label.font == null) r.Errors.Add($"{tag}: text '{t.name}' has no font.");
            }
        }
    }
}
