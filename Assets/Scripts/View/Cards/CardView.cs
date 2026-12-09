using Jam.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Jam.View
{
    [RequireComponent(typeof(BoxCollider2D), typeof(SortingGroup))]
    public sealed class CardView : MonoBehaviour
    {
        [SerializeField] private BoardConfig config;
        [SerializeField] private Transform artwork;
        [SerializeField] private SpriteRenderer portrait;
        [SerializeField] private GameObject placeholder;
        [SerializeField] private SpriteRenderer[] traitSlots;
        [SerializeField] private SpriteRenderer patienceFill;
        [SerializeField] private SpriteRenderer targetOutline;
        public User User { get; private set; }
        private int displayedTraitCount;

        public void Bind(User user)
        {
            User = user;
            displayedTraitCount = -1;
            Refresh();
        }

        private void LateUpdate()
        {
            if (User != null) Refresh();
        }

        private void Refresh()
        {
            SetPatience(User.Patience01);
            if (displayedTraitCount == User.Traits.Count) return;
            displayedTraitCount = User.Traits.Count;
            SetTraitCount(displayedTraitCount);
            for (int i = 0; i < Mathf.Min(displayedTraitCount, traitSlots.Length); i++)
            {
                var trait = User.Traits[i];
                var sprite = trait.Shape switch
                {
                    Shape.Circle => ShapeSprites.Circle,
                    Shape.Square => ShapeSprites.Square,
                    Shape.Triangle => ShapeSprites.Triangle,
                    _ => throw new System.ArgumentOutOfRangeException()
                };
                SetTrait(i, sprite, (int)trait.Color);
            }
        }

        private void Awake()
        {
            artwork.localScale = new Vector3(config.cardSize.x / 1.5f, config.cardSize.y / 2f, 1f);
            GetComponent<BoxCollider2D>().size = config.cardSize;
        }

        public void SetPortrait(Sprite sprite)
        {
            portrait.sprite = sprite;
            placeholder.SetActive(sprite == null);
            if (sprite == null) return;

            // Fill the mask without stretching the artist's portrait.
            Vector2 size = sprite.bounds.size;
            float scale = Mathf.Max(1.4f / size.x, 1.27f / size.y);
            portrait.transform.localScale = new Vector3(scale, scale, 1f);
            portrait.transform.localPosition = new Vector3(0, 0.31f, 0) - sprite.bounds.center * scale;
        }

        public void SetTraitCount(int count)
        {
            count = Mathf.Clamp(count, 0, traitSlots.Length);
            for (int i = 0; i < traitSlots.Length; i++)
            {
                var slot = traitSlots[i];
                slot.enabled = i < count;
                float x = (i - (count - 1) * 0.5f) * 0.43f;
                slot.transform.localPosition = new Vector3(x, 0, 0);
                float size = count == 1 ? 0.40f : 0.35f;
                slot.transform.localScale = new Vector3(size, size, 1f);
            }
        }

        public void SetTrait(int slot, Sprite shape, int colorIndex)
        {
            traitSlots[slot].sprite = shape;
            traitSlots[slot].color = config.traitColors[colorIndex];
        }

        public void SetPatience(float fraction)
        {
            fraction = Mathf.Clamp01(fraction);
            var fill = patienceFill.transform;
            fill.localScale = new Vector3(fraction, 1, 1);
            fill.localPosition = new Vector3((fraction - 1f) * 0.5f, 0, 0);
            patienceFill.color = fraction < config.patienceRedBelow ? Color.red
                : fraction < config.patienceYellowBelow ? Color.yellow : Color.green;
        }

        public void ShowTarget(Color color)
        {
            targetOutline.color = color;
            targetOutline.enabled = true;
        }

        public void HideTarget() => targetOutline.enabled = false;
    }
}
