using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.Tilemaps;

namespace EscapeCode.EditorTools
{
    /// <summary>Everything the generators need, loaded once per build (and re-fetched after scene switches).</summary>
    public class BuildContext
    {
        public readonly Dictionary<string, Sprite> Sprites = new Dictionary<string, Sprite>();
        public readonly Dictionary<string, Tile> Tiles = new Dictionary<string, Tile>();
        public TMP_FontAsset Font;
        public TMP_FontAsset DisplayFont;
        public GameConfig Config;
        public UIStyle Style;
        public PhysicsMaterial2D NoFriction;
        public GameObject Player, Chip, Crate, Plate, Gate, Drone, ExitPrefab, Rack, Console, Machine, GameplayUI, EventSystem;

        public Sprite S(string rel)
        {
            if (Sprites.TryGetValue(rel, out var s) && s != null) return s;
            s = AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Art/{rel}.png");
            if (s == null) Debug.LogWarning($"[EscapeCode] Missing sprite Assets/Art/{rel}.png");
            Sprites[rel] = s;
            return s;
        }

        /// <summary>Frames "prefix01".."prefixNN" (design package numbering starts at 01).</summary>
        public Sprite[] Frames(string prefix, int count)
        {
            var list = new Sprite[count];
            for (int i = 0; i < count; i++) list[i] = S($"{prefix}{i + 1:00}");
            return list;
        }

        /// <summary>
        /// Re-fetches every tile asset from disk. Opening a new scene unloads assets referenced only from code,
        /// which invalidates Tile objects created or loaded earlier in the same session.
        /// </summary>
        public void ReloadTiles()
        {
            Tiles.Clear();
            foreach (var guid in AssetDatabase.FindAssets("t:Tile", new[] { ProjectBuilder.TilesFolder }))
            {
                var tile = AssetDatabase.LoadAssetAtPath<Tile>(AssetDatabase.GUIDToAssetPath(guid));
                if (tile != null) Tiles[tile.name] = tile;
            }
            if (Tiles.Count == 0) throw new Exception("No tile assets found in " + ProjectBuilder.TilesFolder);
        }

        public Tile Tile(string name)
        {
            if (name != null && Tiles.TryGetValue(name, out var t) && t != null) return t;
            throw new Exception("Missing tile asset: " + name);
        }
    }

    /// <summary>
    /// One-click (or batch-mode) generator for the whole game: project settings, tiles, fonts, config,
    /// prefabs, all seven scenes and build settings, followed by validation.
    /// Menu: EscapeCode > 1. Build Everything.
    /// Batch: Unity -batchmode -projectPath . -executeMethod EscapeCode.EditorTools.ProjectBuilder.BatchBuildAll
    /// </summary>
    public static class ProjectBuilder
    {
        public const string ConfigPath = "Assets/Resources/GameConfig.asset";
        public const string LocalizationPath = "Assets/Localization/strings.txt";
        public const string BodyFontSource = "Assets/Fonts/IBMPlexSansArabic-Bold.ttf";
        public const string DisplayFontSource = "Assets/Fonts/BalooBhaijaan2-Bold.ttf";
        public const string BodyFontAsset = "Assets/Fonts/TMP/IBMPlexSansArabic-Bold SDF.asset";
        public const string DisplayFontAsset = "Assets/Fonts/TMP/BalooBhaijaan2-Bold SDF.asset";
        public const string TilesFolder = "Assets/Art/Environment/Tiles/Assets";
        public static readonly string[] SceneOrder =
        {
            "Assets/Scenes/MainMenu/MainMenu.unity",
            "Assets/Scenes/Levels/Level01.unity",
            "Assets/Scenes/Levels/Level02.unity",
            "Assets/Scenes/Levels/Level03.unity",
            "Assets/Scenes/Levels/Level04.unity",
            "Assets/Scenes/Levels/Level05.unity",
            "Assets/Scenes/Results/Victory.unity"
        };

        [MenuItem("EscapeCode/1. Build Everything (assets, prefabs, scenes)", priority = 1)]
        public static void BuildAllMenu()
        {
            var report = BuildAll();
            EditorUtility.DisplayDialog("EscapeCode", report.Ok
                ? "Project generated and validated successfully."
                : $"Generated with {report.Errors.Count} validation error(s). See the Console.", "OK");
        }

        public static void BatchBuildAll()
        {
            int code = 1;
            try
            {
                code = BuildAll().Ok ? 0 : 2;
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
            EditorApplication.Exit(code);
        }

        public static void BatchBuildAllAndPlayer()
        {
            int code = 1;
            try
            {
                var report = BuildAll();
                code = report.Ok ? (BuildScript.BuildWindows() ? 0 : 3) : 2;
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
            EditorApplication.Exit(code);
        }

        public static LevelValidator.Report BuildAll()
        {
            Debug.Log("[EscapeCode] ==== Build Everything ====");
            ConfigureProject();
            AssetDatabase.Refresh();
            AssetDatabase.ImportAsset("Assets/Art", ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset("Assets/Audio", ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);

            var table = AssetDatabase.LoadAssetAtPath<TextAsset>(LocalizationPath);
            if (table == null) throw new Exception("Localization table missing: " + LocalizationPath);
            LocalizationManager.LoadTable(table.text);

            var ctx = new BuildContext();
            CreateTiles(ctx);
            ctx.Font = CreateFontAsset(BodyFontSource, BodyFontAsset, table.text, true);
            ctx.DisplayFont = CreateFontAsset(DisplayFontSource, DisplayFontAsset, table.text, false);
            ctx.NoFriction = CreatePhysicsMaterial();
            ctx.Style = CreateStyle(ctx);
            UIFactory.Style = ctx.Style;
            ctx.Config = CreateConfig(ctx, table);
            WorldBuilder.CreatePrefabs(ctx);
            WorldBuilder.CreateScenes(ctx);
            SetBuildScenes();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            var report = LevelValidator.ValidateAll();
            report.Log();
            Debug.Log("[EscapeCode] ==== Build Everything finished: " + (report.Ok ? "OK" : report.Errors.Count + " error(s)") + " ====");
            return report;
        }

        // ------------------------------------------------------------------ project settings
        public static void ConfigureProject()
        {
            var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = tagManager.FindProperty("layers");
            for (int i = 0; i < Layers.Names.Length; i++)
                layers.GetArrayElementAtIndex(Layers.Player + i).stringValue = Layers.Names[i];
            tagManager.ApplyModifiedPropertiesWithoutUndo();

            PlayerSettings.companyName = "Mohammed Ziyad";
            PlayerSettings.productName = "EscapeCode";
            PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;
            PlayerSettings.allowFullscreenSwitch = true;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Branding/app_icon_256.png");
            if (icon != null) PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);

            GraphicsSettings.transparencySortMode = TransparencySortMode.CustomAxis;
            GraphicsSettings.transparencySortAxis = new Vector3(0f, 1f, 0f);
            Physics2D.gravity = Vector2.zero;
            EditorSettings.serializationMode = SerializationMode.ForceText;
        }

        static void EnsureFolder(string folder)
        {
            folder = folder.Replace('\\', '/').TrimEnd('/');
            if (AssetDatabase.IsValidFolder(folder)) return;
            string parent = Path.GetDirectoryName(folder)?.Replace('\\', '/');
            if (!string.IsNullOrEmpty(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }

        public static void EnsureFolderFor(string assetPath) => EnsureFolder(Path.GetDirectoryName(assetPath));

        // ------------------------------------------------------------------ tiles
        /// <summary>One Tile asset per sprite: generated wall tiles (Walls/, grid collider) and floors (Source/).</summary>
        static void CreateTiles(BuildContext ctx)
        {
            EnsureFolder(TilesFolder);
            var sources = new[] { ("Assets/Art/Environment/Tiles/Walls", Tile.ColliderType.Grid), ("Assets/Art/Environment/Tiles/Source", Tile.ColliderType.None) };
            int count = 0;
            foreach (var (folder, collider) in sources)
            {
                foreach (var guid in AssetDatabase.FindAssets("t:Sprite", new[] { folder }))
                {
                    var spritePath = AssetDatabase.GUIDToAssetPath(guid);
                    var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
                    string name = Path.GetFileNameWithoutExtension(spritePath);
                    string path = $"{TilesFolder}/{name}.asset";
                    var tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
                    if (tile == null)
                    {
                        tile = ScriptableObject.CreateInstance<Tile>();
                        AssetDatabase.CreateAsset(tile, path);
                    }
                    tile.sprite = sprite;
                    tile.colliderType = collider;
                    tile.color = Color.white;
                    EditorUtility.SetDirty(tile);
                    count++;
                }
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[EscapeCode] {count} tile assets ready.");
        }

        // ------------------------------------------------------------------ fonts
        static TMP_FontAsset CreateFontAsset(string sourcePath, string assetPath, string localizationTable, bool withArabic)
        {
            var source = AssetDatabase.LoadAssetAtPath<Font>(sourcePath);
            if (source == null) throw new Exception("Font missing: " + sourcePath);
            EnsureFolderFor(assetPath);
            AssetDatabase.DeleteAsset(assetPath);

            var font = TMP_FontAsset.CreateFontAsset(source, 72, 9, GlyphRenderMode.SDFAA, 2048, 2048, AtlasPopulationMode.Dynamic, true);
            font.name = Path.GetFileNameWithoutExtension(assetPath);
            font.TryAddCharacters(CollectCharacters(localizationTable, withArabic), out string missing);
            if (withArabic && !string.IsNullOrEmpty(missing))
                Debug.LogWarning($"[EscapeCode] {font.name} is missing {missing.Length} characters: {missing}");

            AssetDatabase.CreateAsset(font, assetPath);
            for (int i = 0; i < font.atlasTextures.Length; i++)
            {
                var tex = font.atlasTextures[i];
                if (tex == null) continue;
                tex.name = font.name + " Atlas " + i;
                AssetDatabase.AddObjectToAsset(tex, font);
            }
            font.material.name = font.name + " Material";
            AssetDatabase.AddObjectToAsset(font.material, font);
            EditorUtility.SetDirty(font);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(assetPath);
            font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);

            if (withArabic)
            {
                var settings = AssetDatabase.LoadAssetAtPath<TMP_Settings>("Assets/TextMesh Pro/Resources/TMP Settings.asset");
                if (settings != null)
                {
                    var so = new SerializedObject(settings);
                    var prop = so.FindProperty("m_defaultFontAsset");
                    if (prop != null) prop.objectReferenceValue = font;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }
            Debug.Log($"[EscapeCode] Font asset {font.name} created with {font.characterTable.Count} characters.");
            return font;
        }

        static string CollectCharacters(string table, bool withArabic)
        {
            var set = new SortedSet<char>();
            for (char c = (char)32; c < 127; c++) set.Add(c);
            foreach (char c in "×—–•…’“”«»©·") set.Add(c);
            if (withArabic)
            {
                foreach (char c in "؟،؛") set.Add(c);
                for (char c = 'ﺀ'; c <= 'ﻼ'; c++) set.Add(c);
                foreach (var line in table.Replace("\r", "").Split('\n'))
                {
                    var cols = line.Split('\t');
                    for (int i = 1; i < cols.Length; i++)
                        foreach (char c in ArabicShaper.Shape(cols[i].Replace("\\n", " ")))
                            if (!char.IsControl(c)) set.Add(c);
                }
            }
            var sb = new StringBuilder();
            foreach (var c in set) sb.Append(c);
            return sb.ToString();
        }

        static PhysicsMaterial2D CreatePhysicsMaterial()
        {
            const string path = "Assets/Materials/NoFriction.physicsMaterial2D";
            EnsureFolderFor(path);
            var mat = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(path);
            if (mat == null)
            {
                mat = new PhysicsMaterial2D("NoFriction");
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.friction = 0f;
            mat.bounciness = 0f;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // ------------------------------------------------------------------ style + config
        static UIStyle CreateStyle(BuildContext ctx)
        {
            Sprite[] Buttons(string kind) => new[]
            {
                ctx.S($"UI/Common/ui_button_{kind}_normal"), ctx.S($"UI/Common/ui_button_{kind}_hover"),
                ctx.S($"UI/Common/ui_button_{kind}_pressed"), ctx.S($"UI/Common/ui_button_{kind}_disabled")
            };
            var style = new UIStyle
            {
                font = ctx.Font,
                displayFont = ctx.DisplayFont,
                panel = ctx.S("UI/Common/ui_panel"),
                dialog = ctx.S("UI/Common/ui_dialog"),
                notification = ctx.S("UI/Common/ui_notification"),
                cardUnlocked = ctx.S("UI/Common/ui_level_card_unlocked"),
                cardLocked = ctx.S("UI/Common/ui_level_card_locked"),
                cardCompleted = ctx.S("UI/Common/ui_level_card_completed"),
                sliderTrack = ctx.S("UI/Common/ui_slider_track"),
                sliderFill = ctx.S("UI/Common/ui_slider_fill"),
                sliderHandle = ctx.S("UI/Common/ui_slider_handle"),
                toggleOff = ctx.S("UI/Common/ui_toggle_off"),
                toggleOn = ctx.S("UI/Common/ui_toggle_on"),
                warningVignette = ctx.S("UI/HUD/ui_warning_vignette"),
                keycap = ctx.S("Generated/ui_keycap"),
                divider = ctx.S("Generated/ui_divider"),
                white = ctx.S("Generated/ui_white"),
                vignette = ctx.S("Generated/vignette")
            };
            style.buttons[ButtonStyle.Primary] = Buttons("primary");
            style.buttons[ButtonStyle.Secondary] = Buttons("secondary");
            style.buttons[ButtonStyle.Danger] = Buttons("danger");
            foreach (var folder in new[] { "Assets/Art/UI/Icons", "Assets/Art/Generated/Icons" })
            foreach (var guid in AssetDatabase.FindAssets("t:Sprite", new[] { folder }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                style.icons[Path.GetFileNameWithoutExtension(path).Replace("icon_", "")] = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            }
            // aliases used by the screen builder
            style.icons["gear"] = style.Icon("settings");
            style.icons["globe"] = style.Icon("language");
            style.icons["speaker"] = style.Icon("sound");
            style.icons["screen"] = style.Icon("fullscreen");
            style.icons["logo_mark"] = ctx.S("Branding/logo_mark_x4");
            style.icons["logo"] = ctx.S("Branding/logo_primary_dark");
            style.icons["cover"] = ctx.S("Branding/cover_keyart_1920x1080");
            style.icons["glow"] = ctx.S("Generated/glow_soft");
            return style;
        }

        static AudioClip Clip(string rel)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Audio/{rel}.wav");
            if (clip == null) Debug.LogWarning("[EscapeCode] Missing audio clip " + rel);
            return clip;
        }

        static GameConfig CreateConfig(BuildContext ctx, TextAsset table)
        {
            EnsureFolderFor(ConfigPath);
            var cfg = AssetDatabase.LoadAssetAtPath<GameConfig>(ConfigPath);
            if (cfg == null)
            {
                cfg = ScriptableObject.CreateInstance<GameConfig>();
                AssetDatabase.CreateAsset(cfg, ConfigPath);
            }
            var levels = new List<GameConfig.LevelInfo>();
            for (int n = 1; n <= SaveData.LevelCount; n++)
            {
                levels.Add(new GameConfig.LevelInfo
                {
                    number = n,
                    sceneName = SceneNames.Level(n),
                    titleKey = $"level{n}.title",
                    preview = ctx.S($"UI/Previews/level_{n:00}_preview"),
                    map = AssetDatabase.LoadAssetAtPath<TextAsset>($"Assets/Levels/Data/Level{n:00}.txt")
                });
            }
            cfg.levels = levels.ToArray();
            cfg.localizationTable = table;
            cfg.font = ctx.Font;
            cfg.titleFont = ctx.DisplayFont;
            cfg.particleSprite = ctx.S("Generated/particle");
            cfg.glowSprite = ctx.S("Generated/glow_soft");
            cfg.fx = new FxLibrary
            {
                chipSparkle = ctx.Frames("Effects/fx_chip_sparkle_", 4),
                chipCollect = ctx.Frames("InteractiveObjects/CodeChips/code_chip_collect_", 6),
                droneCollision = ctx.Frames("Effects/fx_drone_collision_", 6),
                plateActivation = ctx.Frames("Effects/fx_plate_activation_", 4),
                finalEscape = ctx.Frames("Effects/fx_final_escape_", 8)
            };
            cfg.audio = new AudioLibrary
            {
                uiHover = Clip("SFX/sfx_ui_hover"),
                uiClick = Clip("SFX/sfx_ui_click"),
                uiBack = Clip("SFX/ui_back"),
                footstep = Clip("SFX/sfx_robot_step"),
                chipCollect = Clip("SFX/sfx_chip_collect"),
                cratePush = Clip("SFX/sfx_crate_push"),
                plateOn = Clip("SFX/sfx_plate_activate"),
                plateOff = Clip("SFX/plate_off"),
                gateOpen = Clip("SFX/sfx_gate_open"),
                gateClose = Clip("SFX/gate_close"),
                droneHum = Clip("SFX/sfx_drone_hover_loop"),
                droneAlert = Clip("SFX/sfx_drone_collision"),
                timerWarning = Clip("SFX/sfx_countdown_warning"),
                failure = Clip("SFX/sfx_failure"),
                levelComplete = Clip("SFX/sfx_level_complete"),
                victoryJingle = Clip("SFX/sfx_final_victory"),
                pause = Clip("SFX/pause"),
                musicMenu = Clip("Music/music_menu_ambient"),
                musicGameplay = Clip("Music/music_gameplay_loop"),
                musicVictory = Clip("Music/music_victory")
            };
            EditorUtility.SetDirty(cfg);
            return cfg;
        }

        public static void SetBuildScenes()
        {
            EditorBuildSettings.scenes = SceneOrder.Select(p => new EditorBuildSettingsScene(p, true)).ToArray();
        }
    }
}
