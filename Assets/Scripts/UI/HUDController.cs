using DG.Tweening;
using TMPro;
using UnityEngine;

namespace tmkoc.melttheice
{
    // Lives pill (top-right): a heart and the number of lives left. Gaining a life pops the pill, losing one shakes it.
    public class HUDController : MonoBehaviour
    {
        [SerializeField] private RectTransform livesPanel;
        [SerializeField] private RectTransform heart;
        [SerializeField] private TextMeshProUGUI livesText;

        private int shown = -1;

        public void SetLives(int lives, bool animate)
        {
            if (livesText != null) livesText.text = lives.ToString();
            if (livesPanel == null) { shown = lives; return; }
            livesPanel.DOKill(true);
            if (heart != null) heart.DOKill(true);
            if (animate && shown >= 0 && lives != shown)
            {
                if (lives > shown)
                {
                    livesPanel.DOPunchScale(Vector3.one * 0.2f, 0.45f, 6, 0.6f);
                    if (heart != null) heart.DOPunchScale(Vector3.one * 0.45f, 0.5f, 6, 0.6f);
                }
                else
                {
                    livesPanel.DOShakeAnchorPos(0.45f, new Vector2(16f, 0f), 18, 0f);
                    if (heart != null) heart.DOPunchScale(Vector3.one * -0.3f, 0.4f, 6, 0.6f);
                }
            }
            shown = lives;
        }
    }
}
