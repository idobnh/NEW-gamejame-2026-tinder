using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Jam.Editor
{
    /// <summary>
    /// Draws the placeholder shapes (trait icons, the card's rounded rectangle, the heart) as white
    /// 128 x 128 PNGs into Assets/Art/Generated, with anti-aliased edges, and imports them as
    /// sprites at 128 pixels per unit (1 world unit). Tint them with SpriteRenderer.color. Run it
    /// once and commit the PNGs; an artist can replace a PNG to restyle every card. Rewriting a PNG
    /// keeps its .meta, so references to it stay intact.
    /// </summary>
    public static class ShapeSpriteGenerator
    {
        const string Folder = "Assets/Art/Generated";
        const int Size = 128;
        const int RoundedCornerRadius = 12;
        const float HeartScale = 100f;

        [MenuItem("Jam/Generate Shape Sprites")]
        public static void Generate()
        {
            Write("CardCircle", p => p.magnitude - 62f);
            Write("CardSquare", p => BoxDistance(p, 0));
            // A 9-slice border just past the corner lets the board background stretch it.
            Write("CardRoundedRectangle", p => BoxDistance(p, RoundedCornerRadius), RoundedCornerRadius + 4);
            // The maximum signed distance to the three sides gives a one-pixel edge.
            Write("CardTriangle", p => Mathf.Max(-61f - p.y, (2f * Mathf.Abs(p.x) + p.y - 61f) / Mathf.Sqrt(5f)));
            Write("Heart", p => HeartDistance(new Vector2(p.x, p.y + 0.52f * HeartScale) / HeartScale) * HeartScale);
            Write("Cross", CrossDistance);
            AssetDatabase.Refresh();
            Debug.Log($"Generated the shape sprites in {Folder}.");
        }

        static float BoxDistance(Vector2 point, float radius)
        {
            var corner = new Vector2(Mathf.Abs(point.x), Mathf.Abs(point.y)) - Vector2.one * (62f - radius);
            return Vector2.Max(corner, Vector2.zero).magnitude + Mathf.Min(Mathf.Max(corner.x, corner.y), 0f) - radius;
        }

        // Two rounded bars crossing at the centre, for a bad match.
        static float CrossDistance(Vector2 p)
        {
            p = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y));
            float along = Mathf.Clamp((p.x + p.y) * 0.5f, 0f, 40f);
            return (p - new Vector2(along, along)).magnitude - 13f;
        }

        // Heart about 1 unit tall with its point at the origin (after Inigo Quilez's heart distance).
        static float HeartDistance(Vector2 p)
        {
            p.x = Mathf.Abs(p.x);
            if (p.y + p.x > 1f)
                return (p - new Vector2(0.25f, 0.75f)).magnitude - Mathf.Sqrt(2f) / 4f;
            float toTop = (p - new Vector2(0f, 1f)).sqrMagnitude;
            float toDiagonal = (p - Vector2.one * (0.5f * Mathf.Max(p.x + p.y, 0f))).sqrMagnitude;
            return Mathf.Sqrt(Mathf.Min(toTop, toDiagonal)) * Mathf.Sign(p.x - p.y);
        }

        static void Write(string name, Func<Vector2, float> distance, int border = 0)
        {
            var pixels = new Color32[Size * Size];
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    var point = new Vector2(x + 0.5f - Size / 2, y + 0.5f - Size / 2);
                    float coverage = Mathf.Clamp01(0.5f - distance(point));
                    pixels[y * Size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(255 * coverage));
                }
            }

            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            texture.SetPixels32(pixels);
            texture.Apply();
            var path = $"{Folder}/{name}.png";
            File.WriteAllBytes(path, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);

            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = Size;
            importer.spriteBorder = Vector4.one * border;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.SaveAndReimport();
        }
    }
}
