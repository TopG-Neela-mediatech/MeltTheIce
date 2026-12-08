#if UNITY_EDITOR
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace tmkoc.melttheice.EditorTools
{
    /// <summary>
    /// Builds the Melt the Ice gameplay scene (portrait, UI only) and its ten LevelData assets with the game's art
    /// (Assets/ImportedAssets/Melt the ice) plus temporary art where none exists yet.
    /// Tools > Melt The Ice > Build Scene. Safe to re-run: it rebuilds MainCanvas and Scripts and overwrites the
    /// generated assets; the Playschool back button, Others and the story canvas are kept (the story is re-laid out
    /// for portrait). Same hierarchy as Robot Rescue: BGPanel / LevelMain/PlayArea / HUD / MedalPanel + Scripts.
    /// Every image keeps its sprite's aspect (pills / panels are 9-sliced). Ends with an aspect audit.
    /// </summary>
    public static class MeltTheIceSceneBuilder
    {
        private const string Art = "Assets/ImportedAssets/Melt the ice/";
        private const string Gen = "Assets/ImportedAssets/0GameAssets/MeltTheIce/Generated/";
        private const string Reused = "Assets/ImportedAssets/0GameAssets/MeltTheIce/Reused/";
        private const string NewUI = "Assets/ImportedAssets/NewUI/";
        private const string Sounds = "Assets/ImportedAssets/00Sounds/";
        private const string DataFolder = "Assets/ScriptableObjects/MeltTheIce";
        private const string FontPath = "Assets/APIs/PlayschoolFonts/Poppins/Poppins-SemiBold SDF.asset";
        private const string ShinePath = "Assets/ImportedAssets/0GameAssets/EndPanelAssets/Shine.png";
        private const string WinLosePrefab = "Assets/Prefabs/WinLosePanelCanvas.prefab";

        private const string PillWide = NewUI + "Frame 1171276660.png";   // 1000x230 white pill
        private const string PanelFrame = NewUI + "Frame 1171276659.png"; // 475x285 white rounded panel

        // Game art (the artist's files are left untouched; crops + 9-slice borders live in their import settings).
        private const string BgArt = Art + "Melt the Ice BG.png";
        private const string IceArt = Art + "Ice cube v1.png", ThickArt = Art + "Ice cube v2.png", HalfArt = Art + "Ice cube v3.png";
        private const string BallArt = Art + "Lava ball.png", PaddleArt = Art + "Paddle.png";
        private const string BumperArt = Art + "Bumper.png", AngledArt = Art + "Angeled bumper.png";
        private const string BgExtended = Gen + "bg_extended.png"; // the BG with its edges extended (Docs/Tools/make_new_style_extras.py)

        // Design space (portrait), lined up with the background art: the arch floor is at y 200, the ledge under it at
        // y 180 (the ceiling), the ice pillars at the bottom stand at x +-440 and the pool starts at y -740.
        private const float FieldHalf = 440f, Ceiling = 180f, ArchFloor = 200f, PaddleY = -610f, PaddleH = 70f, MissY = -760f, BallR = 30f;
        // The levels were first laid out for a taller field (ceiling 410, paddle top -525, walls +-480); L() maps them.
        private const float OldCeiling = 410f, KX = FieldHalf / 480f, KY = (Ceiling - (PaddleY + PaddleH * 0.5f)) / (410f + 525f), SZ = 0.85f;

        private static readonly Dictionary<string, Vector4> SliceBorders = new Dictionary<string, Vector4>
        {
            { PillWide, new Vector4(115, 115, 115, 115) },
            { PanelFrame, new Vector4(70, 70, 70, 70) },
            { Gen + "wall_block.png", new Vector4(30, 30, 30, 30) },
            { Gen + "rail.png", new Vector4(18, 13, 18, 13) },
            { IceArt, new Vector4(230, 230, 230, 230) },
            { ThickArt, new Vector4(230, 230, 230, 230) },
            { HalfArt, new Vector4(200, 150, 200, 150) },
            { PaddleArt, new Vector4(96, 0, 96, 0) },
            { BumperArt, new Vector4(84, 0, 84, 0) },
        };

        // Sprites cut out of a larger transparent canvas (x, y from the bottom, w, h) so the art fills its rect.
        private static readonly Dictionary<string, Rect> Crops = new Dictionary<string, Rect>
        {
            { PaddleArt, new Rect(6, 153, 1012, 189) },
            { HalfArt, new Rect(0, 200, 1024, 625) },
            { AngledArt, new Rect(4, 126, 507, 268) },
            { BumperArt, new Rect(53, 42, 419, 165) },
            { BallArt, new Rect(37, 67, 428, 429) },
        };

        private static readonly Color Ink = new Color32(0x00, 0x84, 0xF0, 255);
        private static TMP_FontAsset font;

        [MenuItem("Tools/Melt The Ice/Build Scene")]
        public static void Build()
        {
            ConfigurePlayer();
            ConfigureSprites();
            font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            LevelData[] levels = BuildLevels();
            StoryData story = BuildStory();

            GameObject mainCanvas = FindRoot("MainCanvas");
            Transform backButton = FindDeep(mainCanvas.transform, "PlayschoolBackButton");
            backButton.SetParent(null, false);
            for (int i = mainCanvas.transform.childCount - 1; i >= 0; i--) Object.DestroyImmediate(mainCanvas.transform.GetChild(i).gameObject);

            GameObject oldScripts = FindRoot("Scripts");
            if (oldScripts != null) Object.DestroyImmediate(oldScripts);

            Canvas canvas = mainCanvas.GetComponent<Canvas>();
            canvas.sortingOrder = 0;
            CanvasScaler scaler = mainCanvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0f; // width: phones keep scale 1, TabSwitcher fits tablets

            var refs = new Refs();
            BuildCanvas(mainCanvas.transform, backButton, refs);
            BuildScripts(refs);
            SetupStory(story, refs);
            WireAll(refs, levels, mainCanvas);

            ArrangeRoots();
            EditorSceneManager.MarkSceneDirty(mainCanvas.scene);
            EditorSceneManager.SaveScene(mainCanvas.scene);
            Debug.Log("[MeltTheIceSceneBuilder] Scene built.\n" + AuditAspects());
        }

        #region Assets
        private static void ConfigurePlayer()
        {
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
        }

        private static void ConfigureSprites()
        {
            var paths = new List<string>();
            foreach (string folder in new[] { Gen, Reused, Art })
                foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { folder.TrimEnd('/') }))
                    paths.Add(AssetDatabase.GUIDToAssetPath(guid));
            foreach (string path in paths) Import(path, SliceBorders.TryGetValue(path, out Vector4 b) ? b : Vector4.zero);
            foreach (var kv in SliceBorders) if (!paths.Contains(kv.Key)) Import(kv.Key, kv.Value);
        }

#pragma warning disable CS0618 // TextureImporter.spritesheet: simplest way to keep one cropped sprite per file
        private static void Import(string path, Vector4 border)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer == null) { Debug.LogError("Missing texture " + path); return; }
            bool dirty = false;
            if (importer.textureType != TextureImporterType.Sprite) { importer.textureType = TextureImporterType.Sprite; dirty = true; }
            if (importer.mipmapEnabled) { importer.mipmapEnabled = false; dirty = true; }
            if (!importer.alphaIsTransparency) { importer.alphaIsTransparency = true; dirty = true; }
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            if (settings.spriteMeshType != SpriteMeshType.FullRect)
            {
                settings.spriteMeshType = SpriteMeshType.FullRect; // sliced sprites need full-rect meshes
                importer.SetTextureSettings(settings);
                dirty = true;
            }
            if (Crops.TryGetValue(path, out Rect crop))
            {
                if (importer.spriteImportMode != SpriteImportMode.Multiple)
                {
                    importer.spriteImportMode = SpriteImportMode.Multiple;
                    importer.SaveAndReimport();
                }
                var factory = new UnityEditor.U2D.Sprites.SpriteDataProviderFactories();
                factory.Init();
                var provider = factory.GetSpriteEditorDataProviderFromObject(importer);
                provider.InitSpriteEditorDataProvider();
                var rects = provider.GetSpriteRects();
                if (rects.Length != 1 || rects[0].rect != crop || rects[0].border != border)
                {
                    var sr = rects.Length > 0 ? rects[0] : new UnityEditor.SpriteRect { spriteID = GUID.Generate() };
                    sr.name = System.IO.Path.GetFileNameWithoutExtension(path);
                    sr.rect = crop;
                    sr.border = border;
                    sr.alignment = SpriteAlignment.Center;
                    sr.pivot = new Vector2(0.5f, 0.5f);
                    provider.SetSpriteRects(new[] { sr });
                    provider.Apply();
                    dirty = true;
                }
            }
            else
            {
                if (importer.spriteImportMode != SpriteImportMode.Single) { importer.spriteImportMode = SpriteImportMode.Single; dirty = true; }
                if (importer.spriteBorder != border) { importer.spriteBorder = border; dirty = true; }
            }
            if (dirty) importer.SaveAndReimport();
        }
#pragma warning restore CS0618

        private static Sprite S(string path)
        {
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null)
                foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(path)) if (o is Sprite sp) { sprite = sp; break; }
            if (sprite == null) Debug.LogError("Missing sprite " + path);
            return sprite;
        }

        private static Vector2 Fit(Sprite sprite, Vector2 box)
        {
            if (sprite == null) return box;
            float aspect = sprite.rect.width / sprite.rect.height;
            return box.x / box.y > aspect ? new Vector2(box.y * aspect, box.y) : new Vector2(box.x, box.x / aspect);
        }

        private static T CreateOrReplace<T>(string path) where T : ScriptableObject
        {
            if (!AssetDatabase.IsValidFolder("Assets/ScriptableObjects")) AssetDatabase.CreateFolder("Assets", "ScriptableObjects");
            if (!AssetDatabase.IsValidFolder(DataFolder)) AssetDatabase.CreateFolder("Assets/ScriptableObjects", "MeltTheIce");
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(asset, path);
            }
            return asset;
        }

        // Levels are authored in the original layout coordinates and mapped onto the field that fits the background:
        // positions scale towards the ceiling (P), sizes by SZ. Ice keeps a 1.25 aspect (9-sliced cube art).
        private static Vector2 P(float x, float y) => new Vector2(x * KX, Ceiling - (OldCeiling - y) * KY);
        private static IceSpec Ice(float x, float y, float w, bool thick = false, bool frame = false, bool rear = false)
            => new IceSpec { pos = P(x, y), size = new Vector2(w * SZ, w * SZ / 1.25f), thick = thick, onFrame = frame, rear = rear };
        private static IceSpec Top(float x, float w, bool thick = false, bool rear = false)
            => new IceSpec { pos = new Vector2(x * KX, Ceiling - 10f - w * SZ / 2.5f), size = new Vector2(w * SZ, w * SZ / 1.25f), thick = thick, rear = rear };
        private static IceSpec OnFrame(float x, float w, bool thick = false)
            => new IceSpec { pos = new Vector2(x * KX, 0f), size = new Vector2(w * SZ, w * SZ / 1.25f), thick = thick, onFrame = true };
        private static BumperSpec Bumper(float x, float y, float length, float thickness, float angle = 0f, float moveRange = 0f, float period = 7f, float phase = 0f)
            => new BumperSpec { pos = P(x, y), length = length * KX, thickness = thickness * SZ, angle = angle, moveRange = moveRange * KX, movePeriod = period, phase = phase };
        // Latches sit either side of the frozen door at the foot of the arch.
        private static LatchSpec Latch(bool left, int[] ice = null, int switchIndex = -1)
            => new LatchSpec { pos = new Vector2(left ? -250f : 250f, ArchFloor + 28f), flip = left, ice = ice ?? new int[0], switchIndex = switchIndex };

        // Toy order: never the same toy twice in a row.
        private static readonly ToyType[] ToyOrder =
        {
            ToyType.Penguin, ToyType.RaceCar, ToyType.Teddy, ToyType.Yoyo, ToyType.Rocket,
            ToyType.Drum, ToyType.Penguin, ToyType.Robot, ToyType.Teddy, ToyType.Rocket,
        };

        private static LevelData[] BuildLevels()
        {
            var levels = new LevelData[10];
            LevelData L(int n)
            {
                var d = CreateOrReplace<LevelData>($"{DataFolder}/Level{n}.asset");
                d.ice = new IceSpec[0]; d.bumpers = new BumperSpec[0]; d.walls = new WallSpec[0];
                d.switches = new SwitchSpec[0]; d.latches = new LatchSpec[0];
                d.frameMoves = false; d.hasDivider = false; d.timeLimit = 0f; d.medalTitle = "";
                d.catchMargin = 24f; d.launchSpread = 18f;
                d.toy = ToyOrder[n - 1];
                levels[n - 1] = d;
                return d;
            }

            // 1 Open the First Gate: three ordinary blocks, very wide paddle, slow and nearly vertical.
            var l = L(1); l.ballSpeed = 560f; l.paddleWidth = 420f; l.catchMargin = 44f; l.launchSpread = 4f;
            l.ice = new[] { Top(-195, 190), Top(0, 190), Top(195, 190) };
            l.introFocus = IntroFocus.Catch;

            // 2 Reach Both Sides: two blocks each side, empty middle; a latch per side.
            l = L(2); l.ballSpeed = 590f; l.paddleWidth = 380f; l.catchMargin = 34f; l.launchSpread = 3f;
            l.ice = new[] { Top(-400, 150), Top(-245, 150), Top(245, 150), Top(400, 150) };
            l.latches = new[] { Latch(true, new[] { 0, 1 }), Latch(false, new[] { 2, 3 }) };
            l.introFocus = IntroFocus.SideTargets;

            // 3 Melt the Thick Ice: three thick blocks, any order.
            l = L(3); l.ballSpeed = 610f; l.paddleWidth = 360f; l.catchMargin = 30f;
            l.ice = new[] { Top(-260, 170, true), Top(0, 170, true), Top(260, 170, true) };
            l.introFocus = IntroFocus.ThickIce;

            // 4 Bounce Around the Bumper: ordinary left, thick right, fixed bumper in the centre, wide corridors.
            l = L(4); l.ballSpeed = 620f; l.paddleWidth = 340f;
            l.ice = new[] { Top(-400, 150), Top(-250, 150), Top(250, 150, true), Top(400, 150, true) };
            l.bumpers = new[] { Bumper(0, 20, 440, 130) };
            l.introFocus = IntroFocus.FixedBumper;

            // 5 The Moving Bumper: 4 ordinary + 2 thick above, one bumper on a slow rail. Toy Rescue medal.
            l = L(5); l.ballSpeed = 630f; l.paddleWidth = 340f;
            l.ice = new[] { Top(-390, 140, true), Top(-240, 140), Top(-90, 140), Top(90, 140), Top(240, 140), Top(390, 140, true) };
            l.bumpers = new[] { Bumper(0, 60, 260, 110, 0, 230, 8f) };
            l.medalTitle = "Toy Rescue Medal!";
            l.introFocus = IntroFocus.MovingBumper;

            // 6 Moving ice: six blocks on a sliding frame.
            l = L(6); l.ballSpeed = 640f; l.paddleWidth = 330f;
            l.frameMoves = true; l.framePos = P(0, 340); l.frameRange = 90f * KX; l.framePeriod = 7f;
            l.ice = new[] { OnFrame(-310, 110), OnFrame(-195, 110), OnFrame(-80, 110, true), OnFrame(80, 110, true), OnFrame(195, 110), OnFrame(310, 110) };
            l.introFocus = IntroFocus.MovingIce;

            // 7 Two Doors: four ordinary in front, a divider, three thick behind.
            l = L(7); l.ballSpeed = 640f; l.paddleWidth = 330f;
            l.ice = new[] { Ice(-330, 150, 160), Ice(-110, 150, 160), Ice(110, 150, 160), Ice(330, 150, 160),
                            Top(-250, 150, true, true), Top(0, 150, true, true), Top(250, 150, true, true) };
            l.hasDivider = true; l.dividerY = P(0, 250).y;
            l.introFocus = IntroFocus.TwoLayers;

            // 8 Sloping Bumpers: two side pockets (ordinary + thick each), a stone bulkhead, two angled bumpers.
            l = L(8); l.ballSpeed = 645f; l.paddleWidth = 330f;
            l.walls = new[] { new WallSpec { pos = P(0, 330), size = new Vector2(300 * KX, 150 * SZ) } };
            l.ice = new[] { Top(-390, 130), Top(-250, 130, true), Top(250, 130, true), Top(390, 130) };
            // The outer ends stop ~95 short of the walls: the ball always has a way up the side into each corner pocket.
            l.bumpers = new[] { Bumper(-220, -90, 260, 82, -18), Bumper(220, 60, 260, 82, 18) };
            l.latches = new[] { Latch(true, new[] { 0, 1 }), Latch(false, new[] { 2, 3 }) };
            l.introFocus = IntroFocus.AngledBumpers;

            // 9 Switches: a switch each side under thick ice; ordinary blocks partly block the way.
            l = L(9); l.ballSpeed = 645f; l.paddleWidth = 330f;
            l.ice = new[] { Ice(-330, 330, 150, true), Ice(330, 330, 150, true), Ice(-330, 190, 120), Ice(330, 190, 120), Top(-110, 140), Top(110, 140) };
            l.switches = new[] { new SwitchSpec { pos = P(-330, 330), coverIce = 0 }, new SwitchSpec { pos = P(330, 330), coverIce = 1 } };
            l.latches = new[] { Latch(true, null, 0), Latch(false, null, 1) };
            l.introFocus = IntroFocus.Switches;

            // 10 Everything moves: moving ice frame + a moving bumper. Workshop Rescue Champion medal.
            l = L(10); l.ballSpeed = 650f; l.paddleWidth = 330f;
            l.frameMoves = true; l.framePos = P(0, 340); l.frameRange = 90f * KX; l.framePeriod = 8f;
            l.ice = new[] { OnFrame(-310, 110), OnFrame(-195, 110, true), OnFrame(-80, 110), OnFrame(80, 110), OnFrame(195, 110, true), OnFrame(310, 110) };
            l.bumpers = new[] { Bumper(0, 20, 220, 100, 0, 200, 9f, 0.25f) };
            l.medalTitle = "Workshop Rescue Champion!";
            l.introFocus = IntroFocus.Combined;

            foreach (LevelData d in levels) EditorUtility.SetDirty(d);
            AssetDatabase.SaveAssets();
            return levels;
        }

        private static StoryData BuildStory()
        {
            var story = CreateOrReplace<StoryData>(DataFolder + "/MeltTheIceStory.asset");
            var slides = new (string fg, string caption)[]
            {
                (Art + "Penguin.png", "Tappu winds up his toy penguin. Waddle, waddle! It walks into Iyer's ice palace."),
                (IceArt, "Oh no! The cooling machine freezes the toys behind an ice door."),
                (Reused + "Iyer.png", "Iyer brings his warming machine. It shoots a glowing lava ball!"),
                (BallArt, "Slide the paddle to bounce the lava ball into the ice. Let's melt it and rescue the toys!"),
            };
            story.slides = new StorySlide[slides.Length];
            for (int i = 0; i < slides.Length; i++)
            {
                story.slides[i] = new StorySlide
                {
                    backgroundSprite = S(BgArt),
                    foregroundSprite = S(slides[i].fg),
                    captionText = slides[i].caption,
                    displayDuration = 4f,
                    transitionIn = SlideTransitionType.FadeIn,
                    transitionOut = SlideTransitionType.FadeOut
                };
            }
            story.isSkippable = true;
            EditorUtility.SetDirty(story);
            return story;
        }
        #endregion

        #region Hierarchy
        private class Refs
        {
            public RectTransform playArea, hud, fieldLayer, dropletLayer, cueLayer, rescueLayer;
            public RectTransform paddle, ball, ballArt, ballTrail, toyHome, toyLanding, gate, hand;
            public Image toy, dotTemplate, edgeGlow, starTemplate, tileTemplate, portrait, ballGlow;
            public RectTransform starParent, tilesParent;
            public PaddleDragHandle dragHandle; public ProgressPanel progress;
            public CanvasGroup medalPanel; public RectTransform medal, medalRays, medalTitleRoot; public TextMeshProUGUI medalTitle;
            public Button backButton, hintButton; public TextMeshProUGUI timerText;
            public GameManager gameManager; public LevelManager levelManager; public SoundManager soundManager;
            public MeltMissionController mission; public IceField field; public BallController ballCtrl; public PaddleController paddleCtrl;
            public AssistController assist; public RescueSequence rescue; public HUDController hudController; public BallFx ballFx;
            public StoryController story;
        }

        private static void BuildCanvas(Transform canvas, Transform backButton, Refs r)
        {
            // The background art is drawn inside the PlayArea (so the arch, ledge and pool always line up with the game,
            // also when tablets scale the PlayArea); its extended edges cover the rest of any screen. BGPanel is a plain
            // fill behind it, in the pool-rim colour.
            RectTransform bgPanel = Stretch(Node("BGPanel", canvas));
            Image fill = Img("Background", bgPanel, null, Vector2.zero, Vector2.zero);
            Stretch(fill.rectTransform);
            fill.color = new Color32(0x49, 0xBD, 0xEA, 255);

            RectTransform levelMain = Stretch(Node("LevelMain", canvas));
            r.playArea = Node("PlayArea", levelMain, Vector2.zero, new Vector2(1080, 1920));
            Img("ArenaBackground", r.playArea, S(BgExtended), Vector2.zero, new Vector2(1880, 3120));

            BuildArena(r);
            r.fieldLayer = Stretch(Node("FieldLayer", r.playArea));
            r.dropletLayer = Stretch(Node("DropletLayer", r.playArea));
            BuildPaddleAndBall(r);
            BuildAssist(r);
            r.rescueLayer = Stretch(Node("RescueLayer", r.playArea));
            r.toyLanding = Node("ToyLanding", r.rescueLayer, new Vector2(0, -330), new Vector2(10, 10));
            r.starParent = Stretch(Node("StarBurst", r.playArea));
            r.starTemplate = Img("StarTemplate", r.starParent, S(NewUI + "Star.png"), Vector2.zero, new Vector2(64, 64));
            BuildProgressPanel(r);

            Image hand = Img("TutorialHand", r.playArea, S(NewUI + "TutorialHand.png"), Vector2.zero, new Vector2(150, 150));
            hand.rectTransform.pivot = new Vector2(0.38f, 0.97f);
            r.hand = hand.rectTransform;

            BuildHud(canvas, backButton, r);
            BuildMedalPanel(canvas, r);
        }

        private static void BuildArena(Refs r)
        {
            RectTransform arena = Node("Arena", r.playArea);

            // The toy stands on the arch floor (feet pivot), behind a frozen door that melts when the level is won.
            r.toyHome = Node("ToyHome", arena, new Vector2(0, ArchFloor + 2f), new Vector2(10, 10));
            r.toy = Img("Toy", r.toyHome, S(Art + "Penguin.png"), Vector2.zero, new Vector2(210, 210));
            r.toy.rectTransform.pivot = new Vector2(0.5f, 0f);
            Sprite iceSprite = S(IceArt);
            Image door = Sliced("IceDoor", arena, iceSprite, new Vector2(0, ArchFloor + 72f), new Vector2(380, 144), iceSprite != null ? iceSprite.rect.height / 144f : 1f);
            door.color = new Color(1f, 1f, 1f, 0.82f);
            r.gate = door.rectTransform;
        }

        private static void BuildPaddleAndBall(Refs r)
        {
            // Drag anywhere below the ice to move the paddle.
            Image drag = Img("DragArea", r.playArea, null, new Vector2(0, (Ceiling - 960f) * 0.5f), new Vector2(1080, Ceiling + 960f), raycast: true);
            drag.color = new Color(1f, 1f, 1f, 0f);
            r.dragHandle = drag.gameObject.AddComponent<PaddleDragHandle>();

            Sprite paddleSprite = S(PaddleArt);
            Image paddle = Sliced("Paddle", r.playArea, paddleSprite, new Vector2(0, PaddleY), new Vector2(380, PaddleH),
                paddleSprite != null ? paddleSprite.rect.height / PaddleH : 1f);
            r.paddle = paddle.rectTransform;

            // Lava ball: embers behind it, a pulsing glow, then the (rolling) ball art.
            r.ballTrail = Stretch(Node("BallTrail", r.playArea));
            r.ball = Node("Ball", r.playArea, new Vector2(0, PaddleY + PaddleH * 0.5f + BallR), new Vector2(BallR * 2f, BallR * 2f));
            r.ballGlow = Img("Glow", r.ball, S(Gen + "glow.png"), Vector2.zero, new Vector2(BallR * 5f, BallR * 5f));
            r.ballArt = Img("Art", r.ball, S(BallArt), Vector2.zero, new Vector2(BallR * 2f, BallR * 2f)).rectTransform;
        }

        private static void BuildAssist(Refs r)
        {
            r.cueLayer = Stretch(Node("CueLayer", r.playArea));
            r.edgeGlow = Img("EdgeGlow", r.cueLayer, S(Gen + "glow.png"), Vector2.zero, new Vector2(140, 140));
            r.dotTemplate = Img("DotTemplate", r.cueLayer, S(Gen + "dot.png"), Vector2.zero, new Vector2(22, 22));
        }

        private static void BuildProgressPanel(Refs r)
        {
            Image panel = Sliced("ProgressPanel", r.playArea, S(PanelFrame), new Vector2(0, 835), new Vector2(400, 140), 2f);
            panel.color = new Color(1f, 1f, 1f, 0.95f);
            var row = panel.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.padding = new RectOffset(18, 26, 12, 12);
            row.spacing = 18;
            row.childAlignment = TextAnchor.MiddleCenter;
            row.childControlWidth = row.childControlHeight = false;
            row.childForceExpandWidth = row.childForceExpandHeight = false;
            var fit = panel.gameObject.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;

            Image portraitBg = Img("PortraitBG", panel.rectTransform, S(NewUI + "Circle.png"), Vector2.zero, new Vector2(116, 116));
            portraitBg.color = new Color32(0xD6, 0xEE, 0xFC, 255);
            r.portrait = Img("Portrait", portraitBg.rectTransform, S(Art + "Penguin.png"), Vector2.zero, new Vector2(96, 96));

            r.tilesParent = Node("Tiles", panel.rectTransform, Vector2.zero, new Vector2(300, 80));
            var tiles = r.tilesParent.gameObject.AddComponent<HorizontalLayoutGroup>();
            tiles.spacing = 6;
            tiles.childAlignment = TextAnchor.MiddleCenter;
            tiles.childControlWidth = tiles.childControlHeight = false;
            tiles.childForceExpandWidth = tiles.childForceExpandHeight = false;
            var tilesFit = r.tilesParent.gameObject.AddComponent<ContentSizeFitter>();
            tilesFit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            r.tileTemplate = Img("TileTemplate", r.tilesParent, S(IceArt), Vector2.zero, new Vector2(70, 56));
            r.progress = panel.gameObject.AddComponent<ProgressPanel>();
        }

        private const float IconSize = 115f;

        private static void BuildHud(Transform canvas, Transform backButton, Refs r)
        {
            r.hud = Stretch(Node("HUD", canvas));
            r.hud.gameObject.AddComponent<SafeAreaFitter>();

            backButton.SetParent(r.hud, false);
            backButton.name = "PlayschoolBackButton";
            var backImg = backButton.GetComponent<Image>();
            backImg.sprite = S(NewUI + "BackButton.png");
            backImg.preserveAspect = true;
            var backRt = (RectTransform)backButton;
            Corner(backRt, new Vector2(0f, 1f), new Vector2(40f, -30f));
            backRt.sizeDelta = Fit(backImg.sprite, new Vector2(IconSize, IconSize));
            r.backButton = backButton.GetComponent<Button>();

            // Hint (top-right, where the reference shots put pause): replays the instruction + aim cue.
            Image hint = Img("HintButton", r.hud, S(NewUI + "HintButtonIcon.png"), Vector2.zero, new Vector2(IconSize, IconSize), raycast: true);
            Corner(hint.rectTransform, new Vector2(1f, 1f), new Vector2(-40f, -30f));
            r.hintButton = hint.gameObject.AddComponent<Button>();

            // Timer pill (hidden unless a level has a time limit), under the hint button.
            Image pill = Sliced("TimerPanel", r.hud, S(PillWide), Vector2.zero, new Vector2(250, 96), 230f / 96f);
            Corner(pill.rectTransform, new Vector2(1f, 1f), new Vector2(-40f, -160f));
            Image watch = Img("Stopwatch", pill.rectTransform, S(NewUI + "timerbutton.png"), new Vector2(-70, 0), new Vector2(70, 70));
            r.timerText = Txt("Text", pill.rectTransform, "00:59", new Vector2(30, 2), new Vector2(140, 80), 48, Ink);
            pill.gameObject.SetActive(false);
        }

        private static void BuildMedalPanel(Transform canvas, Refs r)
        {
            RectTransform panel = Stretch(Node("MedalPanel", canvas));
            r.medalPanel = panel.gameObject.AddComponent<CanvasGroup>();
            Image dim = Img("Dim", panel, null, Vector2.zero, Vector2.zero, raycast: true);
            Stretch(dim.rectTransform);
            dim.color = new Color(0f, 0f, 0f, 0.7f);
            Image rays = Img("Rays", panel, S(ShinePath), new Vector2(0, 80), new Vector2(900, 900));
            rays.color = new Color(1f, 0.92f, 0.5f, 0.85f);
            r.medalRays = rays.rectTransform;
            r.medal = Img("Medal", panel, S(Reused + "medal.png"), new Vector2(0, 80), new Vector2(360, 480)).rectTransform;
            Image ribbon = Sliced("TitleRibbon", panel, S(PillWide), new Vector2(0, -330), new Vector2(940, 150), 230f / 150f);
            r.medalTitleRoot = ribbon.rectTransform;
            r.medalTitle = Txt("Title", ribbon.rectTransform, "Toy Rescue Medal!", new Vector2(0, 4), new Vector2(860, 120), 64, Ink);
            r.medalTitle.enableAutoSizing = true;
            r.medalTitle.fontSizeMin = 36; r.medalTitle.fontSizeMax = 64;
        }
        #endregion

        #region Scripts + wiring
        private static void BuildScripts(Refs r)
        {
            Transform scripts = new GameObject("Scripts").transform;
            T Add<T>(string name) where T : Component
            {
                var go = new GameObject(name);
                go.transform.SetParent(scripts, false);
                return go.AddComponent<T>();
            }
            r.gameManager = Add<GameManager>("GameManager");
            r.levelManager = Add<LevelManager>("LevelManager");
            r.mission = Add<MeltMissionController>("MeltMissionController");
            r.field = Add<IceField>("IceField");
            r.ballCtrl = Add<BallController>("BallController");
            r.paddleCtrl = Add<PaddleController>("PaddleController");
            r.assist = Add<AssistController>("AssistController");
            r.rescue = Add<RescueSequence>("RescueSequence");
            r.hudController = Add<HUDController>("HUDController");
            r.soundManager = Add<SoundManager>("SoundManager");

            AudioSource bgm = new GameObject("BGMSource").AddComponent<AudioSource>();
            bgm.transform.SetParent(r.soundManager.transform, false);
            bgm.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(Sounds + "BGM.mp3");
            bgm.loop = true; bgm.playOnAwake = false; bgm.volume = 0.35f;
            AudioSource sfx = new GameObject("SFXSource").AddComponent<AudioSource>();
            sfx.transform.SetParent(r.soundManager.transform, false);
            sfx.playOnAwake = false;
            Bind(r.soundManager, ("bgmSource", bgm), ("sfxSource", sfx));

            // Temporary clips; final names are listed in AudioXL/Melt the Ice - Audio Script.md.
            var sfxList = new (SoundManager.SfxType type, string clip, float volume)[]
            {
                (SoundManager.SfxType.Click, "Click.mp3", 1f),
                (SoundManager.SfxType.PaddleBounce, "Click.mp3", 0.55f),
                (SoundManager.SfxType.WallTap, "Click.mp3", 0.2f),
                (SoundManager.SfxType.BumperKnock, "Incorrect.mp3", 0.35f),
                (SoundManager.SfxType.IceHit, "sfx_ice_sizzle.wav", 0.8f),
                (SoundManager.SfxType.IceMelt, "sfx_ice_melt.wav", 0.9f),
                (SoundManager.SfxType.Latch, "Click.mp3", 1f),
                (SoundManager.SfxType.Switch, "Correct.mp3", 0.8f),
                (SoundManager.SfxType.Miss, "Incorrect.mp3", 0.5f),
                (SoundManager.SfxType.Launch, "Click.mp3", 0.4f),
                (SoundManager.SfxType.Gate, "Siren.mp3", 0.3f),
                (SoundManager.SfxType.Cheer, "Correct.mp3", 1f),
            };
            var so = new SerializedObject(r.soundManager);
            var arr = so.FindProperty("sfxData");
            arr.arraySize = sfxList.Length;
            for (int i = 0; i < sfxList.Length; i++)
            {
                var e = arr.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("type").enumValueIndex = (int)sfxList[i].type;
                e.FindPropertyRelative("clip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(Sounds + sfxList[i].clip);
                e.FindPropertyRelative("volume").floatValue = sfxList[i].volume;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetupStory(StoryData story, Refs r)
        {
            GameObject root = FindRoot("StoryCanvas_Root");
            if (root == null) return;
            r.story = root.GetComponent<StoryController>();
            Bind(r.story, ("storyData", story));
            root.GetComponent<Canvas>().sortingOrder = 10;
            CanvasScaler scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0f;
            foreach (TextMeshProUGUI t in root.GetComponentsInChildren<TextMeshProUGUI>(true)) t.font = font;

            // Portrait layout: picture in the middle, caption card near the bottom, dots under it.
            Transform fg = FindDeep(root.transform, "Image_Foreground");
            if (fg != null)
            {
                var rt = (RectTransform)fg;
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(0, 160);
                rt.sizeDelta = new Vector2(760, 900);
            }
            Transform cap = FindDeep(root.transform, "Caption_BG");
            if (cap != null)
            {
                var rt = (RectTransform)cap;
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0f);
                rt.anchoredPosition = new Vector2(0, 170);
                rt.sizeDelta = new Vector2(980, 300);
            }
            Transform dots = FindDeep(root.transform, "Panel_SlideDots");
            if (dots != null)
            {
                var rt = (RectTransform)dots;
                rt.anchorMin = new Vector2(0.2f, 0.02f); rt.anchorMax = new Vector2(0.8f, 0.06f);
                rt.offsetMin = rt.offsetMax = Vector2.zero;
            }

            Transform skip = FindDeep(root.transform, "Button_Skip");
            if (skip != null)
            {
                var skipImg = skip.GetComponent<Image>();
                skipImg.sprite = S(NewUI + "skip1.png");
                skipImg.type = Image.Type.Simple;
                skipImg.color = Color.white;
                skipImg.preserveAspect = true;
                var rt = (RectTransform)skip;
                Corner(rt, new Vector2(1f, 1f), new Vector2(-40f, -40f));
                rt.sizeDelta = Fit(skipImg.sprite, new Vector2(110, 110));
                foreach (TextMeshProUGUI t in skip.GetComponentsInChildren<TextMeshProUGUI>(true)) t.gameObject.SetActive(false);
                if (skip.GetComponent<SafeAreaFitter>() == null)
                {
                    var f = skip.gameObject.AddComponent<SafeAreaFitter>();
                    var so = new SerializedObject(f);
                    so.FindProperty("mode").enumValueIndex = (int)SafeAreaFitter.Mode.PushIn;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }
            foreach (Image img in root.GetComponentsInChildren<Image>(true))
            {
                if (img.type != Image.Type.Simple || img.transform == skip) continue;
                var rt = img.rectTransform;
                bool fullScreen = rt.anchorMin == Vector2.zero && rt.anchorMax == Vector2.one;
                if (img.name.Contains("Background") && fullScreen) Envelope(img);
                else if (img.sprite != null || img.name == "Image_Foreground") img.preserveAspect = true;
            }
            root.SetActive(false); // LevelManager turns it on for a first launch
        }

        private static void WireAll(Refs r, LevelData[] levels, GameObject mainCanvas)
        {
            Bind(r.gameManager, ("levelManager", r.levelManager), ("soundManager", r.soundManager), ("missionController", r.mission));
            Bind(r.levelManager, ("playSchoolBackButton", r.backButton), ("storyController", r.story), ("timerText", r.timerText),
                ("winLosePanelFallbackPrefab", AssetDatabase.LoadAssetAtPath<GameObject>(WinLosePrefab)));
            BindArray(r.levelManager, "levels", levels);

            Bind(r.mission, ("field", r.field), ("ball", r.ballCtrl), ("paddle", r.paddleCtrl), ("assist", r.assist),
                ("rescue", r.rescue), ("progress", r.progress));

            Bind(r.field, ("playArea", r.playArea), ("fieldLayer", r.fieldLayer), ("dropletLayer", r.dropletLayer),
                ("iceSprite", S(IceArt)), ("thickSprite", S(ThickArt)), ("halfSprite", S(HalfArt)),
                ("bumperSprite", S(BumperArt)), ("angledBumperSprite", S(AngledArt)), ("wallSprite", S(BumperArt)), ("railSprite", S(Gen + "rail.png")),
                ("switchOffSprite", S(Gen + "switch_off.png")), ("switchOnSprite", S(Gen + "switch_on.png")),
                ("latchSprite", S(Gen + "latch.png")), ("dropletSprite", S(Gen + "droplet.png")), ("glowSprite", S(Gen + "glow.png")));
            SetFloat(r.field, "fieldHalfWidth", FieldHalf);
            SetFloat(r.field, "dropletFloorY", -815f);

            Bind(r.ballCtrl, ("playArea", r.playArea), ("ball", r.ball), ("paddle", r.paddleCtrl), ("field", r.field));
            SetFloat(r.ballCtrl, "radius", BallR);
            SetFloat(r.ballCtrl, "ceilingY", Ceiling);
            SetFloat(r.ballCtrl, "missY", MissY);

            Bind(r.paddleCtrl, ("playArea", r.playArea), ("paddle", r.paddle));
            SetFloat(r.paddleCtrl, "fieldHalfWidth", FieldHalf);
            SetFloat(r.paddleCtrl, "paddleHeight", PaddleH);
            Bind(r.dragHandle, ("paddle", r.paddleCtrl));

            Bind(r.assist, ("playArea", r.playArea), ("ball", r.ballCtrl), ("paddle", r.paddleCtrl), ("field", r.field), ("hand", r.hand),
                ("cueLayer", r.cueLayer), ("dotTemplate", r.dotTemplate), ("edgeGlow", r.edgeGlow));

            r.ballFx = r.ball.gameObject.AddComponent<BallFx>();
            Bind(r.ballFx, ("ball", r.ballCtrl), ("art", r.ballArt), ("glow", r.ballGlow), ("trailLayer", r.ballTrail), ("emberSprite", S(Gen + "glow.png")));

            Bind(r.rescue, ("toy", r.toy), ("toyHome", r.toyHome), ("toyLanding", r.toyLanding), ("gate", r.gate), ("lockIcon", null),
                ("penguinHappySprite", null), ("starParent", r.starParent), ("starTemplate", r.starTemplate),
                ("medalPanel", r.medalPanel), ("medal", r.medal), ("medalRays", r.medalRays), ("medalTitleRoot", r.medalTitleRoot), ("medalTitle", r.medalTitle));
            // Indexed by ToyType. Car, drum and robot are still temporary (no art in the new style yet).
            BindArray(r.rescue, "toySprites", S(Art + "Penguin.png"), S(Reused + "toy_car.png"), S(Art + "Teddy.png"),
                S(Reused + "toy_drum.png"), S(Reused + "toy_robot.png"), S(Art + "Rocket.png"), S(Art + "Yoyo.png"));

            Bind(r.progress, ("toyPortrait", r.portrait), ("tilesParent", r.tilesParent), ("tileTemplate", r.tileTemplate),
                ("iceSprite", S(IceArt)), ("thickSprite", S(ThickArt)), ("halfSprite", S(HalfArt)),
                ("emptySprite", S(Gen + "tile_empty.png")), ("switchOffSprite", S(Gen + "switch_off.png")), ("switchOnSprite", S(Gen + "switch_on.png")));

            Bind(r.hudController, ("hintButton", r.hintButton), ("missionController", r.mission));

            TabSwitcher tab = mainCanvas.GetComponent<TabSwitcher>() ?? mainCanvas.AddComponent<TabSwitcher>();
            Bind(tab, ("canvasRect", (RectTransform)mainCanvas.transform));
            BindArray(tab, "scaleTargets", r.playArea);
            var tso = new SerializedObject(tab);
            tso.FindProperty("designSize").vector2Value = new Vector2(1080f, 1920f);
            tso.ApplyModifiedPropertiesWithoutUndo();

            foreach (TextMeshProUGUI t in mainCanvas.GetComponentsInChildren<TextMeshProUGUI>(true)) t.font = font;

            // Start states
            r.hand.gameObject.SetActive(false);
            r.medalPanel.gameObject.SetActive(false);
            r.edgeGlow.gameObject.SetActive(false);
            r.dotTemplate.gameObject.SetActive(false);
            r.starTemplate.gameObject.SetActive(false);
            r.tileTemplate.gameObject.SetActive(false);
        }

        private static void ArrangeRoots()
        {
            string[] order = { "Others", "MainCanvas", "StoryCanvas_Root", "Scripts" };
            for (int i = 0; i < order.Length; i++)
            {
                GameObject go = FindRoot(order[i]);
                if (go != null) go.transform.SetSiblingIndex(i);
            }
        }

        private static GameObject FindRoot(string name)
        {
            foreach (GameObject go in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
                if (go.name == name) return go;
            return null;
        }
        #endregion

        #region Aspect audit
        [MenuItem("Tools/Melt The Ice/Audit Image Aspects")]
        public static void AuditMenu() => Debug.Log(AuditAspects());

        public static string AuditAspects()
        {
            var sb = new StringBuilder("[Aspect audit] ");
            int bad = 0, checkedCount = 0;
            foreach (string rootName in new[] { "MainCanvas", "StoryCanvas_Root" })
            {
                GameObject root = FindRoot(rootName);
                if (root == null) continue;
                foreach (Image img in root.GetComponentsInChildren<Image>(true))
                {
                    if (img.sprite == null || img.type == Image.Type.Sliced || img.type == Image.Type.Tiled) continue;
                    if (img.GetComponent<AspectRatioFitter>() != null) continue;
                    checkedCount++;
                    Vector2 size = img.rectTransform.rect.size;
                    if (size.x <= 0 || size.y <= 0) continue;
                    float spriteAspect = img.sprite.rect.width / img.sprite.rect.height;
                    float rectAspect = size.x / size.y;
                    float diff = Mathf.Abs(rectAspect - spriteAspect) / spriteAspect;
                    if (diff > 0.02f)
                    {
                        string shown = img.preserveAspect ? " (drawn correctly: preserveAspect)" : " STRETCHED";
                        sb.Append($"\n  {Path(img.transform)} rect {rectAspect:0.00} vs sprite {spriteAspect:0.00}{shown}");
                        if (!img.preserveAspect) bad++;
                    }
                }
            }
            sb.Insert(0, bad == 0 ? $"OK - {checkedCount} images, none stretched." : $"{bad} stretched image(s).");
            return sb.ToString();
        }

        private static string Path(Transform t) => t.parent == null ? t.name : Path(t.parent) + "/" + t.name;
        #endregion

        #region Helpers
        private static RectTransform Node(string name, Transform parent, Vector2? pos = null, Vector2? size = null)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI");
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos ?? Vector2.zero;
            rt.sizeDelta = size ?? new Vector2(100, 100);
            return rt;
        }

        private static RectTransform Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        private static void Corner(RectTransform rt, Vector2 anchor, Vector2 pos)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
            rt.anchoredPosition = pos;
        }

        private static Image Img(string name, Transform parent, Sprite sprite, Vector2 pos, Vector2 box, bool raycast = false)
        {
            RectTransform rt = Node(name, parent, pos, sprite != null ? Fit(sprite, box) : box);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = sprite != null;
            img.raycastTarget = raycast;
            return img;
        }

        private static Image Sliced(string name, Transform parent, Sprite sprite, Vector2 pos, Vector2 size, float pixelsPerUnitMultiplier)
        {
            RectTransform rt = Node(name, parent, pos, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = pixelsPerUnitMultiplier;
            img.raycastTarget = false;
            return img;
        }

        private static void Envelope(Image img)
        {
            img.preserveAspect = false;
            var fitter = img.GetComponent<AspectRatioFitter>() ?? img.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = img.sprite != null ? img.sprite.rect.width / img.sprite.rect.height : 9f / 16f;
        }

        private static TextMeshProUGUI Txt(string name, Transform parent, string text, Vector2 pos, Vector2 size, float fontSize, Color colour)
        {
            RectTransform rt = Node(name, parent, pos, size);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.font = font;
            t.text = text;
            t.fontSize = fontSize;
            t.color = colour;
            t.alignment = TextAlignmentOptions.Center;
            t.raycastTarget = false;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            return t;
        }

        private static Transform FindDeep(Transform root, string name)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t;
            return null;
        }

        private static void Bind(Object target, params (string name, Object value)[] fields)
        {
            var so = new SerializedObject(target);
            foreach (var (name, value) in fields)
            {
                var p = so.FindProperty(name);
                if (p == null) { Debug.LogError($"{target.GetType().Name}: no field '{name}'"); continue; }
                p.objectReferenceValue = value;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BindArray(Object target, string name, params Object[] values)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(name);
            if (p == null) { Debug.LogError($"{target.GetType().Name}: no array '{name}'"); return; }
            p.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetFloat(Object target, string name, float value)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(name);
            if (p == null) { Debug.LogError($"{target.GetType().Name}: no float '{name}'"); return; }
            p.floatValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        #endregion
    }
}
#endif
