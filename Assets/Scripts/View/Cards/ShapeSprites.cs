using System;
using UnityEngine;

namespace Jam.View
{
    public static class ShapeSprites
    {
        private const int Size = 128;
        public static Sprite Circle { get; private set; }
        public static Sprite Square { get; private set; }
        public static Sprite Triangle { get; private set; }
        public static Sprite RoundedRectangle { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            if (Circle != null) return;

            Circle = Create("Circle", p => p.magnitude - 62f);
            Square = Create("Square", p => BoxDistance(p, 0));
            RoundedRectangle = Create("Rounded Rectangle", p => BoxDistance(p, 12));
            // The maximum signed distance to the three sides gives a one-pixel edge.
            Triangle = Create("Triangle", p => Mathf.Max(-61f - p.y,
                (2f * Mathf.Abs(p.x) + p.y - 61f) / Mathf.Sqrt(5f)));
        }

        private static float BoxDistance(Vector2 point, float radius)
        {
            var corner = new Vector2(Mathf.Abs(point.x), Mathf.Abs(point.y))
                         - Vector2.one * (62f - radius);
            return Vector2.Max(corner, Vector2.zero).magnitude
                   + Mathf.Min(Mathf.Max(corner.x, corner.y), 0f) - radius;
        }

        private static Sprite Create(string name, Func<Vector2, float> distance)
        {
            var pixels = new Color32[Size * Size];
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    var point = new Vector2(x + 0.5f - Size / 2, y + 0.5f - Size / 2);
                    float coverage = Mathf.Clamp01(0.5f - distance(point));
                    pixels[y * Size + x] = new Color32(255, 255, 255,
                        (byte)Mathf.RoundToInt(255 * coverage));
                }
            }

            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
            {
                name = name, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp
            };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0, 0, Size, Size),
                new Vector2(0.5f, 0.5f), Size, 0, SpriteMeshType.FullRect);
            sprite.name = name;
            return sprite;
        }
    }
}
