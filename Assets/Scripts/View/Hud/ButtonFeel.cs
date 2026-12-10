using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Jam.View
{
    /// <summary>
    /// Makes a button feel alive: it grows a little and brightens under the pointer, squashes when
    /// pressed, and springs back. On the button; scales its own transform, so animate a parent to
    /// move or pop it. Unscaled time.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public sealed class ButtonFeel : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
        IPointerDownHandler, IPointerUpHandler
    {
        [SerializeField] float hoverScale = 1.07f;
        [SerializeField] float pressScale = 0.93f;
        [Tooltip("How quickly it reaches its new size: higher is snappier.")]
        [SerializeField, Min(1f)] float stiffness = 380f;
        [Tooltip("0 wobbles forever, 1 never overshoots.")]
        [SerializeField, Range(0f, 1f)] float damping = 0.45f;
        [Tooltip("Brightens the button's image under the pointer by this much.")]
        [SerializeField, Range(0f, 1f)] float hoverBrighten = 0.12f;
        [Tooltip("Tilts the button by this many degrees under the pointer.")]
        [SerializeField] float hoverTilt = 1.5f;

        Button button;
        Graphic graphic;
        Color baseColor;
        bool hovered, pressed;
        float scale = 1f, velocity;

        void Awake()
        {
            button = GetComponent<Button>();
            graphic = button.targetGraphic;
            if (graphic != null) baseColor = graphic.color;
        }

        void OnDisable()
        {
            hovered = pressed = false;
            scale = 1f;
            velocity = 0f;
            transform.localScale = Vector3.one;
            transform.localRotation = Quaternion.identity;
            if (graphic != null) graphic.color = baseColor;
        }

        public void OnPointerEnter(PointerEventData eventData) => hovered = true;
        public void OnPointerExit(PointerEventData eventData) => hovered = pressed = false;
        public void OnPointerDown(PointerEventData eventData) => pressed = true;
        public void OnPointerUp(PointerEventData eventData)
        {
            pressed = false;
            velocity += 2.5f; // A little kick back out on release.
        }

        void Update()
        {
            bool live = button.IsInteractable();
            float target = !live ? 1f : pressed ? pressScale : hovered ? hoverScale : 1f;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);
            float critical = 2f * Mathf.Sqrt(stiffness);
            velocity += ((target - scale) * stiffness - velocity * critical * damping) * dt;
            scale += velocity * dt;
            transform.localScale = new Vector3(scale, scale, 1f);
            float tilt = live && hovered && !pressed ? hoverTilt : 0f;
            transform.localRotation = Quaternion.Slerp(transform.localRotation, Quaternion.Euler(0f, 0f, tilt), 1f - Mathf.Exp(-14f * dt));
            if (graphic != null)
            {
                var lit = Color.Lerp(baseColor, Color.white, live && hovered ? hoverBrighten : 0f);
                graphic.color = Color.Lerp(graphic.color, lit, 1f - Mathf.Exp(-16f * dt));
            }
        }
    }
}
