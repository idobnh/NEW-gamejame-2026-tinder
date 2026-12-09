using System.IO;
using UnityEditor;
using UnityEngine;

namespace Jam.Editor
{
    /// <summary>
    /// Draws the dashed outline shown around the card a dragged card would match with, into a PNG
    /// under Assets/Art/Generated. Run it once and commit the PNG; change the constants and run it
    /// again to restyle the dashes, or replace the PNG with drawn art.
    /// </summary>
    public static class TargetOutlineGenerator
    {
        public const string Path = "Assets/Art/Generated/TargetOutlineDashed.png";

        // In card units: the card frame art is 1.4257 x 2 inside its Artwork object, with corners of
        // radius 0.164; the outline runs Padding outside it, so its corners are rounder by as much.
        const float CardWidth = 1.4257f;
        const float CardHeight = 2f;
        const float Padding = 0.09f;
        const float CornerRadius = 0.164f + Padding;
        const float LineWidth = 0.05f;
        const float DashLength = 0.16f;
        const float GapLength = 0.1f;
        const int PixelsPerUnit = 128;

        [MenuItem("Jam/Generate Target Outline")]
        public static void Generate()
        {
            float halfW = CardWidth / 2f + Padding, halfH = CardHeight / 2f + Padding;
            int margin = Mathf.CeilToInt(LineWidth * PixelsPerUnit) + 2;
            int width = Mathf.CeilToInt(halfW * 2f * PixelsPerUnit) + margin * 2;
            int height = Mathf.CeilToInt(halfH * 2f * PixelsPerUnit) + margin * 2;

            var shape = new RoundedRect(halfW - CornerRadius, halfH - CornerRadius, CornerRadius);
            // A whole number of dashes, so the pattern closes without a seam.
            int dashes = Mathf.Max(4, Mathf.RoundToInt(shape.Perimeter / (DashLength + GapLength)));
            float period = shape.Perimeter / dashes;
            float dash = period * DashLength / (DashLength + GapLength);
            float pixel = 1f / PixelsPerUnit;

            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                var p = new Vector2((x + 0.5f - width / 2f) * pixel, (y + 0.5f - height / 2f) * pixel);
                float stroke = Mathf.Clamp01((LineWidth / 2f - Mathf.Abs(shape.Distance(p))) / pixel + 0.5f);
                float along = Mathf.Repeat(shape.Along(p), period);
                float ends = Mathf.Clamp01(Mathf.Min(along, dash - along) / pixel + 0.5f);
                byte alpha = (byte)Mathf.RoundToInt(255f * stroke * ends);
                pixels[y * width + x] = new Color32(255, 255, 255, alpha);
            }

            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.SetPixels32(pixels);
            File.WriteAllBytes(Path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);

            AssetDatabase.ImportAsset(Path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(Path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = PixelsPerUnit;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }

        /// <summary>A rounded rectangle centred on the origin, with arc-length along its edge.</summary>
        readonly struct RoundedRect
        {
            readonly float innerX, innerY, radius;
            readonly float arc;

            public RoundedRect(float innerX, float innerY, float radius)
            {
                this.innerX = innerX;
                this.innerY = innerY;
                this.radius = radius;
                arc = Mathf.PI * radius / 2f;
            }

            public float Perimeter => 4f * innerX + 4f * innerY + 4f * arc;

            /// <summary>Signed distance to the edge: negative inside.</summary>
            public float Distance(Vector2 p)
            {
                var q = new Vector2(Mathf.Abs(p.x) - innerX, Mathf.Abs(p.y) - innerY);
                return Vector2.Max(q, Vector2.zero).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - radius;
            }

            /// <summary>Distance along the edge, clockwise from the left end of the top side.</summary>
            public float Along(Vector2 p)
            {
                float top = 2f * innerX, side = 2f * innerY;
                bool right = p.x > innerX, left = p.x < -innerX, up = p.y > innerY, down = p.y < -innerY;

                if (right && up) return top + Angle(p, innerX, innerY, Mathf.PI / 2f, -1f);
                if (right && down) return top + arc + side + Angle(p, innerX, -innerY, 0f, -1f);
                if (left && down) return 2f * top + 2f * arc + side + Angle(p, -innerX, -innerY, -Mathf.PI / 2f, -1f);
                if (left && up) return 2f * top + 3f * arc + 2f * side + Angle(p, -innerX, innerY, Mathf.PI, -1f);

                // On a straight side: pick the side whose edge is nearest.
                float toTop = innerY + radius - p.y, toBottom = p.y + innerY + radius;
                float toRight = innerX + radius - p.x, toLeft = p.x + innerX + radius;
                float nearest = Mathf.Min(Mathf.Min(toTop, toBottom), Mathf.Min(toRight, toLeft));
                if (nearest == toTop) return p.x + innerX;
                if (nearest == toRight) return top + arc + (innerY - p.y);
                if (nearest == toBottom) return top + 2f * arc + side + (innerX - p.x);
                return 2f * top + 3f * arc + side + (p.y + innerY);
            }

            float Angle(Vector2 p, float cx, float cy, float start, float direction)
            {
                float angle = Mathf.Atan2(p.y - cy, p.x - cx);
                float swept = Mathf.DeltaAngle(start * Mathf.Rad2Deg, angle * Mathf.Rad2Deg) * Mathf.Deg2Rad * direction;
                return Mathf.Clamp(swept, 0f, Mathf.PI / 2f) * radius;
            }
        }
    }
}
