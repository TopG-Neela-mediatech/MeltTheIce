using System;
using UnityEngine;

namespace tmkoc.melttheice
{
    public enum ToyType { Penguin, Teddy, Rocket, Yoyo }

    // The new skill each level introduces; highlighted while the level intro line plays.
    public enum IntroFocus { None, Catch, SideTargets, ThickIce, FixedBumper, MovingBumper, MovingIce, TwoLayers, AngledBumpers, Switches, Combined }

    // All positions are in PlayArea units (portrait 1080 x 1920 design, origin at the centre).
    [Serializable]
    public class IceSpec
    {
        public Vector2 pos;
        public Vector2 size = new Vector2(170f, 120f);
        [Tooltip("Thick ice needs two hits; the first leaves a smaller, partly melted block.")]
        public bool thick;
        [Tooltip("Rides on the moving ice frame. pos is then relative to the frame.")]
        public bool onFrame;
        [Tooltip("Behind the divider (level 7): reachable only after the front layer melts.")]
        public bool rear;
    }

    [Serializable]
    public class BumperSpec
    {
        public Vector2 pos;
        public float length = 360f;
        public float thickness = 110f;
        [Tooltip("Degrees, counter-clockwise.")]
        public float angle;
        [Tooltip("0 = fixed. Otherwise slides +-range along x on a visible rail.")]
        public float moveRange;
        public float movePeriod = 7f;
        [Range(0f, 1f)] public float phase;
    }

    [Serializable]
    public class WallSpec
    {
        public Vector2 pos;
        public Vector2 size;
    }

    [Serializable]
    public class SwitchSpec
    {
        public Vector2 pos;
        [Tooltip("Index of the ice block that covers this switch (it can't be hit until that ice melts).")]
        public int coverIce = -1;
    }

    [Serializable]
    public class LatchSpec
    {
        public Vector2 pos;
        [Tooltip("Slides towards -x when it opens (left-hand latch).")]
        public bool flip;
        [Tooltip("Opens when these ice blocks are melted...")]
        public int[] ice = new int[0];
        [Tooltip("...and this switch is on (-1 = none).")]
        public int switchIndex = -1;
    }

    [CreateAssetMenu(fileName = "LevelData", menuName = "MeltTheIce/Level Data")]
    public class LevelData : ScriptableObject
    {
        [Header("Toy")]
        public ToyType toy;

        [Header("Ball + paddle")]
        public float ballSpeed = 700f;
        public float paddleWidth = 340f;
        [Tooltip("Extra catch range either side of the paddle (forgiving catches).")]
        public float catchMargin = 24f;
        [Tooltip("Launch direction is picked within +- this many degrees of straight up.")]
        public float launchSpread = 18f;

        [Header("Layout")]
        public IceSpec[] ice = new IceSpec[0];
        public BumperSpec[] bumpers = new BumperSpec[0];
        public WallSpec[] walls = new WallSpec[0];
        public SwitchSpec[] switches = new SwitchSpec[0];
        public LatchSpec[] latches = new LatchSpec[0];

        [Header("Moving ice frame (levels 6, 10)")]
        public bool frameMoves;
        public Vector2 framePos = new Vector2(0f, 330f);
        public float frameRange = 100f;
        public float framePeriod = 7f;
        [Tooltip("How far below the frame centre its rail runs (more for two rows of ice on the frame).")]
        public float frameRailDrop = 82f;

        [Header("Divider (level 7)")]
        public bool hasDivider;
        public float dividerY = 255f;

        [Header("Timer (0 = off: the toy is always safe)")]
        public float timeLimit;

        [Header("Reward")]
        [Tooltip("Shown after the rescue when not empty (level 5: Toy Rescue, level 10: Workshop Rescue Champion).")]
        public string medalTitle;

        [Header("Intro")]
        public IntroFocus introFocus;
    }
}
