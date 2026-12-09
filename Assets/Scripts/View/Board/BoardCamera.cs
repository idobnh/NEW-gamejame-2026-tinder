using UnityEngine;

namespace Jam.View
{
    /// <summary>
    /// Keeps the whole table and its surround in view (the HUD sits in the table's notches). Follows
    /// the board's size as it eases after each growth or shrink step. Fits inside any window shape
    /// without cropping; the camera's background colour fills the rest, so set it to the surround's.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class BoardCamera : MonoBehaviour
    {
        [Tooltip("Falls back to the BoardBounds in the scene when empty.")]
        [SerializeField] private BoardBounds bounds;

        private Camera view;

        private void Awake()
        {
            view = GetComponent<Camera>();
            if (bounds == null) bounds = FindAnyObjectByType<BoardBounds>();
            if (bounds == null)
            {
                Debug.LogError("BoardCamera needs a BoardBounds in the scene.", this);
                enabled = false;
            }
        }

        private void LateUpdate()
        {
            view.orthographicSize = BoardConfig.OrthoSizeToFit(bounds.FramedSize(bounds.Size), view.aspect);
            var centre = bounds.transform.position;
            transform.position = new Vector3(centre.x, centre.y, transform.position.z);
        }
    }
}
