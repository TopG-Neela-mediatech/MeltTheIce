using UnityEngine;
using UnityEngine.UI;

namespace tmkoc.melttheice
{
    /// <summary>
    /// Gentle snow drifting down over the whole screen so the scene never looks still. Flakes are pooled UI images on a
    /// stretched layer; bigger flakes are nearer, so they fall faster and are brighter. They never take touches.
    /// </summary>
    public class SnowFall : MonoBehaviour
    {
        [SerializeField] private Sprite flakeSprite;
        [SerializeField] private int flakeCount = 55;
        [SerializeField] private Vector2 sizeRange = new Vector2(9f, 28f);
        [Tooltip("Fall speed (canvas units per second) for the smallest and biggest flakes.")]
        [SerializeField] private Vector2 fallSpeed = new Vector2(35f, 115f);
        [SerializeField] private Vector2 alphaRange = new Vector2(0.3f, 0.8f);
        [SerializeField] private float swayAmount = 28f;
        [Tooltip("Steady sideways drift (wind).")]
        [SerializeField] private float wind = 8f;

        private struct Flake { public RectTransform rt; public float x, y, speed, sway, swayFreq, phase; }

        private RectTransform layer;
        private Flake[] flakes;

        private void Start()
        {
            layer = (RectTransform)transform;
            if (flakeSprite == null) return;
            flakes = new Flake[flakeCount];
            Vector2 half = HalfSize();
            for (int i = 0; i < flakeCount; i++)
            {
                float depth = Random.value;
                float size = Mathf.Lerp(sizeRange.x, sizeRange.y, depth * depth);
                var go = new GameObject("Flake", typeof(RectTransform));
                go.layer = gameObject.layer;
                var rt = (RectTransform)go.transform;
                rt.SetParent(layer, false);
                rt.sizeDelta = new Vector2(size, size);
                var img = go.AddComponent<Image>();
                img.sprite = flakeSprite;
                img.raycastTarget = false;
                img.color = new Color(1f, 1f, 1f, Mathf.Lerp(alphaRange.x, alphaRange.y, depth));
                flakes[i] = new Flake
                {
                    rt = rt,
                    x = Random.Range(-half.x, half.x),
                    y = Random.Range(-half.y, half.y),
                    speed = Mathf.Lerp(fallSpeed.x, fallSpeed.y, depth) * Random.Range(0.85f, 1.15f),
                    sway = swayAmount * Random.Range(0.5f, 1.2f),
                    swayFreq = Random.Range(0.4f, 1.1f),
                    phase = Random.value * Mathf.PI * 2f,
                };
            }
        }

        private Vector2 HalfSize() => new Vector2(Mathf.Max(layer.rect.width, 100f), Mathf.Max(layer.rect.height, 100f)) * 0.5f;

        private void Update()
        {
            if (flakes == null) return;
            float dt = Time.deltaTime, t = Time.time;
            Vector2 half = HalfSize();
            float margin = sizeRange.y + swayAmount;
            for (int i = 0; i < flakes.Length; i++)
            {
                Flake f = flakes[i];
                f.y -= f.speed * dt;
                f.x += wind * dt;
                if (f.y < -half.y - margin) { f.y = half.y + margin; f.x = Random.Range(-half.x, half.x); }
                if (f.x > half.x + margin) f.x = -half.x - margin;
                f.rt.anchoredPosition = new Vector2(f.x + Mathf.Sin(t * f.swayFreq + f.phase) * f.sway, f.y);
                flakes[i] = f;
            }
        }
    }
}
