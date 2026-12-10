using UnityEngine;

namespace Jam.View
{
    /// <summary>
    /// Depth for a layer of the table art (the scratches): as the board grows and the camera pulls
    /// back, the layer zooms out a little less than the table and the cards, so it seems to sit
    /// deeper; it zooms back in the same way as the board shrinks. It is only drawn inside the table
    /// (a SpriteMask on the table), and never gets smaller than the area it must cover, so no gap shows.
    /// Purely visual: nothing reads it.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class ParallaxLayer : MonoBehaviour
    {
        [SerializeField] private BoardBounds bounds;
        [Tooltip("The area this layer always covers (the table top), in the same parent.")]
        [SerializeField] private SpriteRenderer cover;
        [Tooltip("0: zooms with the table, as if painted on it. 1: keeps its size on screen, as if far away. " +
                 "In between, it zooms out less than the cards as the board grows.")]
        [SerializeField, Range(0f, 1f)] private float depth = 0.5f;
        [Tooltip("The layer's size on the starting board, compared with its art: above 1 leaves room for it to zoom out.")]
        [SerializeField, Min(0.1f)] private float startScale = 1.3f;

        private SpriteRenderer self;

        private void Awake() => self = GetComponent<SpriteRenderer>();

        private void LateUpdate()
        {
            if (bounds == null || self.sprite == null) return;
            // The table (this layer's parent) has grown by this much since the starting board.
            float grown = bounds.StartSize.x > 0f ? bounds.Size.x / bounds.StartSize.x : 1f;
            float scale = startScale * Mathf.Pow(Mathf.Max(grown, 0.01f), -depth);
            if (cover != null && cover.sprite != null)
            {
                Vector2 need = Vector2.Scale(cover.sprite.bounds.size, cover.transform.localScale);
                Vector2 art = self.sprite.bounds.size;
                scale = Mathf.Max(scale, need.x / art.x, need.y / art.y);
            }
            transform.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
