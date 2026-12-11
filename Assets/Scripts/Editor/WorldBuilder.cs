using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

namespace EscapeCode.EditorTools
{
    /// <summary>Generates gameplay prefabs (design package art) and builds every scene from the level maps.</summary>
    public static class WorldBuilder
    {
        static readonly Color VoidColor = new Color(0.039f, 0.063f, 0.125f); // design palette 'k' #0A1020
        const float CameraSize = 5.625f; // 640x360 reference at 32 px per unit = exactly 3x on 1080p

        const string PlayerPath = "Assets/Prefabs/Player/ECHO.prefab";
        const string ChipPath = "Assets/Prefabs/Interactive/CodeChip.prefab";
        const string CratePath = "Assets/Prefabs/Interactive/Crate.prefab";
        const string PlatePath = "Assets/Prefabs/Interactive/PressurePlate.prefab";
        const string GatePath = "Assets/Prefabs/Interactive/SecurityGate.prefab";
        const string ExitPath = "Assets/Prefabs/Interactive/Exit.prefab";
        const string DronePath = "Assets/Prefabs/Enemies/SecurityDrone.prefab";
        const string RackPath = "Assets/Prefabs/Environment/ServerRack.prefab";
        const string ConsolePath = "Assets/Prefabs/Environment/Console.prefab";
        const string MachinePath = "Assets/Prefabs/Environment/Machine.prefab";
        const string GameplayUIPath = "Assets/Prefabs/UI/GameplayUI.prefab";
        const string EventSystemPath = "Assets/Prefabs/UI/EventSystem.prefab";

        // ================================================================== prefabs
        public static void CreatePrefabs(BuildContext ctx)
        {
            foreach (var stale in new[] { "Assets/Prefabs/Environment/WallLight.prefab" })
                AssetDatabase.DeleteAsset(stale);
            Save(BuildPlayer(ctx), PlayerPath);
            Save(BuildChip(ctx), ChipPath);
            Save(BuildCrate(ctx), CratePath);
            Save(BuildPlate(ctx), PlatePath);
            Save(BuildGate(ctx), GatePath);
            Save(BuildExit(), ExitPath);
            Save(BuildDrone(ctx), DronePath);
            Save(BuildProp(ctx, "ServerRack", "Environment/Decorations/decor_server_rack", 1), RackPath);
            Save(BuildProp(ctx, "Console", "Environment/Decorations/decor_console", 2), ConsolePath);
            Save(BuildProp(ctx, "Machine", "Environment/Decorations/decor_machine", 2), MachinePath);
            Save(ScreenBuilder.BuildGameplayUI().gameObject, GameplayUIPath);
            Save(BuildEventSystem(), EventSystemPath);
            ReloadPrefabs(ctx);
        }

        /// <summary>Re-fetch prefab, tile and config references from disk (scene switches unload assets).</summary>
        static void ReloadPrefabs(BuildContext ctx)
        {
            GameObject P(string path)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null) throw new Exception("Prefab missing: " + path);
                return prefab;
            }
            ctx.Player = P(PlayerPath);
            ctx.Chip = P(ChipPath);
            ctx.Crate = P(CratePath);
            ctx.Plate = P(PlatePath);
            ctx.Gate = P(GatePath);
            ctx.ExitPrefab = P(ExitPath);
            ctx.Drone = P(DronePath);
            ctx.Rack = P(RackPath);
            ctx.Console = P(ConsolePath);
            ctx.Machine = P(MachinePath);
            ctx.GameplayUI = P(GameplayUIPath);
            ctx.EventSystem = P(EventSystemPath);
            ctx.Config = AssetDatabase.LoadAssetAtPath<GameConfig>(ProjectBuilder.ConfigPath);
        }

        static GameObject Save(GameObject go, string path)
        {
            ProjectBuilder.EnsureFolderFor(path);
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        static SpriteRenderer Renderer(GameObject go, Sprite sprite, int order)
        {
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = order;
            sr.spriteSortPoint = SpriteSortPoint.Pivot;
            return sr;
        }

        static GameObject Child(GameObject parent, string name, Vector3 localPos, int layer = -1)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            go.transform.localPosition = localPos;
            go.layer = layer >= 0 ? layer : parent.layer;
            return go;
        }

        static void CrateBlocker(GameObject parent, Vector2 size)
        {
            var b = Child(parent, "CrateBlocker", Vector3.zero, Layers.CrateBlockers);
            var c = b.AddComponent<BoxCollider2D>();
            c.isTrigger = true;
            c.size = size;
        }

        static GameObject BuildPlayer(BuildContext ctx)
        {
            const string e = "Characters/ECHO/";
            var go = new GameObject("ECHO") { tag = "Player", layer = Layers.Player };
            var body = go.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Dynamic;
            body.gravityScale = 0f;
            body.constraints = RigidbodyConstraints2D.FreezeRotation;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            body.sharedMaterial = ctx.NoFriction;
            var col = go.AddComponent<CircleCollider2D>();
            col.radius = 0.34f;
            col.sharedMaterial = ctx.NoFriction;
            go.AddComponent<PlayerMovement>();
            // sprite pivot is at the feet (0.5, 0.14); keep the feet in the lower part of the occupied tile
            var shadow = Child(go, "Shadow", new Vector3(0, -0.38f, 0));
            Renderer(shadow, ctx.S(e + "echo_shadow"), SortOrder.Shadow);
            var spriteGo = Child(go, "Sprite", new Vector3(0, -0.38f, 0));
            var sr = Renderer(spriteGo, ctx.S(e + "echo_idle_down_01"), SortOrder.Objects);
            var anim = go.AddComponent<PlayerAnimation>();
            anim.spriteRenderer = sr;
            anim.idleDown = ctx.Frames(e + "echo_idle_down_", 6);
            anim.idleUp = ctx.Frames(e + "echo_idle_up_", 6);
            anim.idleLeft = ctx.Frames(e + "echo_idle_left_", 6);
            anim.idleRight = ctx.Frames(e + "echo_idle_right_", 6);
            anim.walkDown = ctx.Frames(e + "echo_walk_down_", 6);
            anim.walkUp = ctx.Frames(e + "echo_walk_up_", 6);
            anim.walkLeft = ctx.Frames(e + "echo_walk_left_", 6);
            anim.walkRight = ctx.Frames(e + "echo_walk_right_", 6);
            anim.collect = ctx.Frames(e + "echo_collect_", 6);
            anim.damage = ctx.Frames(e + "echo_damage_", 6);
            anim.victory = ctx.Frames(e + "echo_victory_", 8);
            return go;
        }

        static GameObject BuildChip(BuildContext ctx)
        {
            var go = new GameObject("CodeChip") { layer = Layers.Interactables };
            var col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.38f;
            go.AddComponent<CodeChip>();
            var visual = Child(go, "Visual", Vector3.zero);
            Renderer(visual, ctx.S("InteractiveObjects/CodeChips/code_chip_idle_01"), SortOrder.Objects);
            var anim = visual.AddComponent<SpriteAnimator>();
            anim.frames = ctx.Frames("InteractiveObjects/CodeChips/code_chip_idle_", 6);
            anim.fps = 8f;
            var bob = visual.AddComponent<Bob>();
            bob.amplitude = 0.05f;
            bob.frequency = 0.8f;
            CrateBlocker(go, new Vector2(0.9f, 0.9f));
            return go;
        }

        static GameObject BuildCrate(BuildContext ctx)
        {
            var go = new GameObject("Crate") { layer = Layers.Crates };
            var sr = Renderer(go, ctx.S("InteractiveObjects/Crates/crate"), SortOrder.Objects);
            var body = go.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            go.AddComponent<BoxCollider2D>().size = new Vector2(0.96f, 0.96f);
            var crate = go.AddComponent<PushableCrate>();
            crate.spriteRenderer = sr;
            crate.idleSprite = ctx.S("InteractiveObjects/Crates/crate");
            crate.pushFrames = ctx.Frames("InteractiveObjects/Crates/crate_push_", 3);
            return go;
        }

        static GameObject BuildPlate(BuildContext ctx)
        {
            const string p = "InteractiveObjects/PressurePlates/";
            var go = new GameObject("PressurePlate") { layer = Layers.Interactables };
            var sr = Renderer(go, ctx.S(p + "pressure_plate_inactive"), SortOrder.FloorDecor);
            var plate = go.AddComponent<PressurePlate>();
            plate.spriteRenderer = sr;
            plate.inactiveSprite = ctx.S(p + "pressure_plate_inactive");
            plate.activeSprite = ctx.S(p + "pressure_plate_active");
            plate.pressFrames = ctx.Frames(p + "pressure_plate_press_", 4);
            plate.releaseFrames = ctx.Frames(p + "pressure_plate_release_", 4);
            var glow = Child(go, "Glow", Vector3.zero);
            var gsr = Renderer(glow, ctx.S("Generated/glow_soft"), SortOrder.FloorGlow);
            gsr.color = new Color(0.26f, 0.9f, 0.95f, 0.35f);
            gsr.enabled = false;
            glow.transform.localScale = Vector3.one * 1.8f;
            plate.glow = gsr;
            return go;
        }

        static GameObject BuildGate(BuildContext ctx)
        {
            const string g = "InteractiveObjects/Gates/";
            var go = new GameObject("SecurityGate") { layer = Layers.Gates };
            var blocker = go.AddComponent<BoxCollider2D>();
            blocker.size = new Vector2(2f, 2f);
            var gate = go.AddComponent<SecurityGate>();
            var door = Child(go, "Door", Vector3.zero);
            gate.doorRenderer = Renderer(door, ctx.S(g + "security_gate_locked"), SortOrder.Gate);
            gate.lockedSprite = ctx.S(g + "security_gate_locked");
            gate.openSprite = ctx.S(g + "security_gate_open");
            gate.openingFrames = ctx.Frames(g + "security_gate_opening_", 6);
            gate.closingFrames = ctx.Frames(g + "security_gate_closing_", 6);
            gate.finalLampFrames = ctx.Frames(g + "security_gate_final_", 4);
            var exitGlow = Child(go, "ExitGlow", new Vector3(0, -1.5f, 0));
            Renderer(exitGlow, ctx.S("Effects/fx_exit_glow_01"), SortOrder.FloorDecor + 1);
            var glowAnim = exitGlow.AddComponent<SpriteAnimator>();
            glowAnim.frames = ctx.Frames("Effects/fx_exit_glow_", 4);
            glowAnim.fps = 8f;
            gate.exitGlow = exitGlow;
            var status = Child(go, "StatusGlow", new Vector3(0, -1.55f, 0));
            gate.statusGlow = Renderer(status, ctx.S("Generated/glow_soft"), SortOrder.FloorGlow);
            status.transform.localScale = new Vector3(3.4f, 1.3f, 1f);
            gate.blocker = blocker;
            CrateBlocker(go, new Vector2(2f, 2f));
            return go;
        }

        static GameObject BuildExit()
        {
            var go = new GameObject("Exit") { layer = Layers.Interactables };
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(2f, 0.7f);
            go.AddComponent<ExitTrigger>();
            CrateBlocker(go, new Vector2(2f, 1f));
            return go;
        }

        static GameObject BuildDrone(BuildContext ctx)
        {
            const string d = "Characters/SecurityDrone/";
            var go = new GameObject("SecurityDrone") { layer = Layers.Drones };
            var body = go.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            var col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.42f;
            var drone = go.AddComponent<SecurityDrone>();
            var audio = go.AddComponent<AudioSource>();
            audio.clip = ctx.Config != null ? ctx.Config.audio.droneHum : null;
            audio.loop = true;
            audio.playOnAwake = false;
            audio.spatialBlend = 0f;
            audio.volume = 0.3f;
            drone.hum = audio;
            // sprite pivot (0.5, 0.19) sits 0.72 units below the drone body; lift the body slightly so it hovers
            var shadow = Child(go, "Shadow", new Vector3(0, -0.6f, 0));
            Renderer(shadow, ctx.S(d + "security_drone_shadow"), SortOrder.Shadow);
            // surveillance zone: warning ring (all directions) + scan cone (ahead); both are scaled by the drone
            // to alertRadius / visionRange so the visible zone is exactly the detection zone
            var ring = Child(go, "Ring", Vector3.zero);
            drone.ring = Renderer(ring, ctx.S("Generated/drone_scan_ring"), SortOrder.Cone - 1);
            var cone = Child(go, "Cone", Vector3.zero);
            var coneSr = Renderer(cone, ctx.S(d + "security_drone_cone_right"), SortOrder.Cone);
            coneSr.color = new Color(1f, 1f, 1f, 0.95f);
            drone.cone = cone.transform;
            drone.ApplySurveillanceVisuals();
            var visual = Child(go, "Body", new Vector3(0, -0.6f, 0));
            drone.bodyRenderer = Renderer(visual, ctx.S(d + "security_drone_hover_01"), SortOrder.Flying);
            var bob = visual.AddComponent<Bob>();
            bob.amplitude = 0.05f;
            bob.frequency = 1.4f;
            drone.patrolLeft = ctx.Frames(d + "security_drone_patrol_left_", 4);
            drone.patrolRight = ctx.Frames(d + "security_drone_patrol_right_", 4);
            drone.hover = ctx.Frames(d + "security_drone_hover_", 4);
            drone.idle = ctx.Frames(d + "security_drone_idle_", 2);
            drone.alert = ctx.Frames(d + "security_drone_alert_", 4);
            return go;
        }

        /// <summary>Solid decoration; pivot at the bottom-left of its footprint (bottom row only collides).</summary>
        static GameObject BuildProp(BuildContext ctx, string name, string sprite, int width)
        {
            var go = new GameObject(name) { layer = Layers.Walls };
            Renderer(go, ctx.S(sprite), SortOrder.Objects);
            var box = go.AddComponent<BoxCollider2D>();
            box.size = new Vector2(width, 1f);
            box.offset = new Vector2(width * 0.5f, 0.5f);
            return go;
        }

        static GameObject BuildEventSystem()
        {
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            go.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
            go.AddComponent<StandaloneInputModule>();
#endif
            go.AddComponent<MenuNavigation>();
            return go;
        }

        // ================================================================== scenes
        public static void CreateScenes(BuildContext ctx)
        {
            ReloadPrefabs(ctx);
            int count = ctx.Config.levels.Length;
            for (int i = 0; i < count; i++)
            {
                ReloadPrefabs(ctx);
                BuildLevelScene(ctx, ctx.Config.levels[i]);
            }
            ReloadPrefabs(ctx);
            BuildMainMenuScene(ctx);
            ReloadPrefabs(ctx);
            BuildVictoryScene(ctx);
        }

        static Camera CreateCamera(Rect bounds)
        {
            var go = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = CameraSize;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = VoidColor;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 50f;
            go.transform.position = new Vector3(bounds.center.x, bounds.center.y, -10f);
            go.AddComponent<AudioListener>();
            var fitter = go.AddComponent<CameraFitter>();
            fitter.levelBounds = bounds;
            fitter.baseOrthographicSize = CameraSize;
            fitter.margin = 0f;
            return cam;
        }

        static Tilemap CreateTilemap(Transform grid, string name, int order, bool solid)
        {
            var go = new GameObject(name, typeof(Tilemap), typeof(TilemapRenderer));
            go.transform.SetParent(grid, false);
            var renderer = go.GetComponent<TilemapRenderer>();
            renderer.sortingOrder = order;
            renderer.mode = TilemapRenderer.Mode.Chunk;
            if (solid)
            {
                // Plain TilemapCollider2D: its per-tile shapes are rebuilt from the tile data whenever the scene
                // loads. (A CompositeCollider2D generated in batch mode was saved with empty paths and never
                // collided at runtime - caught by the PlayMode wall tests.)
                go.layer = Layers.Walls;
                go.AddComponent<TilemapCollider2D>();
            }
            return go.GetComponent<Tilemap>();
        }

        static Vector2 Center(LevelMap map, int row, int col) => GridUtil.CellCenter(map.ToCell(row, col));
        static Vector2 Corner(LevelMap map, int row, int col) => map.ToCell(row, col);

        static GameObject Place(GameObject prefab, Vector2 pos, Transform parent)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.position = pos;
            return go;
        }

        class WorldResult
        {
            public GameObject Player;
            public readonly List<CodeChip> Chips = new List<CodeChip>();
            public readonly List<PressurePlate> Plates = new List<PressurePlate>();
            public readonly List<PushableCrate> Crates = new List<PushableCrate>();
            public readonly List<SecurityGate> Gates = new List<SecurityGate>();
            public SecurityDrone Drone;
            public CameraFitter Fitter;
        }

        /// <summary>Builds camera, tilemaps and every map object. Shared by the levels and the menu backdrop.</summary>
        static WorldResult BuildWorld(BuildContext ctx, LevelMap map, bool decorative)
        {
            // NewScene() unloads assets referenced only from managed code; reload the tiles after it.
            ctx.ReloadTiles();
            var result = new WorldResult();
            result.Fitter = CreateCamera(new Rect(0, 0, map.Width, map.Height)).GetComponent<CameraFitter>();

            var grid = new GameObject("Grid", typeof(Grid)).transform;
            var floor = CreateTilemap(grid, "Floor", SortOrder.Floor, false);
            var walls = CreateTilemap(grid, "Walls", SortOrder.Walls, true);
            var world = new GameObject("World").transform;

            for (int row = 0; row < map.Height; row++)
            for (int col = 0; col < map.Width; col++)
            {
                char t = map.TerrainAt(row, col);
                if (t == ' ') continue;
                var cell = (Vector3Int)map.ToCell(row, col);
                var tile = ctx.Tile(map.TileKey(row, col));
                // gate cells are drawn (under the door sprite) but must not collide once the gate opens
                if (LevelMap.IsWallTerrain(t) && t != 'G') walls.SetTile(cell, tile);
                else floor.SetTile(cell, tile);
            }
            floor.CompressBounds();
            walls.CompressBounds();
            if (floor.GetUsedTilesCount() == 0 || walls.GetUsedTilesCount() == 0)
                throw new Exception("Tilemap generation failed: no tiles were placed.");

            for (int row = 0; row < map.Height; row++)
            for (int col = 0; col < map.Width; col++)
            {
                char ch = map.At(row, col);
                Vector2 pos = Center(map, row, col);
                bool firstOfRun = map.At(row, col - 1) != ch;
                switch (ch)
                {
                    case 'P':
                        if (!decorative) result.Player = Place(ctx.Player, pos, world);
                        break;
                    case 'C':
                    {
                        var chip = Place(ctx.Chip, pos, world).GetComponent<CodeChip>();
                        chip.decorative = decorative;
                        result.Chips.Add(chip);
                        break;
                    }
                    case 'B':
                        result.Crates.Add(Place(ctx.Crate, pos, world).GetComponent<PushableCrate>());
                        break;
                    case 'O':
                        result.Plates.Add(Place(ctx.Plate, pos, world).GetComponent<PressurePlate>());
                        break;
                    case 'r':
                        Place(ctx.Rack, Corner(map, row, col), world);
                        break;
                    case 't':
                        if (firstOfRun) Place(ctx.Console, Corner(map, row, col), world);
                        break;
                    case 'm':
                        if (firstOfRun) Place(ctx.Machine, Corner(map, row, col), world);
                        break;
                    case 'G':
                        if (firstOfRun)
                        {
                            // 2x2 gate: door row (G) plus the exit row above it (X); placed at the block centre
                            var gate = Place(ctx.Gate, pos + new Vector2(0.5f, 0.5f), world).GetComponent<SecurityGate>();
                            gate.finalGate = map.FinalGate;
                            if (map.FinalGate) gate.doorRenderer.sprite = gate.finalLampFrames[0];
                            result.Gates.Add(gate);
                        }
                        break;
                    case 'X':
                        if (firstOfRun)
                        {
                            Place(ctx.ExitPrefab, pos + new Vector2(0.5f, 0f), world);
                            var blocker = new GameObject("ExitBlocker") { layer = Layers.Walls };
                            blocker.transform.SetParent(world, false);
                            blocker.transform.position = pos + new Vector2(0.5f, 1f);
                            blocker.AddComponent<BoxCollider2D>().size = new Vector2(2f, 1f);
                        }
                        break;
                }
            }

            var waypoints = map.DroneWaypoints();
            var start = map.DroneStart();
            if (waypoints.Count >= 2 && start.HasValue)
            {
                var drone = Place(ctx.Drone, start.Value, world).GetComponent<SecurityDrone>();
                drone.waypoints = waypoints.ToArray();
                drone.speed = map.DroneSpeed;
                drone.loop = map.DroneLoop;
                drone.decorative = decorative;
                drone.hasStartPosition = map.DroneHasStart;
                drone.startPosition = start.Value;
                drone.startFacingRight = map.DroneFacesRight;
                result.Drone = drone;
            }
            return result;
        }

        static void BuildLevelScene(BuildContext ctx, GameConfig.LevelInfo info)
        {
            var map = LevelMap.Parse(info.map.text);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var world = BuildWorld(ctx, map, false);

            var levelGo = new GameObject("Level");
            var level = levelGo.AddComponent<LevelManager>();
            var objectives = levelGo.AddComponent<ObjectiveManager>();
            objectives.requiredChips = map.ChipsRequired;
            objectives.plates = world.Plates.ToArray();
            CountdownTimer timer = null;
            if (map.TimerSeconds > 0f)
            {
                timer = levelGo.AddComponent<CountdownTimer>();
                timer.duration = map.TimerSeconds;
            }
            foreach (var gate in world.Gates)
            {
                gate.objectives = objectives;
                gate.requireChips = map.ChipsRequired > 0;
                gate.plates = world.Plates.ToArray();
            }

            var ui = (GameObject)PrefabUtility.InstantiatePrefab(ctx.GameplayUI);
            PrefabUtility.InstantiatePrefab(ctx.EventSystem);

            level.levelNumber = info.number;
            level.titleKey = map.TitleKey;
            level.introKey = map.IntroKey;
            level.isFinalLevel = info.number == ctx.Config.LevelCount;
            level.mapAsset = info.map;
            level.player = world.Player != null ? world.Player.GetComponent<PlayerMovement>() : null;
            level.objectives = objectives;
            level.timer = timer;
            level.gates = world.Gates.ToArray();
            level.ui = ui.GetComponent<GameplayUI>();
            level.cameraFitter = world.Fitter;
            level.hints = map.Hints.Select(h => new LevelHint
            {
                trigger = (HintTrigger)Enum.Parse(typeof(HintTrigger), h.Trigger),
                delay = h.Delay,
                key = h.Key
            }).ToArray();

            string path = $"Assets/Scenes/Levels/{info.sceneName}.unity";
            ProjectBuilder.EnsureFolderFor(path);
            EditorSceneManager.SaveScene(scene, path);
            Debug.Log($"[EscapeCode] Built {path} ({map.Width}x{map.Height})");
        }

        static void BuildMainMenuScene(BuildContext ctx)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // design: the main menu background is the Level 1 room
            var map = LevelMap.Parse(ctx.Config.levels[0].map.text);
            BuildWorld(ctx, map, true);

            const string e = "Characters/ECHO/";
            var echo = new GameObject("ECHO (menu)");
            echo.transform.position = GridUtil.CellCenter(new Vector2Int(12, 3));
            var spriteGo = new GameObject("Sprite");
            spriteGo.transform.SetParent(echo.transform, false);
            spriteGo.transform.localPosition = new Vector3(0, -0.38f, 0);
            var sr = Renderer(spriteGo, ctx.S(e + "echo_idle_down_01"), SortOrder.Objects);
            var shadowGo = new GameObject("Shadow");
            shadowGo.transform.SetParent(echo.transform, false);
            shadowGo.transform.localPosition = new Vector3(0, -0.38f, 0);
            Renderer(shadowGo, ctx.S(e + "echo_shadow"), SortOrder.Shadow);
            var anim = echo.AddComponent<PlayerAnimation>();
            anim.spriteRenderer = sr;
            anim.unscaledTime = true;
            anim.idleDown = ctx.Frames(e + "echo_idle_down_", 6);
            anim.idleUp = ctx.Frames(e + "echo_idle_up_", 6);
            anim.idleLeft = ctx.Frames(e + "echo_idle_left_", 6);
            anim.idleRight = ctx.Frames(e + "echo_idle_right_", 6);
            anim.walkDown = ctx.Frames(e + "echo_walk_down_", 6);
            anim.walkUp = ctx.Frames(e + "echo_walk_up_", 6);
            anim.walkLeft = ctx.Frames(e + "echo_walk_left_", 6);
            anim.walkRight = ctx.Frames(e + "echo_walk_right_", 6);
            var wander = echo.AddComponent<MenuEchoWander>();
            Vector2 C(int x, int y) => GridUtil.CellCenter(new Vector2Int(x, y));
            wander.points = new[] { C(12, 3), C(17, 3), C(17, 5), C(12, 5) };

            ScreenBuilder.BuildMainMenu(ctx.Config.levels.Select(l => l.preview).ToList());
            PrefabUtility.InstantiatePrefab(ctx.EventSystem);
            string path = ProjectBuilder.SceneOrder[0];
            ProjectBuilder.EnsureFolderFor(path);
            EditorSceneManager.SaveScene(scene, path);
            Debug.Log("[EscapeCode] Built " + path);
        }

        static void BuildVictoryScene(BuildContext ctx)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = VoidColor;
            camGo.transform.position = new Vector3(0, 0, -10);
            camGo.AddComponent<AudioListener>();
            ScreenBuilder.BuildVictory(ctx.S("Branding/level_05_solved"),
                ctx.Config.fx.finalEscape,
                ctx.Frames("Characters/ECHO/echo_victory_", 8));
            PrefabUtility.InstantiatePrefab(ctx.EventSystem);
            string path = ProjectBuilder.SceneOrder[ProjectBuilder.SceneOrder.Length - 1];
            ProjectBuilder.EnsureFolderFor(path);
            EditorSceneManager.SaveScene(scene, path);
            Debug.Log("[EscapeCode] Built " + path);
        }
    }
}
