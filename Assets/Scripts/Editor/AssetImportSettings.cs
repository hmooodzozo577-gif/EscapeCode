using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace EscapeCode.EditorTools
{
    /// <summary>
    /// Import rules for everything under Assets/Art and Assets/Audio, so replacement art/audio with the
    /// same file name is configured automatically:
    /// - Sprites: point filtering, no compression, 32 px per unit (UI: 50), centered pivot, plus per-file
    ///   pivots / 9-slice borders from Assets/Art/sprite_settings.json (written by Tools/gen_art.py).
    /// - Audio: SFX decompressed on load, music streamed (Vorbis).
    /// </summary>
    public class AssetImportSettings : AssetPostprocessor
    {
        [Serializable]
        class Entry
        {
            public string path;
            public float[] pivot;
            public int[] border;
            public string filter;
        }

        [Serializable]
        class SettingsFile
        {
            public float gameplayPixelsPerUnit = 32f;
            public float uiPixelsPerUnit = 33.333f;
            public Entry[] files = new Entry[0];
        }

        const string SettingsPath = "Assets/Art/sprite_settings.json";
        static SettingsFile cached;
        static DateTime cachedStamp;

        static SettingsFile LoadSettings()
        {
            string full = Path.GetFullPath(SettingsPath);
            if (!File.Exists(full)) return new SettingsFile();
            var stamp = File.GetLastWriteTimeUtc(full);
            if (cached == null || stamp != cachedStamp)
            {
                cached = JsonUtility.FromJson<SettingsFile>(File.ReadAllText(full)) ?? new SettingsFile();
                cachedStamp = stamp;
            }
            return cached;
        }

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/Art/", StringComparison.Ordinal)) return;
            var settings = LoadSettings();
            Entry entry = null;
            if (settings.files != null)
                foreach (var e in settings.files)
                    if (e != null && e.path == assetPath) { entry = e; break; }

            var importer = (TextureImporter)assetImporter;
            // UI art is drawn for a 640x360 layout; ~33.3 px per unit shows each pixel at 3x on the 1080p canvas.
            bool ui = assetPath.StartsWith("Assets/Art/UI/", StringComparison.Ordinal)
                      || assetPath.StartsWith("Assets/Art/Branding/", StringComparison.Ordinal)
                      || assetPath.StartsWith("Assets/Art/Generated/ui_", StringComparison.Ordinal)
                      || assetPath.StartsWith("Assets/Art/Generated/Icons/", StringComparison.Ordinal);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = ui ? settings.uiPixelsPerUnit : settings.gameplayPixelsPerUnit;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.filterMode = entry != null && entry.filter == "bilinear" ? FilterMode.Bilinear : FilterMode.Point;

            var s = new TextureImporterSettings();
            importer.ReadTextureSettings(s);
            s.spriteMeshType = SpriteMeshType.FullRect;
            if (entry != null && entry.pivot != null && entry.pivot.Length == 2)
            {
                s.spriteAlignment = (int)SpriteAlignment.Custom;
                s.spritePivot = new Vector2(entry.pivot[0], entry.pivot[1]);
            }
            else
            {
                s.spriteAlignment = (int)SpriteAlignment.Center;
                s.spritePivot = new Vector2(0.5f, 0.5f);
            }
            s.spriteBorder = entry != null && entry.border != null && entry.border.Length == 4
                ? new Vector4(entry.border[0], entry.border[1], entry.border[2], entry.border[3])
                : Vector4.zero;
            importer.SetTextureSettings(s);
        }

        void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith("Assets/Audio/", StringComparison.Ordinal)) return;
            var importer = (AudioImporter)assetImporter;
            bool music = assetPath.Contains("/Music/");
            var s = importer.defaultSampleSettings;
            s.loadType = music ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = music ? 0.6f : 0.85f;
            importer.defaultSampleSettings = s;
            importer.forceToMono = true;
            importer.loadInBackground = music;
        }
    }
}
