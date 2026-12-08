using System.Collections;
using UnityEngine;

namespace tmkoc.melttheice
{
    /// <summary>
    /// Runs one level: builds the field, plays the intro, launches the ball automatically, returns missed balls through the
    /// chute after a short pause, opens the level-7 divider, and when every target is done plays the rescue (+ medal)
    /// before reporting the win to LevelManager (which saves and shows the Playschool pop-up).
    /// </summary>
    public class MeltMissionController : MonoBehaviour
    {
        [SerializeField] private IceField field;
        [SerializeField] private BallController ball;
        [SerializeField] private PaddleController paddle;
        [SerializeField] private AssistController assist;
        [SerializeField] private RescueSequence rescue;
        [SerializeField] private ProgressPanel progress;
        [SerializeField] private float launchDelay = 1.2f;
        [SerializeField] private float missReturnDelay = 1.1f;

        private Coroutine flowRoutine;
        private Coroutine ballRoutine;
        private bool levelActive;
        private bool firstCatchSaid;

        public bool LevelActive => levelActive;

        private void Start()
        {
            GameManager.Instance.OnLevelReset += ResetLevel;
            GameManager.Instance.OnLevelLose += OnLevelLose;
            field.OnAllCleared += OnAllCleared;
            field.OnDividerReady += OnDividerReady;
            field.OnIceChanged += OnIceChanged;
            field.OnSwitchChanged += OnSwitchChanged;
            ball.OnPaddleHit += OnPaddleHit;
            ball.OnMiss += OnMiss;
            SetupLevel();
        }

        private void ResetLevel()
        {
            GameManager.Instance.OnLevelStart -= BeginGameplay;
            StopRoutines();
            assist.StopAll();
            SetupLevel();
        }

        private void StopRoutines()
        {
            if (flowRoutine != null) { StopCoroutine(flowRoutine); flowRoutine = null; }
            if (ballRoutine != null) { StopCoroutine(ballRoutine); ballRoutine = null; }
        }

        private void SetupLevel()
        {
            levelActive = false;
            firstCatchSaid = false;
            LevelManager levelManager = GameManager.Instance.LevelManager;
            LevelData data = levelManager.CurrentLevelData;

            GameManager.Instance.SoundManager.ResetThrottles();
            rescue.ResetScene(data);
            field.Build(data);
            paddle.Setup(data);
            ball.Setup(data);
            progress.Setup(field, rescue.ToySprite(data.toy));
            assist.ResetLevel(levelManager.currentLevelIndex == 0);
            levelManager.HideTimer();

            // Wait for the level to start (it is delayed while the story plays); handles either Start order.
            if (levelManager.HasLevelStarted)
            {
                BeginGameplay();
            }
            else
            {
                GameManager.Instance.OnLevelStart -= BeginGameplay;
                GameManager.Instance.OnLevelStart += BeginGameplay;
            }
        }

        private void BeginGameplay()
        {
            GameManager.Instance.OnLevelStart -= BeginGameplay;
            flowRoutine = StartCoroutine(IntroRoutine());
        }

        private IEnumerator IntroRoutine()
        {
            LevelManager levelManager = GameManager.Instance.LevelManager;
            levelActive = true;
            paddle.SetInputEnabled(true);
            field.StartMovers();
            levelManager.StartTimer();
            GameManager.Instance.SoundManager.PlayLevelIntro(levelManager.currentLevelIndex);
            yield return new WaitForSeconds(0.3f);
            FocusIntro(levelManager.CurrentLevelData.introFocus);
            ballRoutine = StartCoroutine(LaunchAfter(launchDelay));
            flowRoutine = null;
        }

        // One new idea per level, shown with a short highlight while the intro line plays.
        private void FocusIntro(IntroFocus focus)
        {
            switch (focus)
            {
                case IntroFocus.SideTargets:
                case IntroFocus.AngledBumpers:
                case IntroFocus.Switches:
                    assist.ShowCue(false);
                    break;
            }
        }

        private IEnumerator LaunchAfter(float delay)
        {
            ball.Hold();
            yield return new WaitForSeconds(delay);
            if (!levelActive) yield break;
            float spread = GameManager.Instance.LevelManager.CurrentLevelData.launchSpread;
            ball.Launch(Random.Range(-spread, spread));
            ballRoutine = null;
        }

        private void OnPaddleHit(float offset)
        {
            if (!levelActive) return;
            assist.OnPaddleCatch();
            if (!firstCatchSaid && GameManager.Instance.LevelManager.currentLevelIndex == 0)
            {
                firstCatchSaid = true;
                GameManager.Instance.SoundManager.PlayFirstCatch();
            }
        }

        private void OnIceChanged(IceField.IceBlock block) => assist.OnUsefulHit();
        private void OnSwitchChanged(IceField.SwitchTarget s) { if (s.on) assist.OnUsefulHit(); }

        // A missed ball rolls back through the chute after a short pause; nothing melted is lost.
        private void OnMiss()
        {
            if (!levelActive) return;
            GameManager.Instance.SoundManager.PlaySFX(SoundManager.SfxType.Miss);
            GameManager.Instance.SoundManager.PlayMiss();
            assist.OnMiss();
            if (ballRoutine != null) StopCoroutine(ballRoutine);
            ballRoutine = StartCoroutine(ReturnBall());
        }

        private IEnumerator ReturnBall()
        {
            yield return new WaitForSeconds(missReturnDelay);
            if (!levelActive) yield break;
            ballRoutine = StartCoroutine(LaunchAfter(0.8f));
        }

        // Level 7: pause the ball while the divider slides away and the rear ice is shown.
        private void OnDividerReady()
        {
            if (!levelActive || field.IsCleared) return;
            if (flowRoutine != null) StopCoroutine(flowRoutine);
            flowRoutine = StartCoroutine(DividerRoutine());
        }

        private IEnumerator DividerRoutine()
        {
            ball.Freeze(true);
            field.StopMovers();
            GameManager.Instance.SoundManager.PlayDividerOpen();
            yield return new WaitForSeconds(field.RetractDivider());
            if (levelActive)
            {
                ball.Freeze(false);
                field.StartMovers();
            }
            flowRoutine = null;
        }

        private void OnAllCleared()
        {
            if (!levelActive) return;
            levelActive = false;
            StopRoutines();
            flowRoutine = StartCoroutine(CompleteRoutine());
        }

        // Out of time (timed levels only): freeze; the retry pop-up restarts the level.
        private void OnLevelLose()
        {
            if (!levelActive) return;
            levelActive = false;
            StopRoutines();
            paddle.SetInputEnabled(false);
            assist.StopAll();
            field.StopMovers();
            ball.Hide();
        }

        private IEnumerator CompleteRoutine()
        {
            LevelManager levelManager = GameManager.Instance.LevelManager;
            levelManager.StopTimer();
            levelManager.HideTimer();
            paddle.SetInputEnabled(false);
            assist.StopAll();
            field.StopMovers();
            ball.Hide();
            field.FadeOutField(0.5f); // clears the stage (bumpers, rails, latches) for the toy's hop and dance
            yield return new WaitForSeconds(0.5f);

            LevelData data = levelManager.CurrentLevelData;
            yield return rescue.Play(data.toy);
            if (!string.IsNullOrEmpty(data.medalTitle))
                yield return rescue.ShowMedal(data.medalTitle, levelManager.IsLastLevel);
            flowRoutine = null;
            GameManager.Instance.InvokeLevelWin();
        }

        /// <summary>Hint button: replay the level's instruction and show the aim cue.</summary>
        public void OnHint()
        {
            if (!levelActive) return;
            GameManager.Instance.SoundManager.StopVoice();
            GameManager.Instance.SoundManager.PlayLevelIntro(GameManager.Instance.LevelManager.currentLevelIndex);
            assist.ShowCue(false);
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnLevelStart -= BeginGameplay;
                GameManager.Instance.OnLevelReset -= ResetLevel;
                GameManager.Instance.OnLevelLose -= OnLevelLose;
            }
            if (field != null)
            {
                field.OnAllCleared -= OnAllCleared;
                field.OnDividerReady -= OnDividerReady;
                field.OnIceChanged -= OnIceChanged;
                field.OnSwitchChanged -= OnSwitchChanged;
            }
            if (ball != null) { ball.OnPaddleHit -= OnPaddleHit; ball.OnMiss -= OnMiss; }
        }
    }
}
