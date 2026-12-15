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

        CardHover hover;
        CardDragger dragger;
        Texture2D shown;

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
        }

        void LateUpdate()
        {
            Show(dragger.IsDragging ? grab : hover.Hovered != null ? open : pointer);
        }

        void Show(Look look)
        {
            if (look.texture == shown) return;
            shown = look.texture;
            Cursor.SetCursor(look.texture, look.hotspot, CursorMode.Auto);
        }
    }
}
