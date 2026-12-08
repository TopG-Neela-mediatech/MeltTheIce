using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

namespace tmkoc.melttheice
{
    /// <summary>
    /// The warm orange ball. Custom, frame-rate independent physics in PlayArea units (no Physics2D):
    /// constant speed, sub-stepped so it never tunnels, walls on both sides and a ceiling, solids from
    /// IceField, and a paddle whose contact point sets the rebound angle (centre = straight up, edge = 60 deg).
    /// </summary>
    [DefaultExecutionOrder(50)] // after PaddleController, so each frame tests the ball against the paddle's new position
    public class BallController : MonoBehaviour
    {
        public enum State { Hidden, Held, Flying, Frozen }

        [SerializeField] private RectTransform playArea;
        [SerializeField] private RectTransform ball;
        [SerializeField] private PaddleController paddle;
        [SerializeField] private IceField field;
        [SerializeField] private float radius = 26f;
        [SerializeField] private float ceilingY = 410f;
        [SerializeField] private float missY = -700f;
        [SerializeField] private float maxPaddleAngle = 60f;
        [Tooltip("The ball never travels flatter than this fraction of its speed vertically (no endless side-to-side loops).")]
        [SerializeField, Range(0.1f, 0.6f)] private float minVertical = 0.3f;
        [SerializeField] private float maxStep = 8f;

        private State state = State.Hidden;
        private State stateBeforeFreeze;
        private Vector2 velocity;
        private float speed = 700f;
        private readonly Dictionary<BounceShape, float> lastHit = new Dictionary<BounceShape, float>();
        private float lastPaddleTime;

        public event Action<float> OnPaddleHit;   // contact offset -1..1
        public event Action OnMiss;
        public event Action<BounceShape> OnShapeHit;

        public State Current => state;
        public bool IsFlying => state == State.Flying;
        public Vector2 Position => ball.anchoredPosition;
        public Vector2 Velocity => velocity;
        public float Radius => radius;
        public float CeilingY => ceilingY;
        public float Speed => speed;

        public void Setup(LevelData data)
        {
            speed = data.ballSpeed;
            lastHit.Clear();
            Hold();
        }

        public void Hold()
        {
            ball.DOKill();
            state = State.Held;
            velocity = Vector2.zero;
            ball.gameObject.SetActive(true);
            ball.localScale = Vector3.one;
            FollowPaddle();
        }

        public void Hide()
        {
            ball.DOKill();
            state = State.Hidden;
            ball.gameObject.SetActive(false);
        }

        public void Launch(float angleFromUp)
        {
            if (state != State.Held) return;
            float a = angleFromUp * Mathf.Deg2Rad;
            velocity = new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * speed;
            state = State.Flying;
            lastPaddleTime = Time.time;
            GameManager.Instance.SoundManager.PlaySFX(SoundManager.SfxType.Launch);
        }

        public void Freeze(bool freeze)
        {
            if (freeze && state != State.Frozen) { stateBeforeFreeze = state; state = State.Frozen; }
            else if (!freeze && state == State.Frozen) state = stateBeforeFreeze;
        }

        private void FollowPaddle()
        {
            ball.anchoredPosition = new Vector2(paddle.X, paddle.TopY + radius + 2f);
        }

        private void Update()
        {
            if (state == State.Held) { FollowPaddle(); return; }
            if (state != State.Flying) return;

            float dt = Mathf.Min(Time.deltaTime, 1f / 30f);
            float distance = speed * dt;
            int steps = Mathf.Max(1, Mathf.CeilToInt(distance / maxStep));
            float h = dt / steps;
            for (int i = 0; i < steps && state == State.Flying; i++) Step(h);

            // Safety: if the ball somehow stays up for very long without reaching the paddle, tilt it a little.
            if (state == State.Flying && Time.time - lastPaddleTime > 20f)
            {
                lastPaddleTime = Time.time;
                velocity = Rotate(velocity, UnityEngine.Random.Range(-12f, 12f));
                EnforceAngle();
            }
        }

        private void Step(float h)
        {
            Vector2 prev = ball.anchoredPosition;
            Vector2 p = prev + velocity * h;
            float half = paddle.FieldHalfWidth;

            // Side walls + ceiling.
            if (p.x - radius < -half) { p.x = -half + radius; if (velocity.x < 0) { velocity.x = -velocity.x; Tap(); } }
            if (p.x + radius > half) { p.x = half - radius; if (velocity.x > 0) { velocity.x = -velocity.x; Tap(); } }
            if (p.y + radius > ceilingY) { p.y = ceilingY - radius; if (velocity.y > 0) { velocity.y = -velocity.y; Tap(); } }

            // Paddle (a pill shape). Tested every sub-step against where the paddle is NOW, from any direction, so a
            // paddle that slides under the ball a moment late, swipes in from the side or meets it on the very end
            // still bounces it - the ball can never pass through the paddle.
            float top = paddle.TopY, capR = paddle.HalfHeight, py = paddle.Y;
            float dxp = p.x - paddle.X;
            float seg = Mathf.Max(0f, paddle.HalfWidth - capR);
            Vector2 toBall = new Vector2(dxp - Mathf.Clamp(dxp, -seg, seg), p.y - py);
            float dist = toBall.magnitude;
            bool overlapping = dist < capR + radius;
            bool crossingTop = p.y - radius >= top - 12f && Mathf.Abs(dxp) <= paddle.HalfWidth + paddle.CatchMargin + radius * 0.5f;
            bool notPast = Mathf.Max(prev.y, p.y) >= py - capR;   // centre not yet below the paddle's bottom edge
            if (velocity.y < 0f && p.y - radius <= top && notPast && (crossingTop || overlapping))
            {
                float offset = Mathf.Clamp(dxp / paddle.HalfWidth, -1f, 1f);
                float a = offset * maxPaddleAngle * Mathf.Deg2Rad;
                velocity = new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * speed;
                p.y = top + radius;
                lastPaddleTime = Time.time;
                GameManager.Instance.SoundManager.PlaySFX(SoundManager.SfxType.PaddleBounce);
                paddle.Rect.DOKill(true);
                paddle.Rect.DOPunchScale(new Vector3(0.04f, -0.12f, 0f), 0.2f, 6, 0.6f);
                OnPaddleHit?.Invoke(offset);
            }
            else if (overlapping)
            {
                // Already past the paddle (or just bounced and the paddle swept into it): push it out, never through.
                Vector2 n = dist > 1e-3f ? toBall / dist : (dxp >= 0f ? Vector2.right : Vector2.left);
                p += n * (capR + radius - dist + 0.05f);
                float vn = Vector2.Dot(velocity, n);
                if (vn < 0f) velocity -= 2f * vn * n;
                p.x = Mathf.Clamp(p.x, -half + radius, half - radius);
            }

            // Solids: resolve the deepest contact this step (others are handled next step).
            BounceShape best = null; Vector2 bestN = Vector2.zero; float bestDepth = 0f;
            List<BounceShape> shapes = field.Shapes;
            for (int i = 0; i < shapes.Count; i++)
            {
                BounceShape s = shapes[i];
                if (!s.Active) continue;
                if (s.Contact(playArea, p, radius, out Vector2 n, out float depth) && depth > bestDepth)
                {
                    best = s; bestN = n; bestDepth = depth;
                }
            }
            if (best != null)
            {
                p += bestN * (bestDepth + 0.05f);
                float vn = Vector2.Dot(velocity, bestN);
                if (vn < 0f)
                {
                    velocity -= 2f * vn * bestN;
                    EnforceAngle();
                    if (!lastHit.TryGetValue(best, out float t) || Time.time - t > 0.08f)
                    {
                        lastHit[best] = Time.time;
                        field.LastContact = p - bestN * radius;
                        GameManager.Instance.SoundManager.PlaySFX(best.sfx);
                        best.onHit?.Invoke();
                        OnShapeHit?.Invoke(best);
                    }
                }
                // A solid pushed the ball into a wall: keep it inside.
                p.x = Mathf.Clamp(p.x, -half + radius, half - radius);
                p.y = Mathf.Min(p.y, ceilingY - radius);
            }

            ball.anchoredPosition = p;

            if (p.y < missY)
            {
                state = State.Hidden;
                velocity = Vector2.zero;
                OnMiss?.Invoke();
            }
        }

        private void Tap() => GameManager.Instance.SoundManager.PlaySFX(SoundManager.SfxType.WallTap);

        // Constant speed, never too flat.
        private void EnforceAngle()
        {
            Vector2 dir = velocity.sqrMagnitude > 1e-4f ? velocity.normalized : Vector2.up;
            if (Mathf.Abs(dir.y) < minVertical)
            {
                float sy = dir.y >= 0f ? 1f : -1f;
                float sx = dir.x >= 0f ? 1f : -1f;
                dir = new Vector2(sx * Mathf.Sqrt(1f - minVertical * minVertical), sy * minVertical);
            }
            velocity = dir * speed;
        }

        private static Vector2 Rotate(Vector2 v, float deg)
        {
            float a = deg * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
            return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
        }

        /// <summary>Where the ball will cross the paddle's top line (walls reflected; solids ignored). NaN when going up.</summary>
        public float PredictLandingX()
        {
            if (state != State.Flying || velocity.y >= 0f) return float.NaN;
            Vector2 p = ball.anchoredPosition;
            float t = (p.y - radius - paddle.TopY) / -velocity.y;
            float x = p.x + velocity.x * t;
            float lo = -paddle.FieldHalfWidth + radius, hi = paddle.FieldHalfWidth - radius, w = hi - lo;
            float u = Mathf.Repeat(x - lo, 2f * w);
            return lo + (u <= w ? u : 2f * w - u);
        }

        public void SetSpeed(float newSpeed)
        {
            speed = newSpeed;
            if (state == State.Flying) velocity = velocity.normalized * speed;
        }
    }
}
