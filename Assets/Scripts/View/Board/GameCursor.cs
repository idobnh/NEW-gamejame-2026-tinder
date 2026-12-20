using System.Collections.Generic;
using UnityEngine;

namespace Jam.View
{
    /// <summary>
    /// The mouse cursor: Cupid's frog hand. Pointing everywhere, open over a card that can be picked up,
    /// grabbing while a card is dragged. On the Board, next to the CardHover and CardDragger it reads.
    /// </summary>
    [RequireComponent(typeof(CardHover), typeof(CardDragger))]
    public sealed class GameCursor : MonoBehaviour
    {
        [System.Serializable]
        public struct Look
        {
            [Tooltip("A texture imported as Cursor.")]
            public Texture2D texture;
            [Tooltip("The pixel that points, from the texture's top-left corner.")]
            public Vector2 hotspot;
        }

        [Tooltip("Everywhere else: menus, buttons, the empty board.")]
        [SerializeField] Look pointer;
        [Tooltip("Over a card that can be picked up.")]
        [SerializeField] Look open;
        [Tooltip("While a card is dragged.")]
        [SerializeField] Look grab;

        [Tooltip("Size of all three cursor states relative to their original artwork.")]
        [SerializeField, Range(1f, 3f)] float sizeMultiplier = 1.5f;

        CardHover hover;
        CardDragger dragger;
        Texture2D shown;
        readonly Dictionary<Texture2D, Look> scaledLooks = new Dictionary<Texture2D, Look>();

        void Awake()
        {
            hover = GetComponent<CardHover>();
            dragger = GetComponent<CardDragger>();
        }

        void OnEnable() => Show(pointer);

        void OnDisable()
        {
            Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
            shown = null;
            foreach (var look in scaledLooks.Values)
                Destroy(look.texture);
            scaledLooks.Clear();
        }

        void LateUpdate()
        {
            Show(dragger.IsDragging ? grab : hover.Hovered != null ? open : pointer);
        }

        void Show(Look look)
        {
            if (look.texture == shown) return;
            shown = look.texture;
            if (look.texture != null && sizeMultiplier > 1f)
            {
                if (!scaledLooks.TryGetValue(look.texture, out var scaled))
                {
                    scaled = Enlarge(look);
                    scaledLooks.Add(look.texture, scaled);
                }
                look = scaled;
            }
            // Hardware cursors can be resized by the OS, hiding the requested size increase.
            Cursor.SetCursor(look.texture, look.hotspot, CursorMode.ForceSoftware);
        }

        Look Enlarge(Look look)
        {
            var source = look.texture;
            int width = Mathf.RoundToInt(source.width * sizeMultiplier);
            int height = Mathf.RoundToInt(source.height * sizeMultiplier);
            var pixels = source.GetPixels32();
            var enlarged = new Color32[width * height];
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                    enlarged[y * width + x] = pixels[(y * source.height / height) * source.width + x * source.width / width];
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = source.name + " Enlarged Cursor",
                filterMode = FilterMode.Point,
            };
            texture.SetPixels32(enlarged);
            texture.Apply();
            return new Look
            {
                texture = texture,
                hotspot = new Vector2(look.hotspot.x * width / source.width, look.hotspot.y * height / source.height),
            };
        }
    }
}
