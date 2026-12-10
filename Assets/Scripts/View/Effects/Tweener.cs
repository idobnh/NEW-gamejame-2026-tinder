using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Jam.View
{
    /// <summary>Easing curves for tweens. Each maps 0..1 to 0..1.</summary>
    public static class Ease
    {
        public static float OutQuad(float t) => 1f - (1f - t) * (1f - t);
        public static float InQuad(float t) => t * t;
        public static float InOutSine(float t) => 0.5f - 0.5f * Mathf.Cos(Mathf.PI * t);

        /// <summary>Pulls back slightly before moving: good for things shrinking away.</summary>
        public static float InBack(float t) => 2.70158f * t * t * t - 1.70158f * t * t;

        /// <summary>Overshoots slightly, then settles: good for things popping in.</summary>
        public static float OutBack(float t) => 1f - InBack(1f - t);
    }

    /// <summary>
    /// A small Update-driven tween list. Each frame a tween calls its step with its raw progress
    /// 0..1 (the step applies the easing), and at the end its done callback. Tweens belong to an
    /// owner and a channel, so a new tween can cancel an older one that drives the same thing, and
    /// a destroyed owner ends its tweens without calling done.
    /// </summary>
    internal sealed class Tweener
    {
        public enum Channel { Position, Scale, Colour }

        private struct Tween
        {
            public Object Owner;
            public Channel Channel;
            public float Delay;
            public float Duration;
            public float Elapsed;
            public Action<float> Step;
            public Action Done;
            public bool Finished;
        }

        private readonly List<Tween> tweens = new();

        public void Add(Object owner, Channel channel, float duration, Action<float> step, Action done = null, float delay = 0f) =>
            tweens.Add(new Tween { Owner = owner, Channel = channel, Delay = delay, Duration = duration, Step = step, Done = done });

        /// <summary>Stops the owner's tweens on this channel, without calling done.</summary>
        public void Cancel(Object owner, Channel channel)
        {
            for (int i = 0; i < tweens.Count; i++)
            {
                var tween = tweens[i];
                if (tween.Owner != owner || tween.Channel != channel) continue;
                tween.Finished = true;
                tweens[i] = tween;
            }
        }

        /// <summary>Stops all of the owner's tweens, without calling done.</summary>
        public void CancelAll(Object owner)
        {
            for (int i = 0; i < tweens.Count; i++)
            {
                var tween = tweens[i];
                if (tween.Owner != owner) continue;
                tween.Finished = true;
                tweens[i] = tween;
            }
        }

        public void Clear() => tweens.Clear();

        public void Update(float deltaTime)
        {
            // Tweens added by a done callback start next frame.
            int count = tweens.Count;
            for (int i = 0; i < count; i++)
            {
                var tween = tweens[i];
                if (tween.Finished) continue;
                if (tween.Owner == null)
                {
                    tween.Finished = true;
                    tweens[i] = tween;
                    continue;
                }

                if (tween.Delay > 0f)
                {
                    tween.Delay -= deltaTime;
                    tweens[i] = tween;
                    continue;
                }

                tween.Elapsed += deltaTime;
                float t = tween.Duration > 0f ? Mathf.Clamp01(tween.Elapsed / tween.Duration) : 1f;
                tween.Finished = t >= 1f;
                tweens[i] = tween;
                tween.Step?.Invoke(t);
                if (tween.Finished) tween.Done?.Invoke();
            }

            tweens.RemoveAll(tween => tween.Finished);
        }
    }
}
