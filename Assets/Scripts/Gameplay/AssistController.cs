using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace tmkoc.melttheice
{
    /// <summary>
    /// Help for young players:
    ///  - Move hint: a hand drags a faint silhouette of the paddle (and the ball resting on it) out from behind the
    ///    real paddle to the right, then keeps swinging it smoothly right <-> left. On the first level it shows from the start, and on any level it comes
    ///    back after idleSeconds without a touch; it goes away as soon as the child touches / slides the paddle.
    ///  - Aim cue: after several catches with no useful hit, or on the hint button, a dotted line from the paddle edge to a
    ///    reachable target and a glow on that edge of the paddle.
    ///  - After repeated misses moving ice / bumpers slow down (progress is never lost).
    /// </summary>
    public class AssistController : MonoBehaviour
    {
        [SerializeField] private RectTransform playArea;
        [SerializeField] private BallController ball;
        [SerializeField] private PaddleController paddle;
        [SerializeField] private IceField field;
        [SerializeField] private RectTransform hand;
        [SerializeField] private RectTransform cueLayer;
        [SerializeField] private Image dotTemplate;
        [SerializeField] private Image edgeGlow;
        [SerializeField] private int dotCount = 9;
        [SerializeField] private int catchesBeforeCue = 3;
        [SerializeField] private int missesBeforeSlow = 2;
        [SerializeField] private float maxPaddleAngle = 60f;
        [Header("Move hint")]
        [Tooltip("Show the move hint after this many seconds without touching the paddle.")]
        [SerializeField] private float idleSeconds = 10f;
        [Tooltip("The real paddle and ball art; the silhouette copies their sprites and sizes.")]
        [SerializeField] private Image paddleImage;
        [SerializeField] private Image ballArtImage;
        [SerializeField] private Color ghostColour = new Color(0.06f, 0.22f, 0.42f, 0.45f);
        [Tooltip("The silhouette is dragged out this far past the paddle's own width (less if the wall is closer).")]
        [SerializeField] private float ghostGap = 30f;
        [SerializeField] private float dragTime = 1.1f;

        private RectTransform ghost;
        private CanvasGroup ghostGroup, handGroup;
        private Image ghostBody, ghostBall;
        private Sequence hintLoop;

        private readonly List<Image> dots = new List<Image>();
        private bool idleWatch;
        private bool handShowing;
        private float watchStart;
        private float handShownAt;
        private int catchesWithoutUseful;
        private int missStreak;
        private float cueUntil;

        public bool CueVisible => Time.time < cueUntil;

        private void Awake()
        {
            dotTemplate.gameObject.SetActive(false);
            for (int i = 0; i < dotCount; i++)
            {
                Image d = Instantiate(dotTemplate, cueLayer);
                d.name = "CueDot" + (i + 1);
                dots.Add(d);
            }
            HideCue();
            hand.gameObject.SetActive(false);
            BuildGhosts();
        }

        // One faint silhouette (paddle + ball) that sits behind the real paddle until the hand drags it out.
        private void BuildGhosts()
        {
            if (paddleImage == null) return;
            var root = new GameObject("PaddleGhost", typeof(RectTransform));
            root.layer = cueLayer.gameObject.layer;
            ghost = (RectTransform)root.transform;
            ghost.SetParent(paddle.Rect.parent, false);
            ghost.SetSiblingIndex(paddle.Rect.GetSiblingIndex());   // behind the real paddle
            ghostGroup = root.AddComponent<CanvasGroup>();
            ghostGroup.blocksRaycasts = false;
            ghostBody = GhostImage("Paddle", ghost, paddleImage);
            ghostBall = ballArtImage != null ? GhostImage("Ball", ghost, ballArtImage) : null;
            root.SetActive(false);
            handGroup = hand.GetComponent<CanvasGroup>();
            if (handGroup == null) handGroup = hand.gameObject.AddComponent<CanvasGroup>();
            handGroup.blocksRaycasts = false;
        }

        private Image GhostImage(string name, RectTransform parent, Image source)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.sprite = source.sprite;
            img.type = source.type;
            img.pixelsPerUnitMultiplier = source.pixelsPerUnitMultiplier;
            img.preserveAspect = source.preserveAspect;
            img.raycastTarget = false;
            img.color = ghostColour;
            return img;
        }

        public void ResetLevel()
        {
            idleWatch = false;
            catchesWithoutUseful = 0;
            missStreak = 0;
            HideCue();
            HideHand();
        }

        /// <summary>Level started: watch for idleness; on the first level show the sliding hand straight away.</summary>
        public void StartIdleWatch(bool showNow)
        {
            idleWatch = true;
            watchStart = Time.time;
            if (showNow) ShowHand();
        }

        public void StopAll()
        {
            idleWatch = false;
            HideCue();
            HideHand();
        }

        // Move hint: the hand presses the paddle, drags a faint silhouette of it (with the ball) out from behind the real
        // one to the right, then swings it right <-> left in one continuous movement until the child touches.
        private void ShowHand()
        {
            if (handShowing) return;
            handShowing = true;
            handShownAt = Time.time;
            hand.DOKill();
            hintLoop?.Kill();
            hand.gameObject.SetActive(true);
            hand.localScale = Vector3.one;
            if (ghost == null) return;

            Vector2 paddleSize = paddle.Rect.rect.size;
            ghost.gameObject.SetActive(true);
            ghost.anchoredPosition = new Vector2(paddle.X, paddle.Y);
            ghostBody.rectTransform.sizeDelta = paddleSize;
            ghostBody.rectTransform.anchoredPosition = Vector2.zero;
            if (ghostBall != null)
            {
                ghostBall.gameObject.SetActive(ball.Current == BallController.State.Held);
                ghostBall.rectTransform.sizeDelta = new Vector2(ball.Radius * 2f, ball.Radius * 2f);
                ghostBall.rectTransform.anchoredPosition = new Vector2(0f, paddle.HalfHeight + ball.Radius + 2f);
            }
            ghostGroup.alpha = 0f;
            handGroup.alpha = 0f;

            float handY = paddle.Y - 10f;
            // Ends of the swing: one paddle width + gap each side, never past the walls.
            float full = paddleSize.x + ghostGap;
            float right = paddle.X + Mathf.Min(full, paddle.FieldHalfWidth - paddle.X - paddle.HalfWidth);
            float left = paddle.X - Mathf.Min(full, paddle.FieldHalfWidth + paddle.X - paddle.HalfWidth);
            float across = dragTime * Mathf.Max(0.5f, (right - left) / full);   // same speed for any distance
            ghost.anchoredPosition = new Vector2(paddle.X, paddle.Y);
            hand.anchoredPosition = new Vector2(paddle.X, handY);

            // Fade in on the paddle, press, drag the silhouette out to the right...
            Sequence intro = DOTween.Sequence();
            intro.Append(handGroup.DOFade(1f, 0.25f));
            intro.Join(ghostGroup.DOFade(1f, 0.25f));
            intro.Append(hand.DOScale(0.88f, 0.15f).SetEase(Ease.OutQuad));
            float outTime = across * Mathf.Max(0.3f, (right - paddle.X) / Mathf.Max(1f, right - left));
            intro.Append(ghost.DOAnchorPosX(right, outTime).SetEase(Ease.InOutSine));
            intro.Join(hand.DOAnchorPosX(right, outTime).SetEase(Ease.InOutSine));
            // ...then one smooth, endless swing right <-> left (no fading or restarting in between).
            intro.OnComplete(() =>
            {
                if (!handShowing) return;
                hintLoop = DOTween.Sequence().SetLoops(-1, LoopType.Yoyo);
                hintLoop.Append(ghost.DOAnchorPosX(left, across).SetEase(Ease.InOutSine));
                hintLoop.Join(hand.DOAnchorPosX(left, across).SetEase(Ease.InOutSine));
            });
            hintLoop = intro;
        }

        private void HideHand()
        {
            handShowing = false;
            hintLoop?.Kill();
            hintLoop = null;
            hand.DOKill();
            hand.localScale = Vector3.one;
            if (handGroup != null) { handGroup.DOKill(); handGroup.alpha = 1f; }
            hand.gameObject.SetActive(false);
            if (ghost != null) { ghostGroup.DOKill(); ghost.DOKill(); ghost.gameObject.SetActive(false); }
        }

        public void OnPaddleCatch()
        {
            missStreak = 0;
            if (++catchesWithoutUseful >= catchesBeforeCue)
            {
                catchesWithoutUseful = 0;
                ShowCue(true);
            }
        }

        public void OnUsefulHit()
        {
            catchesWithoutUseful = 0;
            if (CueVisible) HideCue();
        }

        public void OnMiss()
        {
            catchesWithoutUseful = 0;
            if (++missStreak >= missesBeforeSlow)
            {
                missStreak = 0;
                if (field.HasMovers) field.SlowMovers(0.8f);
            }
        }

        /// <summary>Dotted aim line from the paddle edge that sends the ball towards a reachable target.</summary>
        public void ShowCue(bool speak)
        {
            if (!field.FindAimTarget(paddle.X, out Vector2 target, out RectTransform targetRect)) return;
            Vector2 from = new Vector2(paddle.X, paddle.TopY + ball.Radius);
            Vector2 dir = target - from;
            float angle = Mathf.Clamp(Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg, -maxPaddleAngle, maxPaddleAngle);
            float offset = angle / maxPaddleAngle;
            Vector2 contact = new Vector2(paddle.X + offset * paddle.HalfWidth, paddle.TopY);
            Vector2 aim = new Vector2(Mathf.Sin(angle * Mathf.Deg2Rad), Mathf.Cos(angle * Mathf.Deg2Rad));
            float length = Mathf.Max(200f, Vector2.Dot(target - contact, aim));
            for (int i = 0; i < dots.Count; i++)
            {
                Image d = dots[i];
                d.DOKill();
                d.gameObject.SetActive(true);
                Vector2 p = contact + aim * (length * (i + 1) / (dots.Count + 1));
                p.x = Mathf.Clamp(p.x, -paddle.FieldHalfWidth + 12f, paddle.FieldHalfWidth - 12f);
                d.rectTransform.anchoredPosition = p;
                d.color = new Color(1f, 1f, 1f, 0f);
                d.DOFade(0.95f, 0.2f).SetDelay(i * 0.05f);
            }
            edgeGlow.DOKill();
            edgeGlow.gameObject.SetActive(true);
            edgeGlow.rectTransform.anchoredPosition = contact;
            edgeGlow.color = new Color(1f, 0.95f, 0.5f, 0f);
            edgeGlow.DOFade(0.9f, 0.3f).SetLoops(6, LoopType.Yoyo);
            field.PulseTarget(targetRect);
            cueUntil = Time.time + 3.2f;
            if (speak) GameManager.Instance.SoundManager.PlayAimCue();
        }

        private void HideCue()
        {
            cueUntil = 0f;
            foreach (Image d in dots) { d.DOKill(); d.gameObject.SetActive(false); }
            if (edgeGlow != null) { edgeGlow.DOKill(); edgeGlow.gameObject.SetActive(false); }
        }

        private void Update()
        {
            if (cueUntil > 0f && Time.time >= cueUntil) HideCue();
            // The cue follows the paddle edge it refers to only while shown; it is a snapshot, so hide it if the paddle moved far.

            if (!idleWatch) return;
            // Any touch hides the hand; no touch for idleSeconds brings it back.
            if (handShowing)
            {
                if (paddle.LastInteractTime > handShownAt || paddle.PointerHeld) { HideHand(); watchStart = Time.time; }
            }
            else if (!paddle.PointerHeld && Time.time - Mathf.Max(paddle.LastInteractTime, watchStart) >= idleSeconds)
            {
                ShowHand();
                GameManager.Instance.SoundManager.PlayIdle();   // "Swipe the paddle to melt the ice!" (never cuts a line)
            }
        }
    }
}
