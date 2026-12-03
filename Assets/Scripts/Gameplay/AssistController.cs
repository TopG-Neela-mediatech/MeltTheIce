using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace tmkoc.melttheice
{
    /// <summary>
    /// Help for young players:
    ///  - Tutorial hand (level 1): shows where the falling ball will land until the child has made two catches.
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

        private readonly List<Image> dots = new List<Image>();
        private bool tutorial;
        private int tutorialCatches;
        private int catchesWithoutUseful;
        private int missStreak;
        private float cueUntil;
        private Vector2 handBase;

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
        }

        public void ResetLevel(bool showTutorial)
        {
            tutorial = showTutorial;
            tutorialCatches = 0;
            catchesWithoutUseful = 0;
            missStreak = 0;
            HideCue();
            hand.DOKill();
            hand.gameObject.SetActive(false);
        }

        public void StopAll()
        {
            tutorial = false;
            HideCue();
            hand.DOKill();
            hand.gameObject.SetActive(false);
        }

        public void OnPaddleCatch()
        {
            missStreak = 0;
            if (tutorial && ++tutorialCatches >= 2) { tutorial = false; hand.gameObject.SetActive(false); }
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

            if (!tutorial) return;
            float landing = ball.PredictLandingX();
            bool show = !float.IsNaN(landing) && ball.Position.y < 250f;
            if (show)
            {
                if (!hand.gameObject.activeSelf)
                {
                    hand.gameObject.SetActive(true);
                    hand.DOKill();
                    hand.localScale = Vector3.one;
                    hand.DOScale(0.88f, 0.35f).SetLoops(-1, LoopType.Yoyo);
                }
                handBase = new Vector2(landing, paddle.Y - 40f);
                hand.anchoredPosition = Vector2.Lerp(hand.anchoredPosition, handBase, 1f - Mathf.Exp(-12f * Time.deltaTime));
            }
            else if (hand.gameObject.activeSelf && ball.Current != BallController.State.Flying)
            {
                hand.DOKill();
                hand.gameObject.SetActive(false);
            }
        }
    }
}
