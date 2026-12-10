
using Jam.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Jam.View
{
    // Present after card input so the release that made a match
    // cannot dismiss the dialogue.
    [DefaultExecutionOrder(200)]
    public sealed class CupidTutorialView : MonoBehaviour
    {
        private GameManager manager;
        private BoardView board;
        private SpriteRenderer shade, cupid;
        private Sprite white;
        private bool placeholder;
        private TutorialStep displayed;
        private int openedFrame;
        private GUIStyle dialogue;
        private bool bubbleAtTop;

        internal void Initialize(GameManager owner, Sprite portrait)
        {
            manager = owner;

            white = Sprite.Create(
                Texture2D.whiteTexture,
                new Rect(0, 0, 1, 1),
                Vector2.one * 0.5f,
                1
            );

            shade = MakeRenderer(
                "Tutorial dimmer",
                white,
                new Color(0.08f, 0.04f, 0.12f, 0.78f),
                30000
            );

            placeholder = portrait == null;

            cupid = MakeRenderer(
                "Cupid",
                placeholder ? white : portrait,
                Color.white,
                32000
            );
        }

        private SpriteRenderer MakeRenderer(
            string label,
            Sprite sprite,
            Color tint,
            int order)
        {
            var child = new GameObject(label);
            child.transform.SetParent(transform, false);

            var renderer = child.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = tint;
            renderer.sortingOrder = order;
            renderer.enabled = false;

            return renderer;
        }

        private void LateUpdate()
        {
            var state = manager.State;
            if (state == null) return;

            if (!state.ShowingCupid)
            {
                if (shade.enabled)
                    Hide();

                displayed = state.Tutorial;
                return;
            }

            var cam = Camera.main;

            if (board == null)
                board = FindAnyObjectByType<BoardView>();

            if (cam == null || board == null)
                return;

            bool entering =
                !shade.enabled ||
                displayed != state.Tutorial;

            if (entering)
                openedFrame = Time.frameCount;

            displayed = state.Tutorial;

            shade.enabled = true;
            cupid.enabled = true;

            bool pair =
                displayed == TutorialStep.PerfectDialogue ||
                displayed == TutorialStep.PartialDialogue;

            int slot = 0;

            foreach (var card in board.Cards)
            {
                card.SetTutorialHold(true);

                card.TutorialSpotlight =
                    pair || card.User == state.FocusUser;

                if (!card.TutorialSpotlight)
                    continue;

                if (pair)
                {
                    card.transform.localPosition = Vector3.Lerp(
                        card.transform.localPosition,
                        board.LessonSlot(slot++),
                        1f - Mathf.Exp(
                            -18f * Time.unscaledDeltaTime
                        )
                    );
                }
                else if (entering)
                {
                    bubbleAtTop =
                        cam.WorldToViewportPoint(
                            card.transform.position
                        ).y < 0.42f;
                }
            }

            if (pair)
                bubbleAtTop = false;

            float depth =
                cam.WorldToScreenPoint(
                    board.transform.position
                ).z;

            float height = 2 * cam.orthographicSize;

            shade.transform.position =
                cam.ViewportToWorldPoint(
                    new Vector3(0.5f, 0.5f, depth)
                );

            shade.transform.localScale = new Vector3(
                height * cam.aspect * 1.01f,
                height * 1.01f,
                1
            );

            var panel = BubbleRect();

            float avatarPixels = Mathf.Min(
                panel.height * 0.8f,
                panel.width * 0.16f
            );

            cupid.transform.position =
                cam.ScreenToWorldPoint(
                    new Vector3(
                        panel.x - avatarPixels * 0.63f,
                        Screen.height - panel.center.y,
                        depth
                    )
                );

            float spriteSize = Mathf.Max(
                cupid.sprite.bounds.size.x,
                cupid.sprite.bounds.size.y
            );

            cupid.transform.localScale =
                Vector3.one *
                (avatarPixels * height /
                 Screen.height / spriteSize);

            if (placeholder)
            {
                cupid.color =
                    displayed == TutorialStep.PartialDialogue
                        ? new Color(1f, 0.77f, 0.45f)
                        : new Color(1f, 0.48f, 0.65f);
            }

            if (!entering &&
                Time.frameCount > openedFrame &&
                Mouse.current != null &&
                Mouse.current.leftButton.wasPressedThisFrame)
            {
                Hide();
                state.DismissCupid();
            }
        }

        private void Hide()
        {
            shade.enabled = false;
            cupid.enabled = false;

            if (board != null)
            {
                foreach (var card in board.Cards)
                {
                    card.TutorialSpotlight = false;
                    card.SetTutorialHold(false);
                }
            }
        }

        private Rect BubbleRect()
        {
            float width = Mathf.Min(
                Screen.width * 0.71f,
                Screen.height * 1.05f
            );

            float height = Screen.height * 0.17f;

            return new Rect(
                Screen.width * 0.53f - width * 0.5f,
                Screen.height *
                    (bubbleAtTop ? 0.13f : 0.71f),
                width,
                height
            );
        }

        private void OnGUI()
        {
            var state = manager.State;
            if (state == null) return;

            // Tutorial settings in pause menu.
            if (state.IsPaused)
            {
                if (!manager.TutorialAvailable)
                    return;

                var options = new Rect(
                    Screen.width * 0.35f,
                    Screen.height * 0.74f,
                    Screen.width * 0.3f,
                    Screen.height * 0.07f
                );

                if (GUI.Button(
                    options,
                    manager.TutorialsOn
                        ? "Tutorial on next run: On"
                        : "Tutorial on next run: Off"))
                {
                    manager.SetTutorialPreference(
                        !manager.TutorialsOn
                    );
                }

                options.y += options.height + 4;

                if (GUI.Button(
                    options,
                    "Restart with tutorial"))
                {
                    manager.ReplayTutorial();
                }

                return;
            }

            // No instruction box during matching steps.
            bool prompt =
                state.Tutorial == TutorialStep.PerfectPair ||
                state.Tutorial == TutorialStep.PartialPair;

            if (prompt || !state.ShowingCupid)
                return;

            // Dialogue text style.
            if (dialogue == null)
            {
                dialogue = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    wordWrap = true
                };

                dialogue.normal.textColor = Color.white;
                dialogue.hover.textColor = Color.white;
                dialogue.active.textColor = Color.white;
                dialogue.focused.textColor = Color.white;
            }

            var r = BubbleRect();

            dialogue.fontSize = Mathf.Max(
                11,
                Mathf.RoundToInt(
                    Mathf.Min(
                        Screen.height * 0.031f,
                        r.width * 0.045f
                    )
                )
            );

            // Dialogue background.
            Panel(r);

            string line = state.Tutorial switch
            {
                TutorialStep.PerfectDialogue =>
                    "True love?! You just lost two paying customers!\n" +
                    "At least we gained some reputation...",

                TutorialStep.PartialDialogue =>
                    "It won't last. Perfect! " +
                    $"That's {Format.Money(state.PartialMatchReward)} for their date!",

                TutorialStep.ChurnDialogue =>
                    "They got tired of waiting and quit!\n" +
                    "If our reputation hits zero, we're out of business.",

                _ =>
                    "Bad dates make customers less patient.\n" +
                    "If they're too much trouble, let them find love."
            };

            // Centered dialogue text.
            // No title or click-to-continue label.
            GUI.Label(
                new Rect(
                    r.x + 8,
                    r.y,
                    r.width - 16,
                    r.height
                ),
                line,
                dialogue
            );
        }

        private static void Panel(Rect rect)
        {
            var old = GUI.color;

            GUI.color = new Color(
                0.15f,
                0.08f,
                0.16f,
                0.97f
            );

            GUI.DrawTexture(
                rect,
                Texture2D.whiteTexture
            );

            GUI.color = old;
        }

        private void OnDestroy()
        {
            if (white != null)
                Destroy(white);
        }
    }
}
