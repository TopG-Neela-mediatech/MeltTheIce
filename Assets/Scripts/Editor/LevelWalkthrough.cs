#if UNITY_EDITOR
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace tmkoc.melttheice.EditorTools
{
    /// <summary>
    /// Dev tool (play mode, Device Simulator): a bot plays all ten levels and captures the key moments of each
    /// on a notch phone and a 4:3 tablet, plus a layout report per capture and a physics sanity log
    /// (ball outside the walls, stuck ball, level time, misses). Captures go to Temp/LevelWalkthrough;
    /// the report goes to the console and SessionState "MeltTheIceWalkthrough".
    /// The bot catches the ball and aims at the nearest target, missing on purpose once per level to test the chute return.
    /// </summary>
    public static class LevelWalkthrough
    {
        const BindingFlags NP = BindingFlags.NonPublic | BindingFlags.Instance;
        public static int PhoneDevice = 25;  // Apple iPhone X (notch)
        public static int TabletDevice = 0;  // Apple iPad (5th gen), 4:3
        public static float LevelTimeout = 240f;
        const string Folder = "Temp/LevelWalkthrough/";

        enum Step { LoadLevel, PhoneStart, TabletStart, BackToPhone, Play, Done }

        static Step step;
        static int level, frameMark, misses, outOfBounds, catches;
        static float levelStart;
        static bool missedOnPurpose, wantMiss, subscribed;
        static float aimJitter, heldSince = -1f;
        static readonly HashSet<string> shots = new HashSet<string>();
        static readonly StringBuilder report = new StringBuilder();

        [MenuItem("Tools/Melt The Ice/Level Walkthrough (all levels, play mode)")]
        public static void Run() => RunFrom(0);

        /// <summary>Walk through from this level (0-based) to the last one.</summary>
        public static void RunFrom(int startLevel)
        {
            if (!Application.isPlaying) { Debug.LogWarning("[LevelWalkthrough] Enter play mode first."); return; }
            Application.runInBackground = true;
            var story = Object.FindFirstObjectByType<StoryController>(FindObjectsInactive.Include);
            if (story != null && story.gameObject.activeInHierarchy) story.SkipStory();
            report.Clear(); report.AppendLine("[LevelWalkthrough]");
            shots.Clear();
            level = startLevel; step = Step.LoadLevel;
            SessionState.EraseString("MeltTheIceWalkthrough");
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
        }

        static bool FramesPassed(int n) => Time.frameCount - frameMark >= n;
        static void Mark() => frameMark = Time.frameCount;

        static void Tick()
        {
            if (!Application.isPlaying) { EditorApplication.update -= Tick; return; }
            EditorApplication.QueuePlayerLoopUpdate();
            var lm = GameManager.Instance != null ? GameManager.Instance.LevelManager : null;
            if (lm == null) return;
            var ball = Object.FindFirstObjectByType<BallController>();
            if (!subscribed && ball != null)
            {
                subscribed = true;
                ball.OnMiss += () => misses++;
                ball.OnPaddleHit += _ => { catches++; aimJitter = Random.Range(-0.25f, 0.25f); };
            }

            switch (step)
            {
                case Step.LoadLevel:
                    typeof(LevelManager).GetProperty("currentLevelIndex").SetValue(lm, level);
                    lm.RetryLevel();
                    misses = outOfBounds = catches = 0; missedOnPurpose = false; wantMiss = false;
                    levelStart = Time.time;
                    SimulatorUiCheck.SetDevice(PhoneDevice);
                    Mark(); step = Step.PhoneStart;
                    break;

                case Step.PhoneStart:
                    if (!FramesPassed(90)) return;
                    Shot("1_start_phone");
                    SimulatorUiCheck.SetDevice(TabletDevice);
                    Mark(); step = Step.TabletStart;
                    break;

                case Step.TabletStart:
                    if (!FramesPassed(8)) return;
                    Shot("1_start_tablet");
                    SimulatorUiCheck.SetDevice(PhoneDevice);
                    Mark(); step = Step.BackToPhone;
                    break;

                case Step.BackToPhone:
                    if (!FramesPassed(8)) return;
                    step = Step.Play;
                    break;

                case Step.Play:
                    Play(lm, ball);
                    break;
            }
        }

        static void Play(LevelManager lm, BallController ball)
        {
            var paddle = Object.FindFirstObjectByType<PaddleController>();
            var field = Object.FindFirstObjectByType<IceField>();
            var mission = Object.FindFirstObjectByType<MeltMissionController>();

            // Physics sanity.
            if (ball.IsFlying)
            {
                Vector2 p = ball.Position;
                if (Mathf.Abs(p.x) > ball.WallHalfAt(p.y) - ball.Radius + 1f || p.y > ball.CeilingY - ball.Radius + 1f) outOfBounds++;
            }

            // Moments worth a picture.
            int total = field.Blocks.Count;
            if (field.RemainingIce < total && field.RemainingIce > 0) Shot("2_progress");
            if (field.HasDivider && field.DividerOpen) Shot("3_divider_open");
            var landing = GameObject.Find("ToyLanding");
            var toy = GameObject.Find("Toy");
            if (toy != null && landing != null && toy.transform.parent == landing.transform.parent
                && Vector2.Distance(((RectTransform)toy.transform).anchoredPosition, ((RectTransform)landing.transform).anchoredPosition) < 5f) Shot("4_rescue");
            var medal = GameObject.Find("MedalPanel");
            var ribbon = medal != null ? medal.transform.Find("TitleRibbon") : null;
            if (ribbon != null && medal.GetComponent<CanvasGroup>().alpha > 0.95f && ribbon.localScale.x > 0.99f) Shot("5_medal");

            // Win pop-up: next level (or finish).
            var wl = WinLosePanelScript.Instance;
            if (wl != null && !mission.LevelActive && field.IsCleared)
            {
                var b = (UnityEngine.UI.Button)typeof(WinLosePanelScript).GetField("nextOrRestartButton", NP).GetValue(wl);
                if (b.enabled && b.transform.localScale.x > 0.99f)
                {
                    Shot("6_popup");
                    report.AppendLine($"Level {level + 1}: complete in {Time.time - levelStart:0}s, catches {catches}, misses {misses}, out-of-bounds frames {outOfBounds}");
                    level++;
                    b.onClick.Invoke();
                    if (level >= lm.TotalLevels) Finish();
                    else step = Step.LoadLevel;
                    return;
                }
            }

            if (Time.time - levelStart > LevelTimeout && mission.LevelActive)
            {
                report.AppendLine($"Level {level + 1}: TIMEOUT after {LevelTimeout}s, ice left {field.RemainingIce}, catches {catches}, misses {misses}");
                Shot("x_timeout");
                level++;
                if (level >= lm.TotalLevels) Finish(); else step = Step.LoadLevel;
                return;
            }

            // Bot: miss once (after a few catches) to test the chute return; otherwise catch and aim.
            // The ball waits on the paddle for a touch: "touch" it after a moment (long enough to see the sliding hand).
            if (mission.LevelActive && ball.Current == BallController.State.Held)
            {
                if (heldSince < 0f) heldSince = Time.time;
                if (Time.time - heldSince > 1.5f) { paddle.TargetX = paddle.X + 1f; heldSince = -1f; }
                return;
            }
            heldSince = -1f;
            if (!mission.LevelActive || !ball.IsFlying) return;
            if (!missedOnPurpose && catches >= 3) { wantMiss = true; }
            float landingX = ball.PredictLandingX();
            if (float.IsNaN(landingX)) return;
            if (wantMiss)
            {
                paddle.TargetX = landingX > 0 ? -paddle.FieldHalfWidth : paddle.FieldHalfWidth;
                if (misses > 0) { wantMiss = false; missedOnPurpose = true; }
                return;
            }
            float offset = aimJitter;
            if (field.FindAimTarget(landingX, out Vector2 target, out _))
            {
                Vector2 from = new Vector2(landingX, paddle.TopY);
                float angle = Mathf.Atan2(target.x - from.x, target.y - from.y) * Mathf.Rad2Deg;
                offset = Mathf.Clamp(angle / 60f + aimJitter * 0.4f, -0.9f, 0.9f);
            }
            paddle.TargetX = landingX - offset * paddle.HalfWidth;
        }

        static void Shot(string name)
        {
            string key = level + name;
            if (!shots.Add(key)) return;
            string file = $"{Folder}L{level + 1:00}_{name}.png";
            SimulatorUiCheck.Capture(file);
            report.Append($"L{level + 1} {name}: ").Append(SimulatorUiCheck.Report());
        }

        static void Finish()
        {
            step = Step.Done;
            EditorApplication.update -= Tick;
            subscribed = false;
            SessionState.SetString("MeltTheIceWalkthrough", report.ToString());
            Debug.Log(report.ToString());
        }
    }
}
#endif
