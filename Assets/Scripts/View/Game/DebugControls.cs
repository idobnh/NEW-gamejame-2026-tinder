using UnityEngine;
using UnityEngine.InputSystem;

namespace Jam.View
{
    /// <summary>
    /// Playtest keys, added by the GameManager in the Editor and development builds only:
    /// + / − change the game speed, N spawns a user, T replays the tutorial.
    /// </summary>
    sealed class DebugControls : MonoBehaviour
    {
        static readonly float[] Speeds = { 0.5f, 1f, 2f, 4f };
        const int NormalSpeed = 1;

        GameManager manager;
        int speedIndex = NormalSpeed;

        void Awake() => manager = GetComponent<GameManager>();

        void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null)
                return;

            if (keyboard.equalsKey.wasPressedThisFrame || keyboard.numpadPlusKey.wasPressedThisFrame)
                SetSpeed(speedIndex + 1);
            if (keyboard.minusKey.wasPressedThisFrame || keyboard.numpadMinusKey.wasPressedThisFrame)
                SetSpeed(speedIndex - 1);
            if (keyboard.nKey.wasPressedThisFrame)
                manager.State?.DebugSpawn();
            if (keyboard.tKey.wasPressedThisFrame)
                manager.ReplayTutorial();
        }

        void SetSpeed(int index)
        {
            speedIndex = Mathf.Clamp(index, 0, Speeds.Length - 1);
            manager.Speed = Speeds[speedIndex];
        }
    }
}
