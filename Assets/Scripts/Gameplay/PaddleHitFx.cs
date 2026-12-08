using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace tmkoc.melttheice
{
    /// <summary>
    /// Bounce feedback, on a stretched layer in the PlayArea:
    ///  - Paddle hit: a bright ring flash, a soft glow pop and a burst of icy + ember sparks fanning upwards, plus a light
    ///    haptic tap.
    ///  - Side wall bounce: the same ring, flash and sparks, turned to face out of the wall.
    ///  - Ceiling bounce: a small, subtle puff of icy sparks.
    /// </summary>
    public class PaddleHitFx : MonoBehaviour
    {
        [SerializeField] private BallController ball;
        [SerializeField] private PaddleController paddle;
        [SerializeField] private Sprite sparkSprite;
        [SerializeField] private Sprite ringSprite;

        [Header("Paddle hit")]
        [SerializeField] private int paddleSparks = 16;
        [SerializeField] private Vector2 paddleSparkSize = new Vector2(14f, 32f);
        [SerializeField] private Vector2 paddleSparkSpeed = new Vector2(220f, 480f);
        [SerializeField] private Color ringColour = new Color(1f, 0.93f, 0.7f, 0.95f);
        [SerializeField] private float ringSize = 200f;
        [SerializeField] private Color flashColour = new Color(1f, 0.8f, 0.4f, 0.7f);
        [SerializeField] private bool haptics = true;

        [Header("Wall bounce")]
        [Tooltip("Side walls get the full paddle effect (ring, flash, sparks); the ceiling a small puff.")]
        [SerializeField] private bool sideWallsFull = true;
        [SerializeField] private int wallSparks = 6;
        [SerializeField] private Vector2 wallSparkSize = new Vector2(8f, 16f);
        [SerializeField] private Vector2 wallSparkSpeed = new Vector2(90f, 200f);
        [SerializeField] private float wallSparkAlpha = 0.75f;

        [Header("Sparks")]
        [SerializeField] private float sparkLife = 0.5f;
        [SerializeField] private float gravity = 700f;
        [SerializeField] private Color sparkIce = new Color(0.35f, 0.75f, 1f, 1f);   // saturated, so it shows on the pale ice
        [SerializeField] private Color sparkHot = new Color(1f, 0.7f, 0.25f, 1f);

        private struct Spark { public Image img; public Vector2 vel; public float age, life, alpha; }

        private Spark[] sparks;
        private int nextSpark;
        private Image ring, flash;

        private void Start()
        {
            var layer = (RectTransform)transform;
            if (sparkSprite != null)
            {
                sparks = new Spark[64];
                for (int i = 0; i < sparks.Length; i++)
                {
                    sparks[i].img = NewImage("Spark", layer, sparkSprite);
                    sparks[i].img.gameObject.SetActive(false);
                }
                flash = NewImage("Flash", layer, sparkSprite);
                flash.gameObject.SetActive(false);
            }
            if (ringSprite != null)
            {
                ring = NewImage("Ring", layer, ringSprite);
                ring.rectTransform.sizeDelta = new Vector2(ringSize, ringSize * 0.5f);   // flattened: lies on the paddle
                ring.gameObject.SetActive(false);
            }
            if (ball != null) { ball.OnPaddleHit += OnPaddleHit; ball.OnWallHit += OnWallHit; }
        }

        private void OnDestroy()
        {
            if (ball != null) { ball.OnPaddleHit -= OnPaddleHit; ball.OnWallHit -= OnWallHit; }
            foreach (Image img in new[] { ring, flash })
                if (img != null) { img.rectTransform.DOKill(); img.DOKill(); }
        }

        private static Image NewImage(string name, RectTransform parent, Sprite sprite)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.raycastTarget = false;
            return img;
        }

        private void OnPaddleHit(float offset)
        {
            if (paddle == null) return;
            var at = new Vector2(paddle.X + offset * paddle.HalfWidth, paddle.TopY + 4f);
            if (haptics) Haptics.Light();
            Impact(at, Vector2.up);
        }

        // The full bounce effect: ring lying on the surface, glow flash and a fan of sparks along the surface normal.
        private void Impact(Vector2 at, Vector2 normal)
        {
            Pop(ring, at, ringColour, 0.3f, 1f, 0.32f);
            if (ring != null) ring.rectTransform.localEulerAngles = new Vector3(0f, 0f, Vector2.SignedAngle(Vector2.up, normal));
            if (flash != null) flash.rectTransform.sizeDelta = new Vector2(150f, 150f);
            Pop(flash, at, flashColour, 0.5f, 1.1f, 0.22f);

            Vector2 along = new Vector2(normal.y, -normal.x);
            for (int i = 0; i < paddleSparks; i++)
                Emit(at + along * Random.Range(-20f, 20f), Rotate(normal, Random.Range(-75f, 75f)),
                     paddleSparkSpeed, paddleSparkSize, i % 2 == 0 ? sparkHot : sparkIce, 1f);
        }

        private void OnWallHit(Vector2 at, Vector2 normal)
        {
            // Side walls get the same effect as the paddle; the ceiling (behind the ice) just a small puff.
            if (sideWallsFull && Mathf.Abs(normal.x) > 0.5f) { Impact(at, normal); return; }
            for (int i = 0; i < wallSparks; i++)
            {
                Vector2 dir = Rotate(normal, Random.Range(-60f, 60f));
                Emit(at, dir, wallSparkSpeed, wallSparkSize, sparkIce, wallSparkAlpha);
            }
        }

        private static void Pop(Image img, Vector2 at, Color colour, float fromScale, float toScale, float time)
        {
            if (img == null) return;
            RectTransform rt = img.rectTransform;
            rt.DOKill(); img.DOKill();
            img.gameObject.SetActive(true);
            rt.anchoredPosition = at;
            rt.localScale = Vector3.one * fromScale;
            img.color = colour;
            rt.DOScale(toScale, time).SetEase(Ease.OutQuad);
            img.DOFade(0f, time).SetEase(Ease.InQuad).OnComplete(() => img.gameObject.SetActive(false));
        }

        private void Emit(Vector2 at, Vector2 dir, Vector2 speed, Vector2 sizeRange, Color colour, float alpha)
        {
            if (sparks == null) return;
            Spark s = sparks[nextSpark];
            s.vel = dir * Random.Range(speed.x, speed.y);
            s.age = 0f;
            s.life = sparkLife * Random.Range(0.7f, 1.2f);
            s.alpha = alpha;
            s.img.gameObject.SetActive(true);
            s.img.color = new Color(colour.r, colour.g, colour.b, alpha);
            float size = Random.Range(sizeRange.x, sizeRange.y);
            s.img.rectTransform.sizeDelta = new Vector2(size, size);
            s.img.rectTransform.anchoredPosition = at;
            s.img.rectTransform.localScale = Vector3.one;
            sparks[nextSpark] = s;
            nextSpark = (nextSpark + 1) % sparks.Length;
        }

        private static Vector2 Rotate(Vector2 v, float degrees)
        {
            float r = degrees * Mathf.Deg2Rad, c = Mathf.Cos(r), s = Mathf.Sin(r);
            return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
        }

        private void Update()
        {
            if (sparks == null) return;
            float dt = Time.deltaTime;
            for (int i = 0; i < sparks.Length; i++)
            {
                Spark s = sparks[i];
                if (!s.img.gameObject.activeSelf) continue;
                s.age += dt;
                float k = s.age / s.life;
                if (k >= 1f) { s.img.gameObject.SetActive(false); sparks[i] = s; continue; }
                s.vel.y -= gravity * dt;
                s.vel *= 1f - 2.5f * dt;
                RectTransform rt = s.img.rectTransform;
                rt.anchoredPosition += s.vel * dt;
                rt.localScale = Vector3.one * (1f - k * 0.7f);
                Color c = s.img.color; c.a = s.alpha * (1f - k * k); s.img.color = c;
                sparks[i] = s;
            }
        }
    }
}
