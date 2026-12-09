using System.Collections.Generic;
using Jam.Core;
using UnityEngine;

namespace Jam.View
{
    public sealed class CardConversation : MonoBehaviour
    {
        private sealed class Speaker
        {
            public float Cooldown, Show;
            public int First = -1;
        }

        private sealed class Pair
        {
            public CardView Left, Right;
            public Vector3 LeftEnd, RightEnd, LeftFrom, RightFrom, LeftLanding, RightLanding;
            public float Age, Duration;
            public bool Jumping;
            public Vector3 LeftScale, RightScale;
            public readonly Speaker L = new Speaker { Cooldown = 0.15f };
            public readonly Speaker R = new Speaker { Cooldown = 0.95f };
        }

        private readonly List<Pair> pairs = new();
        private BoardView board;
        private BoardBounds bounds;
        private GameState state;
        private Texture2D smile, heart, heartBackground;
        private Texture2D[] emojis;

        private void Awake()
        {
            board = GetComponent<BoardView>();
            bounds = GetComponent<BoardBounds>();
            smile = MakeIcon(false);
            heart = board.Config.textingHeartFull;
            heartBackground = MakeHeartBackground(heart);
            emojis = board.Config.textingEmojis;
            if (emojis == null || emojis.Length == 0) emojis = new[] { smile, heart };
        }

        private void OnEnable() => board.CardsMatched += OnMatched;
        private void OnDisable()
        {
            board.CardsMatched -= OnMatched;
            Clear();
        }

        private void OnMatched(MatchOutcome outcome, CardView a, CardView b)
        {
            if (state != board.State) Clear();
            Cancel(a);
            Cancel(b);
            if (outcome.Result != MatchResult.Partial) return;
            state = board.State;
            var left = a.transform.localPosition.x <= b.transform.localPosition.x ? a : b;
            var right = left == a ? b : a;
            float halfGap = board.Config.cardSize.x * 0.72f;
            var centre = bounds.Clamp((a.transform.localPosition + b.transform.localPosition) * 0.5f);
            var extent = bounds.CardExtent();
            centre.x = Mathf.Clamp(centre.x, -Mathf.Max(0, extent.x - halfGap), Mathf.Max(0, extent.x - halfGap));
            var pair = new Pair {
                Left = left, Right = right,
                LeftEnd = centre + Vector3.left * halfGap, RightEnd = centre + Vector3.right * halfGap,
                Duration = Mathf.Max(0, board.Config.textingSeconds),
                LeftScale = left.transform.localScale, RightScale = right.transform.localScale
            };
            left.IsTexting = right.IsTexting = true;
            left.SetHovered(false);
            right.SetHovered(false);
            state.SetDating(left.User, true);
            state.SetDating(right.User, true);
            pairs.Add(pair);
            if (pair.Duration == 0) BeginJump(pair);
        }

        private void Cancel(CardView card)
        {
            for (int i = pairs.Count - 1; i >= 0; i--)
                if (pairs[i].Left == card || pairs[i].Right == card) Release(i);
        }

        private void Clear()
        {
            for (int i = pairs.Count - 1; i >= 0; i--) Release(i);
        }

        private void Release(int index)
        {
            var pair = pairs[index];
            Unlock(pair.Left, pair.LeftScale);
            Unlock(pair.Right, pair.RightScale);
            pairs.RemoveAt(index);
        }

        private void Unlock(CardView card, Vector3 scale)
        {
            if (card == null) return;
            card.IsTexting = false;
            card.transform.localScale = scale;
            state?.SetDating(card.User, false);
        }

        private void LateUpdate()
        {
            if (state != board.State) { Clear(); state = board.State; }
            for (int i = pairs.Count - 1; i >= 0; i--)
            {
                var pair = pairs[i];
                if (pair.Left == null || pair.Right == null || !pair.Left.enabled || !pair.Right.enabled)
                {
                    Release(i);
                    continue;
                }
                if (state == null || state.IsPaused || state.ShowingCupid || state.IsOver) continue;
                float dt = Time.deltaTime * GameManager.Instance.Speed;
                pair.Age += dt;
                if (pair.Jumping)
                {
                    float t = Mathf.Clamp01(pair.Age / Mathf.Max(0.05f, board.Config.textingDepartureSeconds));
                    float e = 1 - (1 - t) * (1 - t);
                    float arc = Mathf.Sin(Mathf.PI * t);
                    pair.Left.transform.localPosition = Vector3.Lerp(pair.LeftFrom, pair.LeftLanding, e) + Vector3.up * (arc * board.Config.textingDepartureHeight);
                    pair.Right.transform.localPosition = Vector3.Lerp(pair.RightFrom, pair.RightLanding, e) + Vector3.up * (arc * board.Config.textingDepartureHeight);
                    pair.Left.transform.localScale = pair.LeftScale * (1 + arc * 0.04f);
                    pair.Right.transform.localScale = pair.RightScale * (1 + arc * 0.04f);
                    if (t >= 1) Release(i);
                    continue;
                }
                pair.Left.transform.localPosition = Vector3.Lerp(pair.Left.transform.localPosition, pair.LeftEnd, Mathf.Min(1, dt * 10));
                pair.Right.transform.localPosition = Vector3.Lerp(pair.Right.transform.localPosition, pair.RightEnd, Mathf.Min(1, dt * 10));
                UpdateSpeaker(pair.L, pair, dt);
                UpdateSpeaker(pair.R, pair, dt);
                if (pair.Age >= pair.Duration) BeginJump(pair);
            }
        }

        private void UpdateSpeaker(Speaker speaker, Pair pair, float dt)
        {
            speaker.Show = Mathf.Max(0, speaker.Show - dt);
            speaker.Cooldown -= dt;
            if (speaker.Cooldown > 0 || pair.Duration - pair.Age <= 0.4f) return;
            int first = Random.Range(0, emojis.Length);
            if (first == speaker.First) first = (first + 1) % emojis.Length;
            speaker.First = first;
            speaker.Show = board.Config.textingMessageLifetime;
            var interval = board.Config.textingMessageInterval;
            speaker.Cooldown = Random.Range(Mathf.Max(0.1f, Mathf.Min(interval.x, interval.y)),
                Mathf.Max(0.1f, Mathf.Max(interval.x, interval.y)));
        }

        private void BeginJump(Pair pair)
        {
            pair.Jumping = true;
            pair.Age = 0;
            pair.L.Show = pair.R.Show = 0;
            pair.LeftFrom = pair.Left.transform.localPosition;
            pair.RightFrom = pair.Right.transform.localPosition;
            var centre = (pair.LeftFrom + pair.RightFrom) * 0.5f;
            pair.LeftLanding = Landing(pair, pair.LeftFrom, centre, null);
            pair.RightLanding = Landing(pair, pair.RightFrom, centre, pair.LeftLanding);
        }

        private Vector3 Landing(Pair pair, Vector3 from, Vector3 centre, Vector3? partner)
        {
            float baseAngle = Mathf.Atan2(from.y - centre.y, from.x - centre.x);
            float distance = board.Config.textingDepartureDistance;
            Vector3 fallback = from;
            for (int attempt = 0; attempt < 14; attempt++)
            {
                float angle = baseAngle + Random.Range(-0.6f, 0.6f);
                var target = bounds.Clamp(from + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle)) * Random.Range(distance, distance * 1.55f));
                if (attempt == 0) fallback = target;
                float clearance = board.Config.cardSize.x * 1.15f;
                bool free = !partner.HasValue || Vector3.Distance(target, partner.Value) >= clearance;
                foreach (var card in board.Cards)
                {
                    if (card == pair.Left || card == pair.Right) continue;
                    if (Vector3.Distance(target, card.transform.localPosition) < clearance) { free = false; break; }
                }
                if (free) return target;
            }
            return fallback;
        }

        private void OnGUI()
        {
            if (board.State == null || board.State.ShowingCupid || board.State.IsOver) return;
            var cam = Camera.main;
            if (cam == null) return;
            foreach (var pair in pairs)
            {
                if (pair.Jumping || pair.Left == null || pair.Right == null) continue;
                float pixels = Screen.height / (cam.orthographicSize * 2);
                float unit = board.Config.cardSize.y * pixels / 150f;
                DrawBubble(pair.Left, pair.L, true, unit, cam);
                DrawBubble(pair.Right, pair.R, false, unit, cam);
                var midpoint = (pair.Left.transform.position + pair.Right.transform.position) * 0.5f;
                var point = cam.WorldToScreenPoint(midpoint - Vector3.up * (board.Config.cardSize.y * 0.12f));
                float pulse = 1 + Mathf.Max(0, Mathf.Sin(Time.realtimeSinceStartup * 9)) * 0.08f;
                float width = 28 * unit * pulse;
                var timer = new Rect(point.x - width * 0.5f, Screen.height - point.y - width * 0.46f, width, width * heart.height / heart.width);
                var old = GUI.color;
                GUI.color = Color.white;
                GUI.DrawTexture(timer, heartBackground);
                GUI.color = Color.white;
                GUI.DrawTexture(timer, board.Config.textingHeartEmpty);
                float remaining = 1 - Mathf.Clamp01(pair.Age / Mathf.Max(0.001f, pair.Duration));
                GUI.BeginClip(new Rect(timer.x, timer.y + timer.height * (1 - remaining), timer.width, timer.height * remaining));
                GUI.DrawTexture(new Rect(0, -timer.height * (1 - remaining), timer.width, timer.height), heart);
                GUI.EndClip();
                GUI.color = old;
            }
        }

        private void DrawBubble(CardView card, Speaker speaker, bool left, float unit, Camera cam)
        {
            if (speaker.Show <= 0) return;
            float elapsed = board.Config.textingMessageLifetime - speaker.Show;
            float pop = Mathf.Clamp01(Mathf.Min(elapsed * 8, speaker.Show * 6));
            float scale = 0.55f + 0.45f * pop;
            float height = 28 * unit;
            var art = left ? board.Config.textingBubbleLeft : board.Config.textingBubbleRight;
            float width = height * art.width / art.height;
            var point = cam.WorldToScreenPoint(card.transform.position);
            float portraitTop = Screen.height - point.y - 75 * unit;
            float edge = board.Config.cardSize.x * Screen.height / (cam.orthographicSize * 2) * 0.5f;
            float x = left ? point.x + edge + 9 * unit : point.x - edge - 9 * unit - width;
            float y = portraitTop + (left ? 8 : 44) * unit;
            var pivot = new Vector2(left ? x : x + width, y + height);
            var rect = new Rect(pivot.x + (x - pivot.x) * scale, pivot.y + (y - pivot.y) * scale, width * scale, height * scale);
            var old = GUI.color;
            GUI.color = new Color(1, 1, 1, pop);
            GUI.DrawTexture(rect, art);
            float iconSize = 17 * unit * scale;
            if (speaker.First >= 0 && emojis[speaker.First] != null)
                GUI.DrawTexture(new Rect(rect.center.x - iconSize * 0.5f,
                    rect.y + 4 * unit * scale, iconSize, iconSize), emojis[speaker.First], ScaleMode.ScaleToFit);
            GUI.color = old;
        }

        private static Texture2D MakeHeartBackground(Texture2D source)
        {
            var target = RenderTexture.GetTemporary(source.width, source.height, 0, RenderTextureFormat.ARGB32);
            var previous = RenderTexture.active;
            var result = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false);
            try
            {
                Graphics.Blit(source, target);
                RenderTexture.active = target;
                result.ReadPixels(new Rect(0, 0, source.width, source.height), 0, 0);
                var pixels = result.GetPixels32();
                for (int i = 0; i < pixels.Length; i++)
                    pixels[i] = new Color32(215, 215, 220, pixels[i].a);
                result.SetPixels32(pixels);
                result.Apply(false, true);
                return result;
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
            }
        }

        private static Texture2D MakeIcon(bool isHeart)
        {
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var colors = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size * 2 - 1;
                float v = (y + 0.5f) / size * 2 - 1;
                if (isHeart)
                {
                    float a = u * u + v * v - 0.65f;
                    colors[y * size + x] = a * a * a - u * u * v * v * v < 0 ? new Color(1, 0.28f, 0.48f) : Color.clear;
                }
                else
                {
                    bool eye = Mathf.Abs(Mathf.Abs(u) - 0.28f) < 0.08f && Mathf.Abs(v - 0.22f) < 0.12f;
                    bool mouth = v < -0.12f && Mathf.Abs(u * u + (v + 0.02f) * (v + 0.02f) - 0.3f) < 0.07f;
                    colors[y * size + x] = u * u + v * v > 0.85f ? Color.clear : eye || mouth ? new Color(0.2f, 0.12f, 0.08f) : new Color(1, 0.8f, 0.2f);
                }
            }
            texture.SetPixels(colors);
            texture.Apply();
            texture.wrapMode = TextureWrapMode.Clamp;
            return texture;
        }

        private void OnDestroy()
        {
            Destroy(smile);
            Destroy(heartBackground);
        }
    }
}

