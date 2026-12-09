using UnityEngine;

namespace Jam.View
{
    /// <summary>
    /// Keeps the whole table and its surround in view (the HUD sits in the table's notches). Follows
    /// the board's size as it eases after each growth or shrink step. Fits inside any window shape
    /// with a small overscan that hides the artwork's outermost edge.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class BoardCamera : MonoBehaviour
    {
        [Tooltip("Falls back to the BoardBounds in the scene when empty.")]
        [SerializeField] private BoardBounds bounds;
        [Tooltip("Small zoom past the artwork edge to hide thin background strips.")]
        [SerializeField, Range(0f, 0.05f)] private float edgeOverscan = 0.025f;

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
            view.orthographicSize = BoardConfig.OrthoSizeToFit(bounds.FramedSize(bounds.Size), view.aspect) * (1f - edgeOverscan);
            var centre = bounds.transform.position;
            transform.position = new Vector3(centre.x, centre.y, transform.position.z);
        }
    }
}
