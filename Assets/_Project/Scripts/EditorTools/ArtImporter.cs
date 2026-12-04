using System;
using System.IO;
using FruitFactory.Gameplay.Data;
using FruitFactory.Gameplay.View;
using FruitFactory.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace FruitFactory.Editor
{
    /// <summary>
    /// Tools → Apply Art: переносит иллюстрации из папки ArtInbox (Docs/ART_REQUEST.md) в Art/Final, настраивает импорт,
    /// делает закрытые состояния цехов (серые, с замком) и силуэты фруктов и раскладывает всё по местам: тема UIRoot,
    /// FruitData, StationData, BoardView. Чего нет в Final — берётся процедурный кит из Art/Sprites/Greybox.
    /// Запускать повторно можно сколько угодно.
    /// </summary>
    internal static class ArtImporter
    {
        private const string Inbox = "ArtInbox";
        private const string Final = "Assets/_Project/Art/Final";
        private const string Greybox = "Assets/_Project/Art/Sprites/Greybox";
        private const int KitBorder = 44;

        private static readonly string[] Icons =
        {
            "icon_coin", "icon_star", "icon_settings", "icon_music", "icon_sound", "icon_vibration", "icon_language",
            "icon_gift", "icon_collection", "icon_backgrounds", "icon_ad", "icon_play", "icon_pause", "icon_close",
            "icon_back", "icon_info", "icon_lock", "icon_up",
        };

        [MenuItem("Tools/Apply Art")]
        public static void Run()
        {
            var copied = CopyInbox();
            AssetDatabase.Refresh();
            ImportKit();
            ApplyTheme();
            ApplyStations();
            ApplyFruits();
            ApplyBoard();
            AssetDatabase.SaveAssets();
            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[ArtImporter] Перенесено из {Inbox}: {copied}. Арт применён.");
        }

        private static int CopyInbox()
        {
            if (!Directory.Exists(Inbox))
                return 0;
            Directory.CreateDirectory(Final);
            var count = 0;
            foreach (var file in Directory.GetFiles(Inbox, "*.png"))
            {
                File.Copy(file, Path.Combine(Final, Path.GetFileName(file).ToLowerInvariant()), true);
                count++;
            }

            return count;
        }

        private static void ImportKit()
        {
            foreach (var file in Directory.GetFiles(Greybox + "/UI", "kit_*.png"))
            {
                var path = file.Replace('\\', '/');
                var toggle = path.Contains("toggle");
                MakeSprite(path, 100f, toggle ? Vector4.zero : new Vector4(KitBorder, KitBorder, KitBorder, KitBorder));
            }

            foreach (var name in Icons)
                MakeSprite(Greybox + "/UI/" + name + ".png", 100f, Vector4.zero);
        }

        private static void ApplyTheme()
        {
            var root = UnityEngine.Object.FindAnyObjectByType<UIRoot>();
            if (root == null)
            {
                Debug.LogError("[ArtImporter] В сцене нет UIRoot.");
                return;
            }

            var so = new SerializedObject(root);
            Set(so, "_theme.Panel", Kit("panel_wood"));
            Set(so, "_theme.Card", Kit("card_cream"));
            Set(so, "_theme.Pill", Kit("pill_dark"));
            Set(so, "_theme.Ribbon", Kit("ribbon"));
            Set(so, "_theme.ButtonGreen", Kit("btn_green"));
            Set(so, "_theme.ButtonBrown", Kit("btn_brown"));
            Set(so, "_theme.ButtonOrange", Kit("btn_orange"));
            Set(so, "_theme.ButtonGray", Kit("btn_gray"));
            Set(so, "_theme.ToggleOn", Kit("toggle_on"));
            Set(so, "_theme.ToggleOff", Kit("toggle_off"));
            foreach (var name in Icons)
                Set(so, "_theme." + ThemeField(name), Art(name, 100f) ?? Load(Greybox + "/UI/" + name + ".png"));
            Set(so, "_theme.LogoRu", Art("logo_ru", 100f));
            Set(so, "_theme.LogoEn", Art("logo_en", 100f));
            Set(so, "_theme.MenuBackgroundLandscape", Art("menu_bg_landscape", 100f));
            Set(so, "_theme.MenuBackgroundPortrait", Art("menu_bg_portrait", 100f));
            Set(so, "_theme.LeavesCorner", Art("leaves_corner", 100f));
            Set(so, "_theme.LeavesTitle", Art("leaves_title", 100f));
            Set(so, "_theme.ButtonPlay", Art("btn_play", 100f));
            so.ApplyModifiedProperties();
        }

        /// <summary>Цех: [закрыт (серый + замок), ур. 1, 2, 3] из одной картинки station_&lt;id&gt;.png.</summary>
        private static void ApplyStations()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:StationData"))
            {
                var station = AssetDatabase.LoadAssetAtPath<StationData>(AssetDatabase.GUIDToAssetPath(guid));
                var art = Art("station_" + station.id, 256f);
                if (art == null)
                    continue;
                var closedPath = $"{Final}/station_{station.id}_closed.png";
                MakeClosed(Path.Combine(Final, "station_" + station.id + ".png"), closedPath);
                var closed = MakeSprite(closedPath, 256f, Vector4.zero);
                station.sprites = new[] { closed, art, art, art };
                EditorUtility.SetDirty(station);
            }
        }

        /// <summary>Фрукт: fruit_XX_&lt;id&gt;.png и силуэт из его прозрачности.</summary>
        private static void ApplyFruits()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:FruitData"))
            {
                var fruit = AssetDatabase.LoadAssetAtPath<FruitData>(AssetDatabase.GUIDToAssetPath(guid));
                var name = $"fruit_{fruit.level:00}_{fruit.id}";
                var art = Art(name, 470f);
                if (art == null)
                    continue;
                var silhouettePath = $"{Final}/{name}_silhouette.png";
                MakeSilhouette(Path.Combine(Final, name + ".png"), silhouettePath);
                fruit.sprite = art;
                fruit.silhouette = MakeSprite(silhouettePath, 470f, Vector4.zero);
                EditorUtility.SetDirty(fruit);
            }
        }

        private static void ApplyBoard()
        {
            var view = UnityEngine.Object.FindAnyObjectByType<BoardView>();
            if (view == null)
                return;
            var so = new SerializedObject(view);
            Set(so, "_frameSprite", Kit("board_frame"));
            var worm = Art("worm", 512f);
            var bucket = Art("bucket", 512f);
            if (worm != null)
                Set(so, "_wormSprite", worm);
            if (bucket != null)
                Set(so, "_bucketSprite", bucket);
            so.ApplyModifiedProperties();

            var orders = UnityEngine.Object.FindAnyObjectByType<FruitFactory.UI.Orders.OrdersView>();
            if (orders != null)
            {
                var oso = new SerializedObject(orders);
                Set(oso, "_cardSprite", Kit("card_cream"));
                oso.ApplyModifiedProperties();
            }

            // Ящик-препятствие на клетке: box.png во всю клетку (клетка — 1 единица).
            var box = Art("box", 512f);
            if (box != null)
            {
                const string boxPrefab = "Assets/_Project/Prefabs/Board/BoxView.prefab";
                var root = PrefabUtility.LoadPrefabContents(boxPrefab);
                root.GetComponent<BoxView>().Renderer.sprite = box;
                PrefabUtility.SaveAsPrefabAsset(root, boxPrefab);
                PrefabUtility.UnloadPrefabContents(root);
            }

            var crate = Art("crate", 512f * 0.8f);
            var crateView = UnityEngine.Object.FindAnyObjectByType<CrateView>();
            if (crate != null && crateView != null)
            {
                var cso = new SerializedObject(crateView);
                var renderer = cso.FindProperty("_renderer").objectReferenceValue as SpriteRenderer;
                if (renderer != null)
                {
                    renderer.sprite = crate;
                    EditorUtility.SetDirty(renderer);
                }
            }
        }

        private static string ThemeField(string icon)
        {
            var parts = icon.Substring("icon_".Length).Split('_');
            var name = "Icon";
            foreach (var part in parts)
                name += char.ToUpperInvariant(part[0]) + part.Substring(1);
            return name;
        }

        private static Sprite Kit(string name) => Load($"{Greybox}/UI/kit_{name}.png");

        /// <summary>Иллюстрация из Final (с настройкой импорта) или null.</summary>
        private static Sprite Art(string name, float ppu)
        {
            var path = $"{Final}/{name}.png";
            return File.Exists(path) ? MakeSprite(path, ppu, Vector4.zero) : null;
        }

        private static Sprite Load(string path) => AssetDatabase.LoadAssetAtPath<Sprite>(path);

        private static Sprite MakeSprite(string path, float ppu, Vector4 border)
        {
            AssetDatabase.ImportAsset(path);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
                return null;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = ppu;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.spriteBorder = border;
            importer.textureCompression = TextureImporterCompression.Compressed;
            importer.maxTextureSize = path.Contains("menu_bg") ? 2048 : 1024;
            // Иллюстрации крупные: Crunch держит сборку в бюджете 12 МБ почти без потери качества.
            importer.crunchedCompression = path.StartsWith(Final);
            importer.compressionQuality = 50;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = border == Vector4.zero ? SpriteMeshType.Tight : SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
            return Load(path);
        }

        private static void Set(SerializedObject so, string property, UnityEngine.Object value)
        {
            var prop = so.FindProperty(property);
            if (prop == null)
            {
                Debug.LogWarning("[ArtImporter] Нет поля " + property);
                return;
            }

            prop.objectReferenceValue = value;
        }

        private static void MakeClosed(string source, string target)
        {
            var texture = Read(source);
            var lockTexture = Read(Greybox + "/UI/icon_lock.png");
            var pixels = texture.GetPixels32();
            for (var i = 0; i < pixels.Length; i++)
            {
                var p = pixels[i];
                var gray = (byte)((p.r * 30 + p.g * 59 + p.b * 11) / 100 * 0.75f);
                pixels[i] = new Color32(gray, gray, gray, p.a);
            }

            // Замок по центру, 45 % ширины.
            var size = texture.width * 45 / 100;
            var x0 = (texture.width - size) / 2;
            var y0 = (texture.height - size) / 2;
            for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
            {
                var l = lockTexture.GetPixelBilinear((x + 0.5f) / size, (y + 0.5f) / size);
                var index = (y0 + y) * texture.width + x0 + x;
                var p = (Color)pixels[index];
                pixels[index] = Color.Lerp(p, new Color(l.r, l.g, l.b, Mathf.Max(p.a, l.a)), l.a);
            }

            Write(texture, pixels, target);
        }

        private static void MakeSilhouette(string source, string target)
        {
            var texture = Read(source);
            var pixels = texture.GetPixels32();
            for (var i = 0; i < pixels.Length; i++)
                pixels[i] = new Color32(56, 44, 36, pixels[i].a);
            Write(texture, pixels, target);
        }

        private static Texture2D Read(string path)
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            texture.LoadImage(File.ReadAllBytes(path));
            return texture;
        }

        private static void Write(Texture2D texture, Color32[] pixels, string path)
        {
            texture.SetPixels32(pixels);
            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);
        }
    }
}
