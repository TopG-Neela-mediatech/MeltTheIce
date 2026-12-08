using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace tmkoc.melttheice
{
    /// <summary>
    /// Makes the lava ball burn: two gently flickering flame tongues standing straight up on the ball (optionally they
    /// can trail the ball instead), a small hot core, a slow roll, and flame licks that rise and go
    /// yellow -> orange -> red as they fade. Visual only - physics stay in BallController.
    /// </summary>
    public class BallFx : MonoBehaviour
    {
        [SerializeField] private BallController ball;
        [Tooltip("The ball's art (rotates).")]
        [SerializeField] private RectTransform art;
        [Tooltip("Outer (orange-red) flame tongue, child of the ball, drawn behind the art. Pivot near its round base.")]
        [SerializeField] private Image flameOuter;
        [Tooltip("Inner (yellow) flame tongue, drawn over the outer one.")]
        [SerializeField] private Image flameInner;
        [Tooltip("Small hot halo hugging the ball.")]
        [SerializeField] private Image core;
        [Tooltip("Flame licks are spawned here (a layer drawn behind the ball).")]
        [SerializeField] private RectTransform trailLayer;
        [SerializeField] private Sprite flameSprite;

        [Header("Flame")]
        [SerializeField] private Color outerColour = new Color(1f, 0.36f, 0.04f, 0.95f);
        [SerializeField] private Color innerColour = new Color(1f, 0.86f, 0.3f, 1f);
        [SerializeField] private Color coreColour = new Color(1f, 0.8f, 0.3f, 0.85f);
        [Tooltip("How much the flames flicker (0 = steady).")]
        [SerializeField] private float flicker = 0.45f;
        [Tooltip("Flicker speed (noise steps per second).")]
        [SerializeField] private float flickerSpeed = 4f;
        [Tooltip("Off (default): the flame always points straight up, like a real fire. On: it swings round to trail the ball.")]
        [SerializeField] private bool followVelocity = false;
        [Tooltip("Flames stretch this much longer while the ball flies (only when following the velocity).")]
        [SerializeField] private float flyStretch = 1.3f;
        [Tooltip("How fast the flames swing round to trail the ball (degrees per second).")]
        [SerializeField] private float turnSpeed = 900f;

        [Header("Trail")]
        [SerializeField] private float lickInterval = 0.018f;
        [SerializeField] private float lickLife = 0.38f;
        [SerializeField] private Vector2 lickSize = new Vector2(74f, 74f);
        [SerializeField] private float lickDrift = 90f;
        [SerializeField] private Color lickHot = new Color(1f, 0.9f, 0.4f, 0.95f);
        [SerializeField] private Color lickMid = new Color(1f, 0.45f, 0.06f, 0.85f);
        [SerializeField] private Color lickCool = new Color(0.75f, 0.12f, 0.04f, 0f);
        [Tooltip("Degrees of roll per unit travelled sideways.")]
        [SerializeField] private float rollPerUnit = 0.5f;

        private struct Lick { public Image img; public float age, life, spin; public Vector2 vel; }

        private Lick[] licks;
        private int nextLick;
        private float lickTimer;
        private float angle;          // degrees: 0 = flame points up
        private Vector3 outerBase, innerBase;
        private float seed;

        private void Start()
        {
            seed = Random.value * 100f;
            if (flameOuter != null) { flameOuter.color = outerColour; outerBase = flameOuter.rectTransform.localScale; }
            if (flameInner != null) { flameInner.color = innerColour; innerBase = flameInner.rectTransform.localScale; }
            if (core != null)
            {
                core.color = coreColour;
                core.rectTransform.localScale = Vector3.one;
                core.rectTransform.DOScale(1.1f, 0.2f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine);
            }
            if (trailLayer != null && flameSprite != null)
            {
                licks = new Lick[Mathf.CeilToInt(lickLife / lickInterval) + 3];
                for (int i = 0; i < licks.Length; i++)
                {
                    var go = new GameObject("FlameLick", typeof(RectTransform));
                    go.layer = trailLayer.gameObject.layer;
                    var rt = (RectTransform)go.transform;
                    rt.SetParent(trailLayer, false);
                    rt.sizeDelta = lickSize;
                    var img = go.AddComponent<Image>();
                    img.sprite = flameSprite;
                    img.raycastTarget = false;
                    go.SetActive(false);
                    licks[i].img = img;
                }
            }
        }

        private void OnDestroy()
        {
            if (core != null) core.rectTransform.DOKill();
        }

        private void Update()
        {
            if (ball == null) return;
            float dt = Time.deltaTime;
            bool flying = ball.IsFlying;
            Vector2 v = ball.Velocity;
            if (art != null && flying) art.Rotate(0f, 0f, -v.x * rollPerUnit * dt);

            // Flames trail the ball: they point opposite to its velocity, or straight up while it waits on the paddle.
            float target = followVelocity && flying && v.sqrMagnitude > 1f ? Mathf.Atan2(v.x, -v.y) * Mathf.Rad2Deg : 0f;
            angle = Mathf.MoveTowardsAngle(angle, target, turnSpeed * dt);
            float stretch = followVelocity && flying ? flyStretch : 1f;
            float t = Time.time * flickerSpeed + seed;
            Flame(flameOuter, outerBase, stretch, t, 0.10f, 0.22f);
            Flame(flameInner, innerBase, stretch, t + 37f, 0.12f, 0.28f);

            UpdateLicks(dt);
            if (!flying || licks == null) return;
            lickTimer -= dt;
            if (lickTimer > 0f) return;
            lickTimer = lickInterval;
            SpawnLick(v);
        }

        private void Flame(Image img, Vector3 baseScale, float stretch, float t, float wobbleX, float wobbleY)
        {
            if (img == null) return;
            float nx = (Mathf.PerlinNoise(t, 0.3f) - 0.5f) * 2f * flicker;
            float ny = (Mathf.PerlinNoise(0.7f, t * 1.3f) - 0.5f) * 2f * flicker;
            RectTransform rt = img.rectTransform;
            rt.localScale = new Vector3(baseScale.x * (1f + nx * wobbleX), baseScale.y * stretch * (1f + ny * wobbleY), 1f);
            rt.localEulerAngles = new Vector3(0f, 0f, angle);
        }

        private void SpawnLick(Vector2 v)
        {
            Lick l = licks[nextLick];
            RectTransform rt = l.img.rectTransform;
            l.img.gameObject.SetActive(true);
            l.age = 0f;
            l.life = lickLife * Random.Range(0.8f, 1.15f);
            // Licks rise like smoke from a fire and drift a little behind the ball.
            Vector2 back = v.sqrMagnitude > 1f ? -v.normalized : Vector2.zero;
            l.vel = Vector2.up * lickDrift * Random.Range(0.7f, 1.1f) + back * 30f + Random.insideUnitCircle * 12f;
            l.spin = Random.Range(-15f, 15f);
            rt.anchoredPosition = ball.Position + Random.insideUnitCircle * 8f;
            rt.localEulerAngles = new Vector3(0f, 0f, angle + Random.Range(-8f, 8f));
            rt.localScale = Vector3.one * Random.Range(0.85f, 1.1f);
            l.img.color = lickHot;
            licks[nextLick] = l;
            nextLick = (nextLick + 1) % licks.Length;
        }

        private void UpdateLicks(float dt)
        {
            if (licks == null) return;
            for (int i = 0; i < licks.Length; i++)
            {
                Lick l = licks[i];
                if (!l.img.gameObject.activeSelf) continue;
                l.age += dt;
                float k = l.age / l.life;
                if (k >= 1f) { l.img.gameObject.SetActive(false); licks[i] = l; continue; }
                RectTransform rt = l.img.rectTransform;
                rt.anchoredPosition += l.vel * dt;
                rt.localEulerAngles += new Vector3(0f, 0f, l.spin * dt);
                float s = Mathf.Lerp(1f, 0.25f, k * k);
                rt.localScale = new Vector3(s, s * (1f + k * 0.4f), 1f);
                l.img.color = k < 0.4f ? Color.Lerp(lickHot, lickMid, k / 0.4f) : Color.Lerp(lickMid, lickCool, (k - 0.4f) / 0.6f);
                licks[i] = l;
            }
        }
    }
}
