using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Jam.View
{
    /// <summary>
    /// The mouse, pen or finger the player is using: whichever was used last. Game code reads presses
    /// and the pointer's position here, never from Mouse.current, so the game plays the same by touch
    /// (a tablet's browser) as with a mouse. The uGUI buttons already take both, through the
    /// EventSystem's input module.
    /// </summary>
    public static class PointerInput
    {
        // A browser may follow a tap with a pretend mouse click at the same spot: it doesn't count.
        const double EmulatedMouseSeconds = 0.5;

        /// <summary>The pointer used last, or null when there is none.</summary>
        public static Pointer Current => Pointer.current;

        /// <summary>The mouse button, pen tip or a finger went down this frame.</summary>
        public static bool WasPressedThisFrame
        {
            get
            {
                var pointer = Pointer.current;
                if (pointer == null || !pointer.press.wasPressedThisFrame)
                    return false;
                var touch = Touchscreen.current;
                return !(pointer is Mouse && touch != null && InputState.currentTime - touch.lastUpdateTime < EmulatedMouseSeconds);
            }
        }

        /// <summary>
        /// Where the pointer is on the screen, in pixels. False when there is no pointer, or it is a
        /// finger that has lifted: a finger only points while it touches, so nothing hovers under it.
        /// </summary>
        public static bool TryGetPosition(out Vector2 screen)
        {
            var pointer = Pointer.current;
            screen = default;
            if (pointer == null || (pointer is Touchscreen && !pointer.press.isPressed))
                return false;
            screen = pointer.position.ReadValue();
            return true;
        }
    }
}
