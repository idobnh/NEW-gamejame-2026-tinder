using System.IO;
using System.Linq;
using Jam.View;
using UnityEditor;
using UnityEngine;

namespace Jam.Editor
{
    /// <summary>
    /// Portraits need no manual setup: anything dropped into Assets/Art/Portraits is imported as a
    /// single sprite (at most 512 px, compressed, with mipmaps), and the PortraitLibrary asset is refilled
    /// with the portraits directly in that folder; a subfolder keeps an unused alternative set. Also
    /// draws the placeholder silhouettes used until the artists' portraits arrive.
    /// </summary>
    public sealed class PortraitImporter : AssetPostprocessor
    {
        const string PortraitFolder = "Assets/Art/Portraits";
        const string PlaceholderFolder = "Assets/Art/Generated/Placeholders";
        const string LibraryPath = "Assets/Config/PortraitLibrary.asset";
        const int PlaceholderSize = 256;

        static bool IsPortrait(string path) => path.StartsWith(PortraitFolder + "/");

        void OnPreprocessTexture()
        {
            if (!IsPortrait(assetPath)) return;
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.maxTextureSize = 512;
            importer.textureCompression = TextureImporterCompression.Compressed;
            // Cards shrink as the board grows: mipmaps keep the outlines from shimmering.
            importer.mipmapEnabled = true;
            importer.alphaIsTransparency = true;
        }

        static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            if (imported.Concat(deleted).Concat(moved).Concat(movedFrom).Any(IsPortrait))
                EditorApplication.delayCall += RefreshPortraits;
        }

        [MenuItem("Jam/Refresh Portraits")]
        public static void RefreshPortraits()
        {
            var library = AssetDatabase.LoadAssetAtPath<PortraitLibrary>(LibraryPath);
            if (library == null)
            {
                library = ScriptableObject.CreateInstance<PortraitLibrary>();
                AssetDatabase.CreateAsset(library, LibraryPath);
            }

            library.portraits = Sprites(PortraitFolder);
            library.placeholders = Sprites(PlaceholderFolder);
            EditorUtility.SetDirty(library);
            AssetDatabase.SaveAssetIfDirty(library);
            Debug.Log($"Portrait library: {library.portraits.Count} portraits, {library.placeholders.Count} placeholders.");
        }

        // Only the sprites directly in the folder: subfolders hold alternative sets that aren't in use
        // (Portraits/Colored Background), so a character never shows up twice in two versions.
        static System.Collections.Generic.List<Sprite> Sprites(string folder) =>
            AssetDatabase.IsValidFolder(folder)
                ? AssetDatabase.FindAssets("t:Sprite", new[] { folder })
                    .Select(AssetDatabase.GUIDToAssetPath)
                    .Where(path => Path.GetDirectoryName(path)?.Replace('\\', '/') == folder)
                    .Distinct()
                    .OrderBy(path => path)
                    .Select(AssetDatabase.LoadAssetAtPath<Sprite>)
                    .Where(sprite => sprite != null)
                    .ToList()
                : new System.Collections.Generic.List<Sprite>();

        // Muted backgrounds, kept away from the trait hues (blue, orange, purple) so a portrait never
        // reads as a trait: hue in degrees, saturation, value.
        static readonly Vector3[] Backgrounds =
        {
            new(95, 0.25f, 0.55f), new(150, 0.22f, 0.52f), new(175, 0.20f, 0.50f), new(340, 0.22f, 0.55f),
            new(60, 0.25f, 0.50f), new(120, 0.18f, 0.48f), new(0, 0.18f, 0.52f), new(30, 0.06f, 0.50f),
        };

        [MenuItem("Jam/Generate Placeholder Portraits")]
        public static void GeneratePlaceholders()
        {
            Directory.CreateDirectory(PlaceholderFolder);
            for (int i = 0; i < Backgrounds.Length; i++)
            {
                var b = Backgrounds[i];
                var background = Color.HSVToRGB(b.x / 360f, b.y, b.z);
                var figure = Color.Lerp(background, Color.white, 0.62f);
                var hair = Color.Lerp(background, Color.black, 0.35f);
                // Vary the build a little so placeholders can be told apart.
                float headWidth = 46f + (i % 3) * 5f;
                float headHeight = 54f + (i % 2) * 6f;
                float shoulderWidth = 92f + (i % 4) * 7f;
                bool hasHair = i % 2 == 0;
                var pixels = new Color32[PlaceholderSize * PlaceholderSize];
                for (int y = 0; y < PlaceholderSize; y++)
                {
                    for (int x = 0; x < PlaceholderSize; x++)
                    {
                        var p = new Vector2(x + 0.5f, y + 0.5f);
                        var colour = background;
                        var head = new Vector2(128f, 150f);
                        float body = Ellipse(p, new Vector2(128f, -6f), new Vector2(shoulderWidth, 84f));
                        float face = Ellipse(p, head, new Vector2(headWidth, headHeight));
                        colour = Color.Lerp(colour, figure, Coverage(body));
                        colour = Color.Lerp(colour, figure, Coverage(face));
                        if (hasHair)
                        {
                            // A cap of hair: the top of a slightly larger head, above the hairline.
                            float cap = Mathf.Max(Ellipse(p, head + Vector2.up * 6f, new Vector2(headWidth + 5f, headHeight + 4f)), head.y + 14f - p.y);
                            colour = Color.Lerp(colour, hair, Coverage(cap));
                        }
                        pixels[y * PlaceholderSize + x] = colour;
                    }
                }

                var texture = new Texture2D(PlaceholderSize, PlaceholderSize, TextureFormat.RGBA32, false);
                texture.SetPixels32(pixels);
                texture.Apply();
                var path = $"{PlaceholderFolder}/Placeholder{i + 1:00}.png";
                File.WriteAllBytes(path, texture.EncodeToPNG());
                Object.DestroyImmediate(texture);

                AssetDatabase.ImportAsset(path);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = PlaceholderSize;
                importer.mipmapEnabled = false;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.SaveAndReimport();
            }

            RefreshPortraits();
        }

        // Roughly the signed distance to an ellipse's edge, in pixels: negative inside.
        static float Ellipse(Vector2 p, Vector2 centre, Vector2 radii)
        {
            var q = new Vector2((p.x - centre.x) / radii.x, (p.y - centre.y) / radii.y);
            return (q.magnitude - 1f) * Mathf.Min(radii.x, radii.y);
        }

        static float Coverage(float distance) => Mathf.Clamp01(0.5f - distance);
    }
}
