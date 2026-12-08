using UnityEngine;

namespace tmkoc.melttheice
{
    /// <summary>
    /// Moves the paddle and the water pool (with its pillars) down toward the bottom of the screen, so the play area
    /// between the ice and the paddle is as tall as the screen allows. On tall phones (19.5:9, 20:9 ...) the extra
    /// height below the 1080x1920 design is used (up to maxShift); on 16:9 phones and tablets only minShift is used.
    /// Everything is in PlayArea units, so it still lines up when TabSwitcher scales the PlayArea on tablets.
    /// Re-applies when the screen size changes.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class PlayAreaBottomFit : MonoBehaviour
    {
        [SerializeField] private RectTransform canvasRect;
        [SerializeField] private RectTransform playArea;
        [Tooltip("The bottom slice of the background (pillars + pool). Its design position is the unshifted one.")]
        [SerializeField] private RectTransform poolBackground;
        [SerializeField] private RectTransform dragArea;
        [SerializeField] private PaddleController paddle;
        [SerializeField] private BallController ball;
        [SerializeField] private IceField field;
        [Header("Design positions (PlayArea units, no shift)")]
        [SerializeField] private float paddleY = -650f;
        [SerializeField] private float missY = -790f;
        [SerializeField] private float dropletFloorY = -815f;
        [SerializeField] private float poolY = -992.5f;

        [Header("Shift")]
        [Tooltip("Always move down at least this much (crops a little of the pool's lower rim on 16:9).")]
        [SerializeField] private float minShift = 60f;
        [Tooltip("Never move down more than this, however tall the screen.")]
        [SerializeField] private float maxShift = 260f;
        [Tooltip("Space kept below the pool rim on tall screens.")]
        [SerializeField] private float bottomMargin = 40f;

        private Vector2 lastCanvas;
        private float lastScale = -1f;

        public float Shift { get; private set; }

        private void Awake() => Apply();

        private void LateUpdate()
        {
            if (canvasRect == null || playArea == null) return;
            if (canvasRect.rect.size != lastCanvas || !Mathf.Approximately(playArea.localScale.y, lastScale)) Apply();
        }

        public void Apply()
        {
            if (canvasRect == null || playArea == null) return;
            lastCanvas = canvasRect.rect.size;
            lastScale = playArea.localScale.y;
            float scale = Mathf.Max(0.01f, lastScale);
            // Room below the design rectangle, in PlayArea units (the PlayArea is centred on the canvas).
            float extraBelow = (lastCanvas.y / scale - 1920f) * 0.5f - bottomMargin;
            Shift = Mathf.Clamp(extraBelow, minShift, maxShift);

            if (poolBackground != null) poolBackground.anchoredPosition = new Vector2(poolBackground.anchoredPosition.x, poolY - Shift);
            if (paddle != null) paddle.SetY(paddleY - Shift);
            if (ball != null) ball.SetMissY(missY - Shift);
            if (field != null) field.SetDropletFloor(dropletFloorY - Shift);
            if (dragArea != null)
            {
                // From the ice ledge down past the bottom of any screen.
                float top = dragArea.anchoredPosition.y + dragArea.sizeDelta.y * 0.5f;
                float bottom = -960f - maxShift - 200f;
                dragArea.sizeDelta = new Vector2(dragArea.sizeDelta.x, top - bottom);
                dragArea.anchoredPosition = new Vector2(dragArea.anchoredPosition.x, (top + bottom) * 0.5f);
            }
        }
    }
}
