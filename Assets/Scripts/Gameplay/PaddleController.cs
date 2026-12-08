using UnityEngine;
using UnityEngine.EventSystems;

namespace tmkoc.melttheice
{
    /// <summary>
    /// The teal paddle. The child drags (or taps) anywhere in the lower play field and the paddle slides to that x,
    /// clamped inside the side walls. Works in PlayArea units, so tablet scaling and any screen size are handled.
    /// </summary>
    public class PaddleController : MonoBehaviour
    {
        [SerializeField] private RectTransform playArea;
        [SerializeField] private RectTransform paddle;
        [SerializeField] private float fieldHalfWidth = 480f;
        [Tooltip("Units per second; fast enough to feel direct, but never teleports.")]
        [SerializeField] private float followSpeed = 4200f;
        [SerializeField] private float paddleHeight = 70f;

        private float targetX;
        private bool inputEnabled;
        private float catchMargin;

        /// <summary>Time.time of the last touch / drag on the paddle area (while input is enabled).</summary>
        public float LastInteractTime { get; private set; } = -100f;
        /// <summary>A finger is down on the paddle area.</summary>
        public bool PointerHeld { get; set; }

        public float X => paddle.anchoredPosition.x;
        public float Y => paddle.anchoredPosition.y;
        public float HalfWidth => paddle.rect.width * 0.5f;
        public float TopY => Y + paddleHeight * 0.5f;
        public float HalfHeight => paddleHeight * 0.5f;
        public float CatchMargin => catchMargin;
        public float FieldHalfWidth => fieldHalfWidth;
        public RectTransform Rect => paddle;
        public bool InputEnabled => inputEnabled;
        /// <summary>Where the paddle slides to. Setting it counts as the player moving the paddle (used by test bots).</summary>
        public float TargetX { get => targetX; set { targetX = ClampX(value); LastInteractTime = Time.time; } }

        public void Setup(LevelData data)
        {
            paddle.sizeDelta = new Vector2(data.paddleWidth, paddle.sizeDelta.y);
            catchMargin = data.catchMargin;
            paddle.anchoredPosition = new Vector2(0f, paddle.anchoredPosition.y);
            targetX = 0f;
            inputEnabled = false;
            LastInteractTime = -100f;
        }

        public void SetInputEnabled(bool enabled) => inputEnabled = enabled;

        /// <summary>Paddle height on screen (PlayAreaBottomFit moves it down on tall screens).</summary>
        public void SetY(float y) => paddle.anchoredPosition = new Vector2(paddle.anchoredPosition.x, y);

        public void PointerAt(PointerEventData e)
        {
            if (!inputEnabled) return;
            LastInteractTime = Time.time;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(playArea, e.position, e.pressEventCamera, out Vector2 local))
                targetX = ClampX(local.x);
        }

        private float ClampX(float x)
        {
            float limit = Mathf.Max(0f, fieldHalfWidth - HalfWidth);
            return Mathf.Clamp(x, -limit, limit);
        }

        private void Update()
        {
            Vector2 p = paddle.anchoredPosition;
            float x = Mathf.MoveTowards(p.x, ClampX(targetX), followSpeed * Time.deltaTime);
            if (!Mathf.Approximately(x, p.x)) paddle.anchoredPosition = new Vector2(x, p.y);
        }
    }
}
