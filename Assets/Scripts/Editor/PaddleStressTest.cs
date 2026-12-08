#if UNITY_EDITOR
using System.Text;
using UnityEditor;
using UnityEngine;

namespace tmkoc.melttheice.EditorTools
{
    /// <summary>
    /// Dev tool (play mode): hammers the ball / paddle contact the way a child plays - arriving late, catching on the
    /// very edge, jittering, swiping across under the ball, plus the odd frame hitch - and counts every time the ball
    /// visibly goes THROUGH the paddle (its centre inside the paddle body, then lost without a bounce).
    /// Ice is made unbreakable during the test so a level never ends. Report: console + SessionState "MeltTheIcePaddleStress".
    /// </summary>
    public static class PaddleStressTest
    {
        public static int Drops = 160;
        static readonly int[] Levels = { 0, 3, 7, 9 };   // paddle 420 / 340 / 330 / 330, different layouts
        static readonly string[] Names = { "late", "edge", "jitter", "swipe", "normal", "hitch" };

        static int drops, catches, misses, through, levelSlot, strategy, swipeDir;
        static int[] perStrategyDrops = new int[6], perStrategyThrough = new int[6];
        static float prevVy, lateGap, parkX, edgeSign, edgeFactor, aimOffset;
        static bool insideBody, subscribed, loading;
        static int loadFrame;
        static BallController hooked;
        static readonly StringBuilder log = new StringBuilder();

        [MenuItem("Tools/Melt The Ice/Paddle Stress Test (play mode)")]
        public static void Run()
        {
            if (!Application.isPlaying) { Debug.LogWarning("[PaddleStress] Enter play mode first."); return; }
            Application.runInBackground = true;
            var story = Object.FindFirstObjectByType<StoryController>(FindObjectsInactive.Include);
            if (story != null && story.gameObject.activeInHierarchy) story.SkipStory();
            drops = catches = misses = through = 0; levelSlot = 0;
            perStrategyDrops = new int[6]; perStrategyThrough = new int[6];
            log.Clear();
            MeltMissionController.TestInfiniteLives = true;   // the bots miss on purpose; keep the level going
            SessionState.EraseString("MeltTheIcePaddleStress");
            LoadLevel();
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
        }

        static void LoadLevel()
        {
            var lm = GameManager.Instance.LevelManager;
            typeof(LevelManager).GetProperty("currentLevelIndex").SetValue(lm, Levels[levelSlot]);
            lm.RetryLevel();
            loading = true; loadFrame = Time.frameCount; prevVy = 0f; insideBody = false;
        }

        static void Tick()
        {
            if (!Application.isPlaying) { EditorApplication.update -= Tick; return; }
            EditorApplication.QueuePlayerLoopUpdate();
            var ball = Object.FindFirstObjectByType<BallController>();
            var paddle = Object.FindFirstObjectByType<PaddleController>();
            var field = Object.FindFirstObjectByType<IceField>();
            if (ball == null || paddle == null || field == null) return;

            if (hooked != ball)
            {
                hooked = ball;
                ball.OnPaddleHit += _ => { if (!loading) { catches++; insideBody = false; } };
                ball.OnMiss += () =>
                {
                    if (loading) return;
                    misses++;
                    if (insideBody)
                    {
                        through++; perStrategyThrough[strategy]++;
                        if (through <= 12) log.AppendLine($"  THROUGH #{through}: level {Levels[levelSlot] + 1}, strategy {Names[strategy]}");
                    }
                    insideBody = false;
                };
            }

            // Ice never breaks during the test, so the level keeps going.
            foreach (var s in field.Shapes) s.onHit = null;

            if (loading)
            {
                if (Time.frameCount - loadFrame < 30) return;
                loading = false;
            }

            if (ball.Current == BallController.State.Held) paddle.TargetX = paddle.X;   // touch: serve the ball
            if (!ball.IsFlying) { prevVy = 0f; return; }

            Vector2 bp = ball.Position;
            Vector2 v = ball.Velocity;
            float hw = paddle.HalfWidth;
            float capR = paddle.HalfHeight;

            // A new drop starts whenever the ball turns downward.
            if (v.y < 0f && prevVy >= 0f) NewDrop(ball, paddle);
            prevVy = v.y;

            // Detection: ball centre inside the paddle body (between its top and bottom, within its length).
            float dx = bp.x - paddle.X;
            if (Mathf.Abs(dx) < hw - 5f && bp.y < paddle.TopY - 4f && bp.y > paddle.Y - capR) insideBody = true;

            // Bot.
            if (v.y < 0f)
            {
                float landing = ball.PredictLandingX();
                if (float.IsNaN(landing)) landing = bp.x;
                float gap = bp.y - ball.Radius - paddle.TopY;
                switch (strategy)
                {
                    case 0: // late: stays away, then dives in at the last moment (sometimes after the ball is level with it)
                        paddle.TargetX = gap > lateGap ? parkX : landing + aimOffset;
                        break;
                    case 1: // edge: lands on / just past the very end of the paddle
                        paddle.TargetX = landing - edgeSign * hw * edgeFactor;
                        break;
                    case 2: // jitter: a frantic finger
                        paddle.TargetX = landing + Random.Range(-1.4f, 1.4f) * hw;
                        break;
                    case 3: // swipe: whips the paddle wall to wall as the ball arrives
                        if (gap < 90f) paddle.TargetX = swipeDir * paddle.FieldHalfWidth;
                        else paddle.TargetX = -swipeDir * paddle.FieldHalfWidth;
                        break;
                    case 4: // normal play
                        paddle.TargetX = landing + aimOffset;
                        break;
                    case 5: // hitch: late arrival plus a long frame (slow device / GC spike)
                        paddle.TargetX = gap > lateGap ? parkX : landing;
                        if (gap < lateGap + 30f && gap > lateGap - 30f && Random.value < 0.3f) System.Threading.Thread.Sleep(90);
                        break;
                }
            }

            if (drops >= Drops) Finish();
        }

        static void NewDrop(BallController ball, PaddleController paddle)
        {
            drops++;
            if (drops % (Drops / Levels.Length) == 0 && levelSlot < Levels.Length - 1) { levelSlot++; LoadLevel(); return; }
            strategy = Random.Range(0, Names.Length);
            perStrategyDrops[strategy]++;
            float landing = ball.PredictLandingX();
            float hw = paddle.HalfWidth;
            lateGap = Random.Range(-55f, 40f);
            float side = landing > 0 ? -1f : 1f;
            parkX = landing + side * (hw + Random.Range(40f, 200f));
            edgeSign = Random.value < 0.5f ? -1f : 1f;
            edgeFactor = Random.Range(0.85f, 1.3f);
            aimOffset = Random.Range(-0.6f, 0.6f) * hw;
            swipeDir = Random.value < 0.5f ? -1 : 1;
            insideBody = false;
        }

        static void Finish()
        {
            EditorApplication.update -= Tick;
            MeltMissionController.TestInfiniteLives = false;
            hooked = null;
            var sb = new StringBuilder();
            sb.AppendLine($"[PaddleStress] drops {drops}, catches {catches}, misses {misses}, PASS-THROUGH {through}");
            for (int i = 0; i < Names.Length; i++) sb.AppendLine($"  {Names[i]}: drops {perStrategyDrops[i]}, through {perStrategyThrough[i]}");
            sb.Append(log);
            SessionState.SetString("MeltTheIcePaddleStress", sb.ToString());
            Debug.Log(sb.ToString());
        }
    }
}
#endif
