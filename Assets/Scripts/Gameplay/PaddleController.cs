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

        public float X => paddle.anchoredPosition.x;
        public float Y => paddle.anchoredPosition.y;
        public float HalfWidth => paddle.rect.width * 0.5f;
        public float TopY => Y + paddleHeight * 0.5f;
        public float HalfHeight => paddleHeight * 0.5f;
        public float CatchMargin => catchMargin;
        public float FieldHalfWidth => fieldHalfWidth;
        public RectTransform Rect => paddle;
        public bool InputEnabled => inputEnabled;
        public float TargetX { get => targetX; set => targetX = ClampX(value); }

        public void Setup(LevelData data)
        {
            paddle.sizeDelta = new Vector2(data.paddleWidth, paddle.sizeDelta.y);
            catchMargin = data.catchMargin;
            paddle.anchoredPosition = new Vector2(0f, paddle.anchoredPosition.y);
            targetX = 0f;
            inputEnabled = false;
        }

        public void SetInputEnabled(bool enabled) => inputEnabled = enabled;

        public void PointerAt(PointerEventData e)
        {
            if (!inputEnabled) return;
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
