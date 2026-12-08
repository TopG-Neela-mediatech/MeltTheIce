using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace tmkoc.melttheice
{
    /// <summary>
    /// Makes the lava ball look hot: a pulsing orange glow behind it, a slow roll in the direction it travels and a
    /// short trail of embers while it flies. Visual only - physics stay in BallController.
    /// </summary>
    public class BallFx : MonoBehaviour
    {
        [SerializeField] private BallController ball;
        [Tooltip("The ball's art (rotates).")]
        [SerializeField] private RectTransform art;
        [Tooltip("Soft glow behind the ball (child of the ball, drawn first).")]
        [SerializeField] private Image glow;
        [Tooltip("Embers are spawned here (a layer drawn behind the ball).")]
        [SerializeField] private RectTransform trailLayer;
        [SerializeField] private Sprite emberSprite;

        [Header("Glow")]
        [SerializeField] private Color glowColour = new Color(1f, 0.5f, 0.1f, 0.85f);
        [SerializeField] private float pulseScale = 1.15f;
        [SerializeField] private float pulsePeriod = 0.45f;

        [Header("Trail")]
        [SerializeField] private float emberInterval = 0.035f;
        [SerializeField] private float emberLife = 0.32f;
        [SerializeField] private float emberSize = 46f;
        [SerializeField] private Color emberColour = new Color(1f, 0.62f, 0.15f, 0.8f);
        [Tooltip("Degrees of roll per unit travelled sideways.")]
        [SerializeField] private float rollPerUnit = 0.5f;

        private float emberTimer;
        private Image[] embers;
        private int nextEmber;

        private void Start()
        {
            if (glow != null)
            {
                glow.color = glowColour;
                glow.rectTransform.localScale = Vector3.one;
                glow.rectTransform.DOScale(pulseScale, pulsePeriod).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine);
                glow.DOFade(glowColour.a * 0.7f, pulsePeriod * 0.8f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine);
            }
            if (trailLayer != null && emberSprite != null)
            {
                embers = new Image[Mathf.CeilToInt(emberLife / emberInterval) + 2];
                for (int i = 0; i < embers.Length; i++)
                {
                    var go = new GameObject("Ember", typeof(RectTransform));
                    go.layer = trailLayer.gameObject.layer;
                    var rt = (RectTransform)go.transform;
                    rt.SetParent(trailLayer, false);
                    rt.sizeDelta = new Vector2(emberSize, emberSize);
                    var img = go.AddComponent<Image>();
                    img.sprite = emberSprite;
                    img.raycastTarget = false;
                    go.SetActive(false);
                    embers[i] = img;
                }
            }
        }

        private void OnDestroy()
        {
            if (glow != null) { glow.rectTransform.DOKill(); glow.DOKill(); }
        }

        private void Update()
        {
            if (ball == null) return;
            bool flying = ball.IsFlying;
            if (art != null && flying) art.Rotate(0f, 0f, -ball.Velocity.x * rollPerUnit * Time.deltaTime);
            if (!flying || embers == null) return;
            emberTimer -= Time.deltaTime;
            if (emberTimer > 0f) return;
            emberTimer = emberInterval;
            Image e = embers[nextEmber];
            nextEmber = (nextEmber + 1) % embers.Length;
            RectTransform rt = e.rectTransform;
            rt.DOKill(); e.DOKill();
            e.gameObject.SetActive(true);
            rt.anchoredPosition = ball.Position + Random.insideUnitCircle * 6f;
            rt.localScale = Vector3.one * Random.Range(0.85f, 1.05f);
            e.color = emberColour;
            rt.DOScale(0.15f, emberLife).SetEase(Ease.InQuad);
            e.DOFade(0f, emberLife).SetEase(Ease.InQuad).OnComplete(() => e.gameObject.SetActive(false));
        }
    }
}
