using UnityEngine;

namespace Jam.View
{
    [CreateAssetMenu(menuName = "Jam/Board Config")]
    public sealed class BoardConfig : ScriptableObject
    {
        [Header("Cards")]
        public Vector2 cardSize = new Vector2(1.5f, 2f);
        [Tooltip("Trait colours in First, Second, Third order.")]
        public Color[] traitColors =
        {
            new Color32(59, 130, 246, 255),
            new Color32(245, 158, 11, 255),
            new Color32(139, 92, 246, 255)
        };

        [Tooltip("Match preview colours in Perfect, Partial, Bad order.")]
        public Color[] previewColors = { Color.green, Color.yellow, Color.red };

        [Header("Patience as a fraction of starting patience")]
        [Range(0, 1)] public float patienceYellowBelow = 0.5f;
        [Range(0, 1)] public float patienceRedBelow = 0.25f;
        [Range(0, 1)] public float warningFlashBelow = 0.2f;

        [Header("Card separation after release")]
        [Min(0)] public float separationPadding = 0.1f;
        [Min(0)] public float separationSpeed = 6f;

        [Header("Board and camera")]
        public Vector2 boardStartSize = new Vector2(10f, 5.625f);
        [Range(0, 1)] public float boardGrowAtOccupancy = 0.65f;
        [Min(1)] public float boardGrowAreaFactor = 1.25f;
        [Min(0)] public float cameraEaseSeconds = 1.5f;
        [Min(1)] public int minTraitIconPixels = 28;
    }
}
