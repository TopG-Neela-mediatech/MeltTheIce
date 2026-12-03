using UnityEngine;
using UnityEngine.UI;

namespace tmkoc.melttheice
{
    // Hint button (top-right): replays the level instruction and shows the aim cue from the paddle.
    public class HUDController : MonoBehaviour
    {
        [SerializeField] private Button hintButton;
        [SerializeField] private MeltMissionController missionController;

        private void Awake()
        {
            hintButton.onClick.AddListener(OnHint);
        }

        private void OnHint()
        {
            GameManager.Instance.SoundManager.PlaySFX(SoundManager.SfxType.Click);
            missionController.OnHint();
        }
    }
}
