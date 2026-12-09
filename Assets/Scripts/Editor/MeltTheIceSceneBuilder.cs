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
        private const string BgArt = Art + "Melt the Ice BG v2.png";
        private const string IceArt = Art + "Ice cube v1.png", ThickArt = Art + "Ice cube v2.png", HalfArt = Art + "Ice cube v3.png";
        private const string BallArt = Art + "Lava ball.png", PaddleArt = Art + "Paddle.png";
        private const string BumperArt = Art + "Bumper.png", AngledArt = Art + "Angeled bumper.png";
        private const string BgExtended = Gen + "bg_extended.png"; // the BG with its edges extended (Docs/Tools/make_new_style_extras.py)

        // Design space (portrait), lined up with the background art: the arch floor is at y 200, the ledge under it at
        // y 180 (the ceiling), the ice pillars at the bottom stand at x +-440 and the pool starts at y -740.
        // ArenaLift: the background (arch, locked toy, ledge) sits this much above the art's own centre, so the play
        // area below the ledge is taller and holds more rows of ice. Limited by the HUD row above the arch.
        private const float ArenaLift = 180f;
        private const float FieldHalf = 440f, BaseCeiling = 180f, Ceiling = BaseCeiling + ArenaLift, ArchFloor = 200f + ArenaLift, PaddleY = -610f, PaddleH = 70f, BallR = 30f;
        // The levels were first laid out for a taller field (ceiling 410, paddle top -525, walls +-480); L() maps them.
        // Paddle / miss line as placed in the game (PaddleY above is only the level-layout reference); PlayAreaBottomFit
        // moves these and the pool further down on tall screens.
        private const float PaddlePlayY = -650f, MissPlayY = -790f, DropletFloorY = -815f, PoolY = -992.5f;
        private const float OldCeiling = 410f, KX = FieldHalf / 480f, KY = (BaseCeiling - (PaddleY + PaddleH * 0.5f)) / (410f + 525f), SZ = 0.85f;

        private static readonly Dictionary<string, Vector4> SliceBorders = new Dictionary<string, Vector4>
        {
            { PillWide, new Vector4(115, 115, 115, 115) },
            { PanelFrame, new Vector4(70, 70, 70, 70) },
            { Gen + "tile_empty.png", new Vector4(30, 30, 30, 30) },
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
            StoryData outro = BuildOutro();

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
            SetupStory(story, outro, refs);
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
            => new IceSpec { pos = new Vector2(x * KX, Ceiling - IceGap - w * SZ / 2.5f), size = new Vector2(w * SZ, w * SZ / 1.25f), thick = thick, rear = rear };
        private static IceSpec OnFrame(float x, float w, bool thick = false)
            => new IceSpec { pos = new Vector2(x * KX, 0f), size = new Vector2(w * SZ, w * SZ / 1.25f), thick = thick, onFrame = true };
        private static BumperSpec Bumper(float x, float y, float length, float thickness, float angle = 0f, float moveRange = 0f, float period = 7f, float phase = 0f)
            => new BumperSpec { pos = P(x, y), length = length * KX, thickness = thickness * SZ, angle = angle, moveRange = moveRange * KX, movePeriod = period, phase = phase };
        // Direct PlayArea units (levels 3-10): a block w wide and 0.8w tall centred at (x, y).
        private static IceSpec Blk(float x, float y, float w, bool thick = false, bool rear = false)
            => new IceSpec { pos = new Vector2(x, y), size = new Vector2(w, w * 0.8f), thick = thick, rear = rear };
        // A block on the moving frame, at (x, y) from the frame centre.
        private static IceSpec Frm(float x, float y, float w, bool thick = false)
            => new IceSpec { pos = new Vector2(x, y), size = new Vector2(w, w * 0.8f), thick = thick, onFrame = true };
        // Side walls follow the ice walls drawn in Melt the Ice BG v2 (traced from the art, 2 units inside the drawn edge):
        // open to the screen edge low down, curving in under the ledge. (PlayArea y, half-width) pairs, joined linearly.
        private const float ScreenHalf = 540f, WallLow = 536f;
        private static readonly Vector2[] WallProfile =
        {
            new Vector2(-3000f, WallLow), new Vector2(150f, WallLow), new Vector2(170f, 529f), new Vector2(185f, 513f), new Vector2(200f, 507f),
            new Vector2(260f, 499f), new Vector2(290f, 489f), new Vector2(305f, 477f), new Vector2(320f, 456f), new Vector2(335f, 418f), new Vector2(500f, 418f),
        };

        private static AnimationCurve WallCurve()
        {
            var keys = new Keyframe[WallProfile.Length];
            for (int i = 0; i < keys.Length; i++)
            {
                float inT = i > 0 ? (WallProfile[i].y - WallProfile[i - 1].y) / (WallProfile[i].x - WallProfile[i - 1].x) : 0f;
                float outT = i < keys.Length - 1 ? (WallProfile[i + 1].y - WallProfile[i].y) / (WallProfile[i + 1].x - WallProfile[i].x) : 0f;
                keys[i] = new Keyframe(WallProfile[i].x, WallProfile[i].y, inT, outT);
            }
            return new AnimationCurve(keys);
        }

        // Gap between the ledge (locked-toy area) and the top row of ice. Less than the ball's 60 so it can't get stuck there.
        private const float IceGap = 36f;
        // Row centres: row 1 hangs IceGap under the ledge; row 2 sits 14 below a row-1 block of width w1.
        private static float Row1(float w) => Ceiling - IceGap - w * 0.4f;
        private static float Row2(float w1, float w2) => Row1(w1) - w1 * 0.4f - 14f - w2 * 0.4f;
        private static float Row3(float w1, float w2, float w3) => Row2(w1, w2) - w2 * 0.4f - 14f - w3 * 0.4f;
        private static BumperSpec Bmp(float x, float y, float length, float thickness, float angle = 0f, float moveRange = 0f, float period = 7f, float phase = 0f)
            => new BumperSpec { pos = new Vector2(x, y), length = length, thickness = thickness, angle = angle, moveRange = moveRange, movePeriod = period, phase = phase };

        // Latches sit either side of the frozen door at the foot of the arch.
        private static LatchSpec Latch(bool left, int[] ice = null, int switchIndex = -1)
            => new LatchSpec { pos = new Vector2(left ? -250f : 250f, ArchFloor + 28f), flip = left, ice = ice ?? new int[0], switchIndex = switchIndex };

        // Toy order (only the four Melt the ice toys): never the same toy twice in a row.
        private static readonly ToyType[] ToyOrder =
        {
            ToyType.Penguin, ToyType.Teddy, ToyType.Yoyo, ToyType.Rocket, ToyType.Penguin,
            ToyType.Teddy, ToyType.Rocket, ToyType.Yoyo, ToyType.Teddy, ToyType.Penguin,
        };

        private static LevelData[] BuildLevels()
        {
            var levels = new LevelData[10];
            LevelData L(int n)
            {
                var d = CreateOrReplace<LevelData>($"{DataFolder}/Level{n}.asset");
                d.ice = new IceSpec[0]; d.bumpers = new BumperSpec[0]; d.walls = new WallSpec[0];
                d.switches = new SwitchSpec[0]; d.latches = new LatchSpec[0];
                d.frameMoves = false; d.frameRailDrop = 82f; d.hasDivider = false; d.timeLimit = 0f; d.medalTitle = "";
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

            // Levels 3-10: bigger ice in two or three rows (direct PlayArea units: Blk / Bmp / Row*). Gaps in the lower rows let
            // the ball slip behind and rattle between the rows and the ledge, melting several blocks in one go.

            // 3 Melt the Thick Ice: three big thick blocks under the ledge, two ordinary ones below, three more under those.
            l = L(3); l.ballSpeed = 610f; l.paddleWidth = 360f; l.catchMargin = 30f;
            l.ice = new[] { Blk(-300, Row1(190), 190, true), Blk(0, Row1(190), 190, true), Blk(300, Row1(190), 190, true),
                            Blk(-150, Row2(190, 160), 160), Blk(150, Row2(190, 160), 160),
                            Blk(-300, Row3(190, 160, 140), 140), Blk(0, Row3(190, 160, 140), 140), Blk(300, Row3(190, 160, 140), 140) };
            l.introFocus = IntroFocus.ThickIce;

            // 4 Bounce Around the Bumper: four on top (thick on the right), two, then two at the sides; a stone bumper below.
            l = L(4); l.ballSpeed = 620f; l.paddleWidth = 340f;
            l.ice = new[] { Blk(-330, Row1(170), 170), Blk(-110, Row1(170), 170), Blk(110, Row1(170), 170, true), Blk(330, Row1(170), 170, true),
                            Blk(-220, Row2(170, 150), 150), Blk(220, Row2(170, 150), 150),
                            Blk(-340, Row3(170, 150, 140), 140), Blk(340, Row3(170, 150, 140), 140) };
            l.bumpers = new[] { Bmp(0, -220, 300, 90) };
            l.introFocus = IntroFocus.FixedBumper;

            // 5 The Moving Bumper: a full top row (thick ends), three below, two below those; one bumper on a rail. Toy Rescue medal.
            l = L(5); l.ballSpeed = 630f; l.paddleWidth = 340f;
            l.ice = new[] { Blk(-340, Row1(160), 160, true), Blk(-170, Row1(160), 160), Blk(0, Row1(160), 160), Blk(170, Row1(160), 160), Blk(340, Row1(160), 160, true),
                            Blk(-255, Row2(160, 150), 150), Blk(0, Row2(160, 150), 150), Blk(255, Row2(160, 150), 150),
                            Blk(-170, Row3(160, 150, 140), 140), Blk(170, Row3(160, 150, 140), 140) };
            l.bumpers = new[] { Bmp(0, -240, 240, 90, 0, 220, 8f) };
            l.medalTitle = "Toy Rescue Medal!";
            l.introFocus = IntroFocus.MovingBumper;

            // 6 Moving ice: three rows on a sliding frame (thick in the middle of the top row).
            l = L(6); l.ballSpeed = 640f; l.paddleWidth = 330f;
            l.frameMoves = true; l.framePos = new Vector2(0f, Ceiling - 176f); l.frameRange = 70f; l.framePeriod = 7f; l.frameRailDrop = 270f;
            l.ice = new[] { Frm(-270, 72, 150), Frm(-90, 72, 150, true), Frm(90, 72, 150, true), Frm(270, 72, 150),
                            Frm(-180, -66, 140), Frm(180, -66, 140),
                            Frm(-270, -196, 130), Frm(0, -196, 130), Frm(270, -196, 130) };
            l.introFocus = IntroFocus.MovingIce;

            // 7 Two Doors: three rows in front, a divider, three big thick blocks behind it.
            l = L(7); l.ballSpeed = 640f; l.paddleWidth = 330f;
            float div = Row1(180) - 72f - 22f;
            l.ice = new[] { Blk(-330, div - 89f, 150), Blk(-110, div - 89f, 150), Blk(110, div - 89f, 150), Blk(330, div - 89f, 150),
                            Blk(-220, div - 219f, 140), Blk(220, div - 219f, 140),
                            Blk(-330, div - 344f, 140), Blk(0, div - 344f, 140), Blk(330, div - 344f, 140),
                            Blk(-290, Row1(180), 180, true, true), Blk(0, Row1(180), 180, true, true), Blk(290, Row1(180), 180, true, true) };
            l.hasDivider = true; l.dividerY = div;
            l.introFocus = IntroFocus.TwoLayers;

            // 8 Sloping Bumpers: a pocket of ice each side of a stone bulkhead (two on top, one below), two angled bumpers low down.
            l = L(8); l.ballSpeed = 645f; l.paddleWidth = 330f;
            l.walls = new[] { new WallSpec { pos = new Vector2(0f, Ceiling - 96f), size = new Vector2(220f, 110f) } };
            l.ice = new[] { Blk(-365, Row1(140), 140), Blk(-220, Row1(140), 140, true), Blk(220, Row1(140), 140, true), Blk(365, Row1(140), 140),
                            Blk(-290, Row2(140, 150), 150), Blk(290, Row2(140, 150), 150) };
            // Low and far apart with a wide gap in the middle; the outer ends stop ~125 short of the walls so the ball
            // always has a way up the side into each pocket.
            l.bumpers = new[] { Bmp(-229, -353, 192, 61, -18), Bmp(229, -256, 192, 61, 18) };
            l.latches = new[] { Latch(true, new[] { 0, 1, 4 }), Latch(false, new[] { 2, 3, 5 }) };
            l.introFocus = IntroFocus.AngledBumpers;

            // 9 Switches: a switch each side under thick ice, ordinary blocks around and below them.
            l = L(9); l.ballSpeed = 645f; l.paddleWidth = 330f;
            l.ice = new[] { Blk(-310, Row1(165), 165, true), Blk(310, Row1(165), 165, true),
                            Blk(-310, Row2(165, 150), 150), Blk(310, Row2(165, 150), 150),
                            Blk(-100, Row1(165), 150), Blk(100, Row1(165), 150), Blk(0, Row2(165, 150), 150),
                            Blk(-200, Row3(165, 150, 140), 140), Blk(200, Row3(165, 150, 140), 140) };
            l.switches = new[] { new SwitchSpec { pos = new Vector2(-310f, Row1(165)), coverIce = 0 }, new SwitchSpec { pos = new Vector2(310f, Row1(165)), coverIce = 1 } };
            l.latches = new[] { Latch(true, null, 0), Latch(false, null, 1) };
            l.introFocus = IntroFocus.Switches;

            // 10 Finale: three rows of ice on the moving frame, thick blocks mixed in. Workshop Rescue Champion medal.
            l = L(10); l.ballSpeed = 650f; l.paddleWidth = 330f;
            l.frameMoves = true; l.framePos = new Vector2(0f, Ceiling - 176f); l.frameRange = 70f; l.framePeriod = 8f; l.frameRailDrop = 270f;
            l.ice = new[] { Frm(-285, 72, 150), Frm(-95, 72, 150, true), Frm(95, 72, 150, true), Frm(285, 72, 150),
                            Frm(-190, -66, 140), Frm(0, -66, 140, true), Frm(190, -66, 140),
                            Frm(-95, -196, 130), Frm(95, -196, 130) };
            l.medalTitle = "";   // no badge after the last level: straight to the win pop-up and the ending story
            l.introFocus = IntroFocus.Combined;

            foreach (LevelData d in levels) EditorUtility.SetDirty(d);
            AssetDatabase.SaveAssets();
            return levels;
        }

        // Captions match the voice lines slide1-3 / outro1 in AudioXL (Docs/Tools/make_audio_script.py).
        private static StoryData BuildStory() => BuildStoryData("MeltTheIceStory", new (string, string)[]
        {
            // Storyboard pictures painted from the reference composites (Docs/Tools/make_story_slides.py).
            (Art + "Storyboard 1.png", "Brrr! The toys got stuck inside the ice! Let's help them!"),
            (Art + "Storyboard 2.png", "Iyer has a hot lava ball. It can melt the ice!"),
            (Art + "Storyboard 3.png", "Slide the paddle and bounce the ball. Melt the ice and free the toys!"),
        });

        // Ending story: after the last rescue, before the game-end panel.
        private static StoryData BuildOutro() => BuildStoryData("MeltTheIceOutro", new (string, string)[]
        {
            (Art + "Penguin.png", "Hooray! The penguin, Teddy, the yoyo and the rocket are all free!"),
        });

        private static StoryData BuildStoryData(string assetName, (string fg, string caption)[] slides)
        {
            var story = CreateOrReplace<StoryData>(DataFolder + "/" + assetName + ".asset");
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
            public Image toy, dotTemplate, edgeGlow, starTemplate, portrait, ballGlow, ballCore;
            public RectTransform starParent;
            public PaddleDragHandle dragHandle; public ProgressPanel progress;
            public CanvasGroup medalPanel; public RectTransform medal, medalRays, medalTitleRoot; public TextMeshProUGUI medalTitle;
            public Button backButton; public TextMeshProUGUI timerText, livesText; public RectTransform livesPanel, livesHeart;
            public GameManager gameManager; public LevelManager levelManager; public SoundManager soundManager;
            public MeltMissionController mission; public IceField field; public BallController ballCtrl; public PaddleController paddleCtrl;
            public AssistController assist; public RescueSequence rescue; public HUDController hudController; public BallFx ballFx; public PaddleHitFx paddleFx; public RectTransform snowLayer, paddleFxLayer;
            public StoryController story;
            public RectTransform poolBackground, confettiLayer, topBar, progressBar, progressFill; public Image dragArea; public ConfettiBurst confetti;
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
            Img("ArenaBackground", r.playArea, S(BgExtended), new Vector2(0, ArenaLift), new Vector2(1880, 3120));
            // Pillars + water pool: slides down with the paddle on tall screens (PlayAreaBottomFit).
            r.poolBackground = Img("PoolBackground", r.playArea, S(Gen + "bg_pool.png"), new Vector2(0, PoolY), new Vector2(1880, 1135)).rectTransform;

            BuildArena(r);
            r.fieldLayer = Stretch(Node("FieldLayer", r.playArea));
            r.dropletLayer = Stretch(Node("DropletLayer", r.playArea));
            BuildPaddleAndBall(r);
            BuildAssist(r);
            r.rescueLayer = Stretch(Node("RescueLayer", r.playArea));
            r.toyLanding = Node("ToyLanding", r.rescueLayer, new Vector2(0, -330), new Vector2(10, 10));
            r.starParent = Stretch(Node("StarBurst", r.playArea));
            r.starTemplate = Img("StarTemplate", r.starParent, S(NewUI + "Star.png"), Vector2.zero, new Vector2(64, 64));
            Image hand = Img("TutorialHand", r.playArea, S(NewUI + "TutorialHand.png"), Vector2.zero, new Vector2(150, 150));
            hand.rectTransform.pivot = new Vector2(0.38f, 0.97f);
            r.hand = hand.rectTransform;

            // Snow drifts over the whole screen (above the game, below the HUD); its own canvas keeps the rebatching local.
            r.snowLayer = Stretch(Node("SnowLayer", canvas));
            r.snowLayer.gameObject.AddComponent<Canvas>();
            r.snowLayer.gameObject.AddComponent<SnowFall>();
            Bind(r.snowLayer.GetComponent<SnowFall>(), ("flakeSprite", S(Gen + "snowflake.png")));

            BuildHud(canvas, backButton, r);
            BuildMedalPanel(canvas, r);
            r.confettiLayer = Stretch(Node("ConfettiLayer", canvas));
            r.confetti = r.confettiLayer.gameObject.AddComponent<ConfettiBurst>();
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
            Image drag = r.dragArea = Img("DragArea", r.playArea, null, new Vector2(0, (Ceiling - 960f) * 0.5f), new Vector2(1080, Ceiling + 960f), raycast: true);
            drag.color = new Color(1f, 1f, 1f, 0f);
            r.dragHandle = drag.gameObject.AddComponent<PaddleDragHandle>();

            Sprite paddleSprite = S(PaddleArt);
            Image paddle = Sliced("Paddle", r.playArea, paddleSprite, new Vector2(0, PaddlePlayY), new Vector2(380, PaddleH),
                paddleSprite != null ? paddleSprite.rect.height / PaddleH : 1f);
            r.paddle = paddle.rectTransform;

            // Lava ball: embers behind it, a pulsing glow, then the (rolling) ball art.
            r.ballTrail = Stretch(Node("BallTrail", r.playArea));
            r.paddleFxLayer = Stretch(Node("PaddleHitFx", r.playArea));
            r.paddleFx = r.paddleFxLayer.gameObject.AddComponent<PaddleHitFx>();
            r.ball = Node("Ball", r.playArea, new Vector2(0, PaddlePlayY + PaddleH * 0.5f + BallR), new Vector2(BallR * 2f, BallR * 2f));
            // Soft orange glow around the ball (tinted and pulsed in BallFx).
            r.ballGlow = Img("Glow", r.ball, S(Gen + "lava_glow.png"), Vector2.zero, new Vector2(BallR * 4f, BallR * 4f));
            r.ballCore = Img("Core", r.ball, S(Gen + "lava_glow.png"), Vector2.zero, new Vector2(BallR * 2.8f, BallR * 2.8f));
            r.ballArt = Img("Art", r.ball, S(BallArt), Vector2.zero, new Vector2(BallR * 2f, BallR * 2f)).rectTransform;
        }

        private static void BuildAssist(Refs r)
        {
            r.cueLayer = Stretch(Node("CueLayer", r.playArea));
            r.edgeGlow = Img("EdgeGlow", r.cueLayer, S(Gen + "glow.png"), Vector2.zero, new Vector2(140, 140));
            r.dotTemplate = Img("DotTemplate", r.cueLayer, S(Gen + "dot.png"), Vector2.zero, new Vector2(22, 22));
        }

        // Toy portrait + an ice bar that fills with blue ice as the level's ice melts (ProgressPanel).
        private static void BuildProgressPanel(Refs r, RectTransform parent)
        {
            Image panel = Sliced("ProgressPanel", parent, S(PanelFrame), Vector2.zero, new Vector2(470, TopBarH), 2f);
            panel.color = new Color(1f, 1f, 1f, 0.95f);
            var row = panel.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.padding = new RectOffset(14, 24, 10, 10);
            row.spacing = 14;
            row.childAlignment = TextAnchor.MiddleCenter;
            row.childControlWidth = row.childControlHeight = false;
            row.childForceExpandWidth = row.childForceExpandHeight = false;
            var fit = panel.gameObject.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;

            Image portraitBg = Img("PortraitBG", panel.rectTransform, S(NewUI + "Circle.png"), Vector2.zero, new Vector2(100, 100));
            portraitBg.color = new Color32(0xD6, 0xEE, 0xFC, 255);
            r.portrait = Img("Portrait", portraitBg.rectTransform, S(Art + "Penguin.png"), Vector2.zero, new Vector2(84, 84));

            // Empty ice bar; Fill is a left-anchored mask whose width grows, revealing full-width blue ice.
            Sprite empty = S(Gen + "tile_empty.png");
            Image bar = Sliced("Bar", panel.rectTransform, empty, Vector2.zero, new Vector2(ProgressBarW, 58), empty != null ? empty.rect.height / 58f : 1f);
            r.progressBar = bar.rectTransform;
            RectTransform fillMask = Node("Fill", bar.rectTransform, Vector2.zero, new Vector2(0, 58 - 12));
            fillMask.anchorMin = fillMask.anchorMax = fillMask.pivot = new Vector2(0f, 0.5f);
            fillMask.anchoredPosition = new Vector2(6f, 0f);
            fillMask.gameObject.AddComponent<RectMask2D>();
            r.progressFill = fillMask;
            Sprite ice = S(IceArt);
            Image iceFill = Sliced("Ice", fillMask, ice, Vector2.zero, new Vector2(ProgressBarW - 12, 58 - 12), ice != null ? ice.rect.height / 46f : 1f);
            iceFill.rectTransform.anchorMin = iceFill.rectTransform.anchorMax = iceFill.rectTransform.pivot = new Vector2(0f, 0.5f);
            iceFill.rectTransform.anchoredPosition = Vector2.zero;
            r.progress = panel.gameObject.AddComponent<ProgressPanel>();
        }

        private const float IconSize = 115f, TopBarH = 124f, TopBarY = 0f, ProgressBarW = 300f;

        private static void BuildHud(Transform canvas, Transform backButton, Refs r)
        {
            r.hud = Stretch(Node("HUD", canvas));
            r.hud.gameObject.AddComponent<SafeAreaFitter>();

            // One row: back (left), progress (centre), lives (right), at the top of the safe area (just below the notch).
            r.topBar = Node("TopBar", r.hud, Vector2.zero, new Vector2(0, TopBarH));
            r.topBar.anchorMin = new Vector2(0f, 1f); r.topBar.anchorMax = new Vector2(1f, 1f); r.topBar.pivot = new Vector2(0.5f, 1f);
            r.topBar.anchoredPosition = new Vector2(0f, TopBarY);
            r.topBar.sizeDelta = new Vector2(0f, TopBarH);

            backButton.SetParent(r.topBar, false);
            backButton.name = "PlayschoolBackButton";
            var backImg = backButton.GetComponent<Image>();
            backImg.sprite = S(NewUI + "BackButton.png");
            backImg.preserveAspect = true;
            var backRt = (RectTransform)backButton;
            backRt.anchorMin = backRt.anchorMax = new Vector2(0f, 0.5f); backRt.pivot = new Vector2(0f, 0.5f);
            backRt.anchoredPosition = new Vector2(40f, 0f);
            backRt.sizeDelta = Fit(backImg.sprite, new Vector2(IconSize, IconSize));
            r.backButton = backButton.GetComponent<Button>();

            // Lives (top-right, where the reference shots put pause): a heart and the lives left (3 to start, only go down).
            Image lives = Sliced("LivesPanel", r.topBar, S(PillWide), Vector2.zero, new Vector2(200, 104), 230f / 104f);
            lives.rectTransform.anchorMin = lives.rectTransform.anchorMax = lives.rectTransform.pivot = new Vector2(1f, 0.5f);
            lives.rectTransform.anchoredPosition = new Vector2(-40f, 0f);
            r.livesPanel = lives.rectTransform;
            r.livesHeart = Img("Heart", lives.rectTransform, S(NewUI + "lifebutton.png"), new Vector2(-44, 0), new Vector2(84, 84)).rectTransform;
            r.livesText = Txt("Count", lives.rectTransform, "3", new Vector2(44, 2), new Vector2(84, 84), 60, Ink); // #0084F0

            BuildProgressPanel(r, r.topBar);

            // Timer pill (hidden unless a level has a time limit), under the lives pill.
            Image pill = Sliced("TimerPanel", r.topBar, S(PillWide), Vector2.zero, new Vector2(250, 96), 230f / 96f);
            Corner(pill.rectTransform, new Vector2(1f, 0f), new Vector2(-40f, -16f));
            pill.rectTransform.pivot = new Vector2(1f, 1f);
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
            bgm.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(Sounds + "bgm_arcade.mp3");   // CoinCollect "Coin Collect-BGM" (upbeat arcade loop)
            bgm.loop = true; bgm.playOnAwake = false; bgm.volume = 0.45f;
            AudioSource sfx = new GameObject("SFXSource").AddComponent<AudioSource>();
            sfx.transform.SetParent(r.soundManager.transform, false);
            sfx.playOnAwake = false;
            Bind(r.soundManager, ("bgmSource", bgm), ("sfxSource", sfx));

            // Placeholder clips borrowed from other Playschool projects (sources in AudioXL/Melt the Ice - Audio Script.md).
            // A type with several entries picks one at random.
            var sfxList = new (SoundManager.SfxType type, string clip, float volume)[]
            {
                (SoundManager.SfxType.Click, "sfx_button_click.mp3", 0.8f),
                (SoundManager.SfxType.PaddleBounce, "sfx_paddle_bounce.mp3", 0.6f),
                (SoundManager.SfxType.WallTap, "sfx_paddle_bounce.mp3", 0.22f),
                (SoundManager.SfxType.BumperKnock, "sfx_bumper_knock.wav", 0.4f),
                (SoundManager.SfxType.IceHit, "sfx_ice_crack.wav", 0.5f),
                (SoundManager.SfxType.IceHit, "sfx_ice_sizzle.wav", 0.8f),
                (SoundManager.SfxType.IceMelt, "sfx_ice_splash.wav", 0.8f),
                (SoundManager.SfxType.IceMelt, "sfx_ice_melt.wav", 0.9f),
                (SoundManager.SfxType.Latch, "sfx_latch.mp3", 1f),
                (SoundManager.SfxType.Switch, "sfx_switch_chime.mp3", 1f),
                (SoundManager.SfxType.Miss, "sfx_miss.mp3", 1f),
                (SoundManager.SfxType.Launch, "sfx_launch_fireball.wav", 0.45f),
                (SoundManager.SfxType.Gate, "sfx_gate_sparkle.wav", 0.7f),
                (SoundManager.SfxType.Cheer, "sfx_kids_cheer.mp3", 0.7f),
                (SoundManager.SfxType.Confetti, "sfx_win.mp3", 1f),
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

        private static void SetupStory(StoryData story, StoryData outro, Refs r)
        {
            GameObject root = FindRoot("StoryCanvas_Root");
            if (root == null) return;
            r.story = root.GetComponent<StoryController>();
            Bind(r.story, ("storyData", story), ("outroData", outro));
            root.GetComponent<Canvas>().sortingOrder = 10;
            CanvasScaler scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0f;
            foreach (TextMeshProUGUI t in root.GetComponentsInChildren<TextMeshProUGUI>(true)) t.font = font;

            // Portrait layout, all on top of the game background: the storyboard picture (aspect kept) fills the
            // upper part, the caption sits straight on the BG under it (no card), dots under that.
            Transform fg = FindDeep(root.transform, "Image_Foreground");
            if (fg != null)
            {
                var rt = (RectTransform)fg;
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(0, 120);
                rt.sizeDelta = new Vector2(900, 1280);
                var img = fg.GetComponent<Image>();
                img.preserveAspect = true;
                var sh = fg.GetComponent<Shadow>() ?? fg.gameObject.AddComponent<Shadow>();
                sh.effectColor = new Color(0f, 0.25f, 0.5f, 0.3f);
                sh.effectDistance = new Vector2(0f, -12f);
                PrefabUtility.RecordPrefabInstancePropertyModifications(rt);
                PrefabUtility.RecordPrefabInstancePropertyModifications(img);
                PrefabUtility.RecordPrefabInstancePropertyModifications(sh);
            }
            Transform cap = FindDeep(root.transform, "Caption_BG");
            if (cap != null)
            {
                var rt = (RectTransform)cap;
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0f);
                rt.anchoredPosition = new Vector2(0, 240);
                rt.sizeDelta = new Vector2(1000, 230);
                var card = cap.GetComponent<Image>();
                if (card != null)
                {
                    card.color = new Color(1f, 1f, 1f, 0f);   // invisible: the text is drawn on the game BG
                    PrefabUtility.RecordPrefabInstancePropertyModifications(card);   // prefab instance: save the override
                }
                PrefabUtility.RecordPrefabInstancePropertyModifications(rt);
            }
            Transform capText = FindDeep(root.transform, "Text_Caption");
            if (capText != null)
            {
                var t = capText.GetComponent<TextMeshProUGUI>();
                t.font = font;                                              // Poppins
                t.color = new Color32(0x00, 0x84, 0xF0, 0xFF);              // #0084F0
                t.enableAutoSizing = true; t.fontSizeMin = 34; t.fontSizeMax = 54;
                t.alignment = TextAlignmentOptions.Center;
                t.textWrappingMode = TextWrappingModes.Normal;
                PrefabUtility.RecordPrefabInstancePropertyModifications(t);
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
                Corner(rt, new Vector2(1f, 1f), new Vector2(-36f, -8f));
                rt.sizeDelta = Fit(skipImg.sprite, new Vector2(110, 110));
                PrefabUtility.RecordPrefabInstancePropertyModifications(rt);
                PrefabUtility.RecordPrefabInstancePropertyModifications(skipImg);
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
                ("rescue", r.rescue), ("progress", r.progress), ("hud", r.hudController), ("confetti", r.confetti));
            Bind(r.confetti, ("layer", r.confettiLayer));
            BindArray(r.confetti, "shapes", null, null, S(NewUI + "Circle.png"));

            var fit = r.playArea.gameObject.AddComponent<PlayAreaBottomFit>();
            Bind(fit, ("canvasRect", (RectTransform)mainCanvas.transform), ("playArea", r.playArea), ("poolBackground", r.poolBackground),
                ("dragArea", r.dragArea.rectTransform), ("paddle", r.paddleCtrl), ("ball", r.ballCtrl), ("field", r.field));
            SetFloat(fit, "paddleY", PaddlePlayY);
            SetFloat(fit, "missY", MissPlayY);
            SetFloat(fit, "dropletFloorY", DropletFloorY);
            SetFloat(fit, "poolY", PoolY);

            Bind(r.field, ("playArea", r.playArea), ("fieldLayer", r.fieldLayer), ("dropletLayer", r.dropletLayer),
                ("iceSprite", S(IceArt)), ("thickSprite", S(ThickArt)), ("halfSprite", S(HalfArt)),
                ("bumperSprite", S(BumperArt)), ("angledBumperSprite", S(AngledArt)), ("wallSprite", S(BumperArt)), ("railSprite", S(Gen + "rail.png")),
                ("switchOffSprite", S(Gen + "switch_off.png")), ("switchOnSprite", S(Gen + "switch_on.png")),
                ("latchSprite", S(Gen + "latch.png")), ("dropletSprite", S(Gen + "droplet.png")), ("glowSprite", S(Gen + "glow.png")));
            SetFloat(r.field, "fieldHalfWidth", ScreenHalf);   // the level 7 divider spans the whole width
            SetFloat(r.field, "dropletFloorY", DropletFloorY);

            Bind(r.ballCtrl, ("playArea", r.playArea), ("ball", r.ball), ("paddle", r.paddleCtrl), ("field", r.field));
            SetFloat(r.ballCtrl, "radius", BallR);
            SetFloat(r.ballCtrl, "ceilingY", Ceiling);
            var wallSo = new SerializedObject(r.ballCtrl);
            wallSo.FindProperty("wallHalfByY").animationCurveValue = WallCurve();
            wallSo.ApplyModifiedPropertiesWithoutUndo();
            SetFloat(r.ballCtrl, "missY", MissPlayY);
            SetFloat(r.ballCtrl, "ballSpeedMultiplier", 1.5f);   // default: 1.5x every level's LevelData.ballSpeed

            Bind(r.paddleCtrl, ("playArea", r.playArea), ("paddle", r.paddle));
            SetFloat(r.paddleCtrl, "fieldHalfWidth", WallLow);   // the paddle reaches the screen edges
            SetFloat(r.paddleCtrl, "paddleHeight", PaddleH);
            Bind(r.dragHandle, ("paddle", r.paddleCtrl));

            Bind(r.assist, ("paddleImage", r.paddle.GetComponent<Image>()), ("ballArtImage", r.ballArt.GetComponent<Image>()));
            Bind(r.assist, ("playArea", r.playArea), ("ball", r.ballCtrl), ("paddle", r.paddleCtrl), ("field", r.field), ("hand", r.hand),
                ("cueLayer", r.cueLayer), ("dotTemplate", r.dotTemplate), ("edgeGlow", r.edgeGlow));

            r.ballFx = r.ball.gameObject.AddComponent<BallFx>();
            Bind(r.ballFx, ("ball", r.ballCtrl), ("art", r.ballArt), ("glow", r.ballGlow), ("core", r.ballCore), ("trailLayer", r.ballTrail), ("flameSprite", S(Gen + "glow.png"))   /* trail embers: soft round glows that blend into a smooth streak */);

            Bind(r.paddleFx, ("ball", r.ballCtrl), ("paddle", r.paddleCtrl), ("sparkSprite", S(Gen + "snowflake.png")), ("ringSprite", S(Gen + "ring.png")));

            Bind(r.rescue, ("toy", r.toy), ("toyHome", r.toyHome), ("toyLanding", r.toyLanding), ("gate", r.gate), ("lockIcon", null),
                ("penguinHappySprite", null), ("starParent", r.starParent), ("starTemplate", r.starTemplate),
                ("medalPanel", r.medalPanel), ("medal", r.medal), ("medalRays", r.medalRays), ("medalTitleRoot", r.medalTitleRoot), ("medalTitle", r.medalTitle));
            // Indexed by ToyType (Penguin, Teddy, Rocket, Yoyo), all from Assets/ImportedAssets/Melt the ice.
            BindArray(r.rescue, "toySprites", S(Art + "Penguin.png"), S(Art + "Teddy.png"), S(Art + "Rocket.png"), S(Art + "Yoyo.png"));

            Bind(r.progress, ("toyPortrait", r.portrait), ("bar", r.progressBar), ("fill", r.progressFill));

            Bind(r.hudController, ("livesPanel", r.livesPanel), ("heart", r.livesHeart), ("livesText", r.livesText));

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
