using UnityEngine;

namespace Jam.View
{
    /// <summary>
    /// Keeps the whole board in view below the HUD bar. Follows the board's size as it eases after
    /// each growth or shrink step. Fits the board inside any window shape without cropping it.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class BoardCamera : MonoBehaviour
    {
        [Tooltip("Falls back to the BoardBounds in the scene when empty.")]
        [SerializeField] private BoardBounds bounds;
        [SerializeField] private BoardConfig config;

        private Camera view;

        private void Awake()
        {
            view = GetComponent<Camera>();
            if (bounds == null) bounds = FindAnyObjectByType<BoardBounds>();
            if (bounds == null || config == null)
            {
                Debug.LogError("BoardCamera needs a BoardBounds in the scene and a BoardConfig.", this);
                enabled = false;
            }
        }

        private void LateUpdate()
        {
            float size = config.OrthoSizeToFit(bounds.Size, view.aspect);
            view.orthographicSize = size;

            // Centre the board in the part of the screen below the HUD bar.
            var position = transform.position;
            var centre = bounds.transform.position;
            transform.position = new Vector3(centre.x, centre.y + size * config.hudTopFraction, position.z);
        }
    }
}
