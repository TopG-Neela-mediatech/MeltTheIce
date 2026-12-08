using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace tmkoc.melttheice
{
    /// <summary>
    /// Makes the lava ball burn: a soft orange glow that gently breathes around the ball, a small hot core,
    /// a slow roll, and a fire trail of embers that rise and go yellow -> orange -> red as they fade.
    /// Visual only - physics stay in BallController.
    /// </summary>
    public class BallFx : MonoBehaviour
    {
        [SerializeField] private BallController ball;
        [Tooltip("The ball's art (rotates).")]
        [SerializeField] private RectTransform art;
        [Tooltip("Big soft orange glow around the ball, drawn behind the art.")]
        [SerializeField] private Image glow;
        [Tooltip("Small hot halo hugging the ball.")]
        [SerializeField] private Image core;
        [Tooltip("Trail embers are spawned here (a layer drawn behind the ball).")]
        [SerializeField] private RectTransform trailLayer;
        [SerializeField] private Sprite flameSprite;

        [Header("Glow")]
        [SerializeField] private Color glowColour = new Color(1f, 0.42f, 0.02f, 1f);
        [SerializeField] private Color coreColour = new Color(1f, 0.8f, 0.3f, 0.85f);
        [Tooltip("The glow breathes between 1 and this scale.")]
        [SerializeField] private float glowPulse = 1.12f;
        [SerializeField] private float glowPulseTime = 0.6f;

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

        private void Start()
        {
            if (glow != null)
            {
                glow.color = glowColour;
                RectTransform g = glow.rectTransform;
                g.localScale = Vector3.one;
                g.DOScale(glowPulse, glowPulseTime).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine);
                glow.DOFade(glowColour.a * 0.75f, glowPulseTime * 1.3f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine);
            }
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
            if (glow != null) { glow.rectTransform.DOKill(); glow.DOKill(); }
        }

        private void Update()
        {
            if (ball == null) return;
            float dt = Time.deltaTime;
            bool flying = ball.IsFlying;
            Vector2 v = ball.Velocity;
            if (art != null && flying) art.Rotate(0f, 0f, -v.x * rollPerUnit * dt);

            UpdateLicks(dt);
            if (!flying || licks == null) return;
            lickTimer -= dt;
            if (lickTimer > 0f) return;
            lickTimer = lickInterval;
            SpawnLick(v);
        }

        private void SpawnLick(Vector2 v)
        {
            Lick l = licks[nextLick];
            RectTransform rt = l.img.rectTransform;
            l.img.gameObject.SetActive(true);
            l.age = 0f;
            l.life = lickLife * Random.Range(0.8f, 1.15f);
            // Embers rise like smoke from a fire and drift a little behind the ball.
            Vector2 back = v.sqrMagnitude > 1f ? -v.normalized : Vector2.zero;
            l.vel = Vector2.up * lickDrift * Random.Range(0.7f, 1.1f) + back * 30f + Random.insideUnitCircle * 12f;
            l.spin = Random.Range(-15f, 15f);
            rt.anchoredPosition = ball.Position + Random.insideUnitCircle * 8f;
            rt.localEulerAngles = new Vector3(0f, 0f, Random.Range(-8f, 8f));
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
