using System.Collections.Generic;
using Jam.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Jam.View
{
    /// <summary>
    /// Shows a player who hasn't worked it out that cards are dragged onto each other. Only in the
    /// tutorial's first scene (the perfect pair, between Cupid's introduction and his first lesson):
    /// if the pair hasn't been matched after a few idle seconds, a see-through copy of the left card
    /// lifts off it and glides onto the right card, which shows the drop outline as a real drag
    /// would; then it fades, and again after a pause. It stops the moment a card is picked up, and
    /// starts counting again after a drop that didn't match. Purely visual. On the Tutorial prefab.
    /// </summary>
    public sealed class DragHint : MonoBehaviour
    {
        [Tooltip("Seconds the player can wait without matching before the hint shows.")]
        [SerializeField, Min(0f)] private float idleSeconds = 3f;
        [Tooltip("How see-through the gliding copy is: 0 invisible, 1 solid.")]
        [SerializeField, Range(0f, 1f)] private float ghostAlpha = 0.45f;
        [Tooltip("Seconds the copy takes to glide from one card to the other.")]
        [SerializeField, Min(0.05f)] private float glideSeconds = 1.4f;
        [Tooltip("Seconds the copy takes to fade on the other card, and then the pause before the next glide.")]
        [SerializeField, Min(0f)] private float fadeSeconds = 0.4f;
        [SerializeField, Min(0f)] private float restSeconds = 1.2f;
        [Tooltip("How high the glide arcs, as a share of a card's height.")]
        [SerializeField] private float arc = 0.25f;
        [Tooltip("How much bigger the copy is while it glides, as if lifted.")]
        [SerializeField, Min(1f)] private float liftScale = 1.06f;

        private BoardView board;
        private CardDragger dragger;
        private float idle;
        private float loop;
        private GameObject ghost;
        private readonly List<(SpriteRenderer renderer, float alpha)> ghostSprites = new();
        private CardView from, to;

        private void Update()
        {
            if (board == null) board = FindAnyObjectByType<BoardView>();
            if (dragger == null) dragger = FindAnyObjectByType<CardDragger>();
            var manager = GameManager.Instance;
            if (board == null || manager == null) return;

            if (!Waiting(manager, out var a, out var b) || (dragger != null && dragger.IsDragging))
            {
                Stop();
                idle = 0f;
                return;
            }
            idle += Time.deltaTime;
            if (idle < idleSeconds) return;

            // The left card goes onto the right one.
            var left = a.transform.position.x <= b.transform.position.x ? a : b;
            var right = left == a ? b : a;
            if (ghost == null || from != left || to != right) Begin(left, right);
            Animate();
        }

        private void OnDisable() => Stop();

        /// <summary>The first scene's pair, on the board and free, waiting to be matched.</summary>
        private bool Waiting(GameManager manager, out CardView a, out CardView b)
        {
            a = b = null;
            var tutorial = manager.Tutorial;
            var state = manager.State;
            if (tutorial == null || state == null || tutorial.Current != Tutorial.Scene.PerfectMatch
                || tutorial.IsSpeaking || state.IsHeld || state.IsPaused || state.IsOver || state.Users.Count != 2)
                return false;
            a = board.FindCard(state.Users[0]);
            b = board.FindCard(state.Users[1]);
            return a != null && b != null && a.isActiveAndEnabled && b.isActiveAndEnabled;
        }

        /// <summary>A copy of the card's look only: its pictures, mask and sorting, nothing that acts.</summary>
        private void Begin(CardView source, CardView target)
        {
            Stop();
            from = source;
            to = target;
            loop = 0f;
            // Copied under an inactive parent, so none of the card's own scripts ever wake up.
            var holder = new GameObject("Drag Hint");
            holder.SetActive(false);
            ghost = Instantiate(source.gameObject, holder.transform);
            ghost.name = "Drag Hint Card";
            // Scripts first: the card's script needs its collider, so the collider can only go after it.
            foreach (var behaviour in ghost.GetComponentsInChildren<MonoBehaviour>(true))
                DestroyImmediate(behaviour);
            foreach (var collider in ghost.GetComponentsInChildren<Collider2D>(true))
                DestroyImmediate(collider);
            ghost.transform.SetParent(null, true);
            Destroy(holder);
            var sorting = ghost.GetComponent<SortingGroup>();
            if (sorting != null) sorting.sortingOrder = short.MaxValue - 2;
            ghostSprites.Clear();
            foreach (var sprite in ghost.GetComponentsInChildren<SpriteRenderer>(true))
                ghostSprites.Add((sprite, sprite.color.a));
            SetGhostAlpha(0f);
            ghost.SetActive(true);
        }

        private void Animate()
        {
            loop += Time.deltaTime;
            float period = glideSeconds + fadeSeconds + restSeconds;
            if (loop >= period) loop -= period;

            var start = from.transform.position;
            var end = to.transform.position;
            float height = board.Config.cardSize.y * from.transform.localScale.y;
            float glide = Mathf.Clamp01(loop / glideSeconds);
            float eased = Ease.InOutSine(glide);
            var position = Vector3.Lerp(start, end, eased) + Vector3.up * (Mathf.Sin(eased * Mathf.PI) * arc * height);
            ghost.transform.position = new Vector3(position.x, position.y, start.z);
            float lift = Mathf.Lerp(1f, liftScale, Mathf.Sin(Mathf.Clamp01(glide * 1.3f) * Mathf.PI * 0.5f));
            ghost.transform.localScale = from.transform.localScale * lift;

            // Fades in as it lifts off, out once it has landed.
            float alpha = loop < glideSeconds
                ? Mathf.Clamp01(loop / (glideSeconds * 0.2f))
                : 1f - Mathf.Clamp01((loop - glideSeconds) / Mathf.Max(fadeSeconds, 0.01f));
            SetGhostAlpha(alpha * ghostAlpha);

            // The drop outline shows while the copy is over the other card, as in a real drag.
            bool over = loop >= glideSeconds * 0.75f && loop < glideSeconds + fadeSeconds;
            if (over) to.ShowTarget();
            else to.HideTarget();
        }

        private void SetGhostAlpha(float alpha)
        {
            foreach (var (renderer, own) in ghostSprites)
            {
                if (renderer == null) continue;
                var colour = renderer.color;
                colour.a = own * alpha;
                renderer.color = colour;
            }
        }

        private void Stop()
        {
            if (ghost != null) Destroy(ghost);
            ghost = null;
            ghostSprites.Clear();
            // Leaves the outline to the dragger if a real drag is under way.
            if (to != null && (dragger == null || !dragger.IsDragging)) to.HideTarget();
            from = to = null;
        }
    }
}
