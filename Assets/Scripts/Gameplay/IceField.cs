using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace tmkoc.melttheice
{
    /// <summary>
    /// Spawns and runs one level's play field from LevelData: ice (ordinary / thick), bumpers (fixed, moving, angled),
    /// static walls, the moving ice frame, the level-7 divider, the level-9 switches and the latches.
    /// Owns the solid shapes the ball bounces off and reports progress. Cleared ice stays cleared and
    /// partly melted ice keeps its state through misses; only a level reset rebuilds the field.
    /// </summary>
    public class IceField : MonoBehaviour
    {
        public class IceBlock
        {
            public int index;
            public IceSpec spec;
            public RectTransform rect;
            public RectTransform hitRect;
            public Image image;
            public BounceShape shape;
            public int hp;
            public bool Melted => hp <= 0;
            public bool Thick => spec.thick;
        }

        public class SwitchTarget
        {
            public int index;
            public SwitchSpec spec;
            public RectTransform rect;
            public Image image;
            public BounceShape shape;
            public bool exposed;
            public bool on;
        }

        private class Latch
        {
            public LatchSpec spec;
            public RectTransform rect;
            public Image image;
            public bool open;
        }

        private class Mover
        {
            public RectTransform rect;
            public float baseX, range, period, phase, t;
        }

        [SerializeField] private RectTransform playArea;
        [Tooltip("Spawned level objects live here (stretched over the PlayArea).")]
        [SerializeField] private RectTransform fieldLayer;
        [Tooltip("Droplets, steam and heat glows (drawn above the field).")]
        [SerializeField] private RectTransform dropletLayer;

        [Header("Sprites")]
        [SerializeField] private Sprite iceSprite;
        [SerializeField] private Sprite thickSprite;
        [SerializeField] private Sprite halfSprite;
        [SerializeField] private Sprite bumperSprite;
        [Tooltip("Tapered slab for angled bumpers. Its own slope (degrees, negative = down to the right) is angledArtSlope.")]
        [SerializeField] private Sprite angledBumperSprite;
        [SerializeField] private float angledArtSlope = -13.9f;
        [Tooltip("How far the art's centre line sits below the sprite centre, as a fraction of the sprite width.")]
        [SerializeField] private float angledArtLift = 0.065f;
        [SerializeField] private Sprite wallSprite;
        [SerializeField] private Sprite railSprite;
        [SerializeField] private Sprite switchOffSprite;
        [SerializeField] private Sprite switchOnSprite;
        [SerializeField] private Sprite latchSprite;
        [SerializeField] private Sprite dropletSprite;
        [Tooltip("Soft round glow: steam puffs and the heat glow where the lava ball touches the ice.")]
        [SerializeField] private Sprite glowSprite;

        [Header("Feel")]
        [SerializeField] private float dropletFallSpeed = 1100f;
        [Tooltip("Droplets fall into the pool painted at the bottom of the background.")]
        [SerializeField] private float dropletFloorY = -800f;
        public void SetDropletFloor(float y) => dropletFloorY = y;
        [SerializeField] private Color heatColour = new Color(1f, 0.55f, 0.12f, 0.95f);
        [SerializeField] private Color warmTint = new Color(1f, 0.93f, 0.88f, 1f);
        [SerializeField] private float fieldHalfWidth = 480f;

        private readonly List<BounceShape> shapes = new List<BounceShape>();
        private readonly List<IceBlock> blocks = new List<IceBlock>();
        private readonly List<SwitchTarget> switches = new List<SwitchTarget>();
        private readonly List<Latch> latches = new List<Latch>();
        private readonly List<Mover> movers = new List<Mover>();
        private readonly Stack<Image> dropletPool = new Stack<Image>();
        private readonly Stack<Image> puffPool = new Stack<Image>();
        private RectTransform frameRoot;
        private RectTransform divider;
        private BounceShape dividerShape;
        private bool dividerOpen;
        private bool moversRunning;
        private float moverSpeedFactor = 1f;
        private int totalHits, doneHits;
        private bool cleared;

        public List<BounceShape> Shapes => shapes;
        public IReadOnlyList<IceBlock> Blocks => blocks;
        public IReadOnlyList<SwitchTarget> Switches => switches;
        public bool HasDivider => divider != null;
        public bool DividerOpen => dividerOpen;
        public bool IsCleared => cleared;
        public float MoverSpeedFactor => moverSpeedFactor;
        /// <summary>Where the ball touched the last solid (set by BallController just before the hit).</summary>
        public Vector2 LastContact { get; set; }

        public event Action<IceBlock> OnIceChanged;          // any useful hit (thick first hit or melt)
        public event Action<SwitchTarget> OnSwitchChanged;   // exposed or switched on
        public event Action OnDividerReady;                  // front layer clear (level 7)
        public event Action OnAllCleared;

        #region Build
        public void Build(LevelData data)
        {
            Clear();
            cleared = false;
            moverSpeedFactor = 1f;

            if (data.frameMoves || HasFrameIce(data))
            {
                if (data.frameMoves)
                {
                    Image frameRail = Sliced("FrameRail", fieldLayer, railSprite, new Vector2(0f, data.framePos.y - data.frameRailDrop),
                        new Vector2(Mathf.Min(fieldHalfWidth * 2f - 20f, 720f + data.frameRange * 2f), 26f));
                    frameRail.color = new Color(1f, 1f, 1f, 0.9f);
                }
                frameRoot = Node("IceFrame", fieldLayer, data.framePos, new Vector2(10f, 10f));
                if (data.frameMoves) movers.Add(new Mover { rect = frameRoot, baseX = data.framePos.x, range = data.frameRange, period = data.framePeriod });
            }

            foreach (WallSpec w in data.walls)
            {
                // Stone slab (pill-shaped art, so the solid is a capsule too).
                Image wall = Sliced("Wall", fieldLayer, wallSprite, w.pos, w.size);
                FitSlices(wall, w.size.y);
                shapes.Add(new BounceShape(BounceShape.Kind.Capsule, wall.rectTransform, SoundManager.SfxType.WallTap));
            }

            if (data.hasDivider)
            {
                Image d = Sliced("Divider", fieldLayer, wallSprite, new Vector2(0f, data.dividerY), new Vector2(fieldHalfWidth * 2f, 30f));
                FitSlices(d, 30f);
                divider = d.rectTransform;
                dividerShape = new BounceShape(BounceShape.Kind.Capsule, divider, SoundManager.SfxType.BumperKnock);
                shapes.Add(dividerShape);
                dividerOpen = false;
            }

            for (int i = 0; i < data.switches.Length; i++)
            {
                SwitchSpec s = data.switches[i];
                Image img = Img("Switch" + (i + 1), fieldLayer, switchOffSprite, s.pos, new Vector2(110f, 110f));
                var st = new SwitchTarget { index = i, spec = s, rect = img.rectTransform, image = img };
                int captured = i;
                st.shape = new BounceShape(BounceShape.Kind.Capsule, img.rectTransform, SoundManager.SfxType.Switch, () => HitSwitch(captured));
                st.exposed = s.coverIce < 0;
                st.shape.solid = st.exposed;
                switches.Add(st);
                shapes.Add(st.shape);
            }

            for (int i = 0; i < data.ice.Length; i++)
            {
                IceSpec spec = data.ice[i];
                RectTransform parent = spec.onFrame && frameRoot != null ? frameRoot : fieldLayer;
                Image img = Sliced("Ice" + (i + 1), parent, spec.thick ? thickSprite : iceSprite, spec.pos, spec.size);
                FitSlices(img, spec.size.y);
                RectTransform hit = Node("Hit", img.rectTransform, Vector2.zero, spec.size);
                var block = new IceBlock { index = i, spec = spec, rect = img.rectTransform, hitRect = hit, image = img, hp = spec.thick ? 2 : 1 };
                int captured = i;
                block.shape = new BounceShape(BounceShape.Kind.Box, hit, SoundManager.SfxType.IceHit, () => HitIce(captured));
                blocks.Add(block);
                shapes.Add(block.shape);
                totalHits += block.hp;
            }
            totalHits += switches.Count;

            foreach (BumperSpec b in data.bumpers)
            {
                if (b.moveRange > 0f)
                {
                    Image rail = Sliced("BumperRail", fieldLayer, railSprite, b.pos, new Vector2(b.length + b.moveRange * 2f, 26f));
                    rail.color = new Color(1f, 1f, 1f, 0.9f);
                }
                RectTransform bumper;
                if (Mathf.Abs(b.angle) > 0.5f && angledBumperSprite != null)
                {
                    // Angled: the physics capsule is the node; the tapered art inside it keeps its own slope.
                    bumper = Node("Bumper", fieldLayer, b.pos, new Vector2(b.length, b.thickness));
                    // Wide end towards the nearer wall: art as drawn for a bumper sloping down to the right, mirrored otherwise.
                    bool mirror = b.angle > 0f;
                    float local = mirror ? angledArtSlope : -angledArtSlope;   // turns the art's own slope flat in the node
                    float artW = b.length * 1.08f;
                    Image art = Img("Art", bumper, angledBumperSprite, Vector2.zero,
                        new Vector2(artW, artW * angledBumperSprite.rect.height / angledBumperSprite.rect.width));
                    art.rectTransform.localEulerAngles = new Vector3(0f, 0f, local);
                    if (mirror) art.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
                    // The slab's centre line sits a little below the sprite's centre: lift it onto the capsule.
                    art.rectTransform.anchoredPosition = (Vector2)(Quaternion.Euler(0f, 0f, local) * new Vector3(0f, angledArtLift * artW, 0f));
                }
                else
                {
                    Image img = Sliced("Bumper", fieldLayer, bumperSprite, b.pos, new Vector2(b.length, b.thickness));
                    FitSlices(img, b.thickness);
                    bumper = img.rectTransform;
                }
                bumper.localEulerAngles = new Vector3(0f, 0f, b.angle);
                RectTransform knocked = bumper;
                shapes.Add(new BounceShape(BounceShape.Kind.Capsule, bumper, SoundManager.SfxType.BumperKnock, () => Knock(knocked)));
                if (b.moveRange > 0f)
                    movers.Add(new Mover { rect = bumper, baseX = b.pos.x, range = b.moveRange, period = b.movePeriod, phase = b.phase });
            }

            foreach (LatchSpec l in data.latches)
            {
                Image img = Img("Latch", fieldLayer, latchSprite, l.pos, new Vector2(120f, 36f));
                if (l.flip) img.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
                latches.Add(new Latch { spec = l, rect = img.rectTransform, image = img });
            }

            // Ice draws above switches (covers), latches above everything.
            foreach (Latch l in latches) l.rect.SetAsLastSibling();
            doneHits = 0;
        }

        // Sliced sprites: the whole sprite height maps onto the rect height, so corners keep their shape at any size.
        private static void FitSlices(Image img, float height)
        {
            if (img.sprite != null && height > 0f) img.pixelsPerUnitMultiplier = img.sprite.rect.height / height;
        }

        private static bool HasFrameIce(LevelData data)
        {
            foreach (IceSpec s in data.ice) if (s.onFrame) return true;
            return false;
        }

        public void Clear()
        {
            StopMovers();
            foreach (BounceShape s in shapes) if (s.rect != null) s.rect.DOKill();
            shapes.Clear(); blocks.Clear(); switches.Clear(); latches.Clear(); movers.Clear();
            for (int i = fieldLayer.childCount - 1; i >= 0; i--)
            {
                Transform c = fieldLayer.GetChild(i);
                c.DOKill();
                foreach (Transform t in c.GetComponentsInChildren<Transform>(true)) t.DOKill();
                Destroy(c.gameObject);
            }
            if (dropletLayer != null)
            {
                dropletPool.Clear(); puffPool.Clear();
                foreach (Transform t in dropletLayer)
                {
                    t.DOKill(); t.GetComponent<Graphic>()?.DOKill(); t.gameObject.SetActive(false);
                    var img = t.GetComponent<Image>();
                    if (img == null) continue;
                    if (t.name == "Droplet") dropletPool.Push(img); else if (t.name == "Puff") puffPool.Push(img);
                }
            }
            frameRoot = null; divider = null; dividerShape = null; dividerOpen = false;
            totalHits = doneHits = 0;
        }
        #endregion

        #region Movers
        public void StartMovers() => moversRunning = true;
        public void StopMovers() => moversRunning = false;
        /// <summary>Assist after repeated misses: moving ice / bumpers slow down (never below half speed).</summary>
        public void SlowMovers(float factor) => moverSpeedFactor = Mathf.Max(0.5f, moverSpeedFactor * factor);
        public bool HasMovers => movers.Count > 0;

        private void Update()
        {
            if (!moversRunning) return;
            float dt = Time.deltaTime * moverSpeedFactor;
            foreach (Mover m in movers)
            {
                if (m.rect == null) continue;
                m.t += dt;
                float x = m.baseX + m.range * Mathf.Sin((m.t / m.period + m.phase) * Mathf.PI * 2f);
                m.rect.anchoredPosition = new Vector2(x, m.rect.anchoredPosition.y);
            }
        }
        #endregion

        #region Hits
        private void HitIce(int i)
        {
            IceBlock b = blocks[i];
            if (b.Melted || cleared) return;
            Haptics.Light();
            b.hp--;
            doneHits++;
            b.rect.DOKill(true);
            b.image.DOKill();
            b.hitRect.DOKill(true);
            b.rect.localScale = Vector3.one;
            Vector2 pos = FieldPos(b.rect);
            Vector2 contact = LastContact;
            if (Vector2.Distance(contact, pos) > b.rect.sizeDelta.magnitude) contact = pos; // contact came from another solid
            HeatGlow(contact);
            Steam(contact, 4, 1f);
            float w = b.rect.sizeDelta.x, h = b.rect.sizeDelta.y;
            if (b.hp > 0)
            {
                // Thick ice: the top melts away - the block slumps into the partly melted shape (its base stays put).
                float h2 = halfSprite != null ? Mathf.Min(h, w * halfSprite.rect.height / halfSprite.rect.width) : h * 0.7f;
                if (halfSprite != null) b.image.sprite = halfSprite;
                FitSlices(b.image, h2);
                b.rect.DOSizeDelta(new Vector2(w, h2), 0.3f).SetEase(Ease.OutQuad);
                b.rect.DOAnchorPosY(b.rect.anchoredPosition.y - (h - h2) * 0.5f, 0.3f).SetEase(Ease.OutQuad);
                b.hitRect.DOSizeDelta(new Vector2(w, h2), 0.3f).SetEase(Ease.OutQuad);
                b.image.color = warmTint;
                b.image.DOColor(Color.white, 0.5f);
                Drip(pos + new Vector2(0f, -h * 0.4f), 3);
                GameManager.Instance.SoundManager.PlayThickHit();
            }
            else
            {
                // Melts down into a puddle: flattens onto its base, spreads a little and fades while steam rises.
                b.shape.solid = false;
                b.image.color = warmTint;
                Sequence melt = DOTween.Sequence().SetTarget(b.rect);
                melt.Append(b.rect.DOSizeDelta(new Vector2(w * 1.15f, h * 0.12f), 0.55f).SetEase(Ease.InQuad));
                melt.Join(b.rect.DOAnchorPosY(b.rect.anchoredPosition.y - h * 0.44f, 0.55f).SetEase(Ease.InQuad));
                melt.Join(b.image.DOFade(0f, 0.55f).SetEase(Ease.InQuad));
                melt.OnComplete(() => { if (b.rect != null) b.rect.gameObject.SetActive(false); });
                Steam(pos, 6, 1.3f);
                Drip(pos, 5);
                GameManager.Instance.SoundManager.PlaySFX(SoundManager.SfxType.IceMelt);
                GameManager.Instance.SoundManager.PlayMelt();
                // A melted cover exposes its switch.
                foreach (SwitchTarget s in switches)
                {
                    if (s.spec.coverIce == i && !s.exposed)
                    {
                        s.exposed = true;
                        s.shape.solid = true;
                        s.rect.DOPunchScale(Vector3.one * 0.25f, 0.5f, 6);
                        GameManager.Instance.SoundManager.PlaySwitchExposed();
                        OnSwitchChanged?.Invoke(s);
                    }
                }
            }
            OnIceChanged?.Invoke(b);
            AfterProgress();
        }

        private void HitSwitch(int i)
        {
            SwitchTarget s = switches[i];
            if (!s.exposed || s.on || cleared) return;
            s.on = true;
            doneHits++;
            s.image.sprite = switchOnSprite;
            s.rect.DOKill(true);
            s.rect.localScale = Vector3.one;
            s.rect.DOPunchScale(Vector3.one * 0.2f, 0.4f, 6);
            GameManager.Instance.SoundManager.PlaySwitchOn();
            OnSwitchChanged?.Invoke(s);
            AfterProgress();
        }

        private void Knock(RectTransform bumper)
        {
            bumper.DOKill(true);
            bumper.DOPunchScale(new Vector3(0.06f, 0.12f, 0f), 0.2f, 6);
        }

        private void AfterProgress()
        {
            UpdateLatches();

            if (divider != null && !dividerOpen && AllMelted(rear: false))
            {
                dividerOpen = true;
                OnDividerReady?.Invoke();
            }

            if (!cleared && AllMelted(null) && AllSwitchesOn())
            {
                cleared = true;
                OnAllCleared?.Invoke();
            }
        }

        private bool AllMelted(bool? rear)
        {
            foreach (IceBlock b in blocks)
                if (!b.Melted && (rear == null || b.spec.rear == rear.Value)) return false;
            return true;
        }

        private bool AllSwitchesOn()
        {
            foreach (SwitchTarget s in switches) if (!s.on) return false;
            return true;
        }

        private void UpdateLatches()
        {
            foreach (Latch l in latches)
            {
                if (l.open) continue;
                bool ok = true;
                foreach (int i in l.spec.ice) if (i >= 0 && i < blocks.Count && !blocks[i].Melted) ok = false;
                if (l.spec.switchIndex >= 0 && l.spec.switchIndex < switches.Count && !switches[l.spec.switchIndex].on) ok = false;
                if (!ok) continue;
                l.open = true;
                float dir = l.spec.flip ? -1f : 1f;
                l.rect.DOAnchorPosX(l.rect.anchoredPosition.x + dir * 70f, 0.4f).SetEase(Ease.OutBack);
                l.image.DOFade(0.45f, 0.4f);
                GameManager.Instance.SoundManager.PlaySFX(SoundManager.SfxType.Latch);
                GameManager.Instance.SoundManager.PlayLatchOpen();
            }
        }

        /// <summary>Level won: everything left on the field (bumpers, rails, walls, latches, switches) fades away.</summary>
        public void FadeOutField(float duration)
        {
            foreach (Graphic g in fieldLayer.GetComponentsInChildren<Graphic>())
            {
                g.DOKill();
                g.DOFade(0f, duration);
            }
        }

        /// <summary>Level 7: the divider slides away; returns the animation length.</summary>
        public float RetractDivider()
        {
            if (divider == null) return 0f;
            dividerShape.solid = false;
            GameManager.Instance.SoundManager.PlaySFX(SoundManager.SfxType.Gate);
            divider.DOAnchorPosX(fieldHalfWidth * 2.3f, 0.9f).SetEase(Ease.InBack);
            foreach (IceBlock b in blocks)
                if (b.spec.rear && !b.Melted) b.rect.DOPunchScale(Vector3.one * 0.15f, 0.6f, 4).SetDelay(0.9f);
            return 1.5f;
        }
        #endregion

        #region Assist queries
        /// <summary>A target the child can reach now: unmelted ice (not behind a closed divider) or an exposed, unlit switch.
        /// Prefers the one closest to the paddle.</summary>
        public bool FindAimTarget(float paddleX, out Vector2 target, out RectTransform rect)
        {
            float best = float.MaxValue; target = Vector2.zero; rect = null;
            foreach (SwitchTarget s in switches)
            {
                if (!s.exposed || s.on) continue;
                Vector2 p = FieldPos(s.rect);
                float d = Mathf.Abs(p.x - paddleX) - 400f; // switches first: they are the goal once exposed
                if (d < best) { best = d; target = p; rect = s.rect; }
            }
            foreach (IceBlock b in blocks)
            {
                if (b.Melted || (b.spec.rear && !dividerOpen)) continue;
                Vector2 p = FieldPos(b.rect) + new Vector2(0f, -b.spec.size.y * 0.3f);
                float d = Mathf.Abs(p.x - paddleX);
                if (d < best) { best = d; target = p; rect = b.rect; }
            }
            return rect != null;
        }

        public void PulseTarget(RectTransform rect)
        {
            if (rect == null) return;
            foreach (IceBlock b in blocks) if (b.rect == rect && b.Melted) return;
            rect.DOKill(true);
            Vector3 s = rect.localScale;
            rect.DOScale(s * 1.15f, 0.25f).SetLoops(4, LoopType.Yoyo).OnKill(() => { if (rect != null) rect.localScale = s; });
        }

        public int RemainingIce
        {
            get { int n = 0; foreach (IceBlock b in blocks) if (!b.Melted) n++; return n; }
        }

        public Vector2 FieldPos(RectTransform rt) => playArea.InverseTransformPoint(rt.TransformPoint(rt.rect.center));
        #endregion

        #region Droplets
        private void Drip(Vector2 from, int count)
        {
            if (dropletLayer == null || dropletSprite == null) return;
            float toY = dropletFloorY;
            for (int i = 0; i < count; i++)
            {
                Image d = dropletPool.Count > 0 ? dropletPool.Pop() : CreateDroplet();
                RectTransform rt = d.rectTransform;
                d.gameObject.SetActive(true);
                d.color = Color.white;
                rt.localScale = Vector3.one * UnityEngine.Random.Range(0.7f, 1.1f);
                rt.anchoredPosition = from + new Vector2(UnityEngine.Random.Range(-45f, 45f), UnityEngine.Random.Range(-10f, 10f));
                float dur = Mathf.Max(0.3f, (rt.anchoredPosition.y - toY) / dropletFallSpeed);
                Sequence s = DOTween.Sequence();
                s.SetTarget(rt);
                s.AppendInterval(i * 0.08f);
                s.Append(rt.DOAnchorPosY(toY, dur).SetEase(Ease.InQuad));
                s.Append(d.DOFade(0f, 0.15f));
                s.OnComplete(() => { d.gameObject.SetActive(false); dropletPool.Push(d); });
            }
        }

        private Image CreateDroplet()
        {
            Image d = Img("Droplet", dropletLayer, dropletSprite, Vector2.zero, new Vector2(26f, 34f));
            return d;
        }

        private Image GetPuff()
        {
            Image p = puffPool.Count > 0 ? puffPool.Pop() : Img("Puff", dropletLayer, glowSprite, Vector2.zero, new Vector2(100f, 100f));
            p.gameObject.SetActive(true);
            p.rectTransform.SetAsLastSibling();
            return p;
        }

        private void Release(Image p)
        {
            if (p == null) return;
            p.gameObject.SetActive(false);
            puffPool.Push(p);
        }

        /// <summary>Orange heat bloom where the lava ball touches the ice.</summary>
        private void HeatGlow(Vector2 at)
        {
            if (dropletLayer == null || glowSprite == null) return;
            Image g = GetPuff();
            RectTransform rt = g.rectTransform;
            rt.anchoredPosition = at;
            rt.sizeDelta = new Vector2(160f, 160f);
            rt.localScale = Vector3.one * 0.5f;
            g.color = heatColour;
            Sequence s = DOTween.Sequence().SetTarget(rt);
            s.Append(rt.DOScale(1.25f, 0.4f).SetEase(Ease.OutQuad));
            s.Join(g.DOFade(0f, 0.4f).SetEase(Ease.InQuad));
            s.OnComplete(() => Release(g));
        }

        /// <summary>Soft white steam puffs that rise, grow and fade.</summary>
        private void Steam(Vector2 at, int count, float size)
        {
            if (dropletLayer == null || glowSprite == null) return;
            for (int i = 0; i < count; i++)
            {
                Image p = GetPuff();
                RectTransform rt = p.rectTransform;
                float d = UnityEngine.Random.Range(45f, 80f) * size;
                rt.sizeDelta = new Vector2(d, d);
                Vector2 start = at + new Vector2(UnityEngine.Random.Range(-35f, 35f) * size, UnityEngine.Random.Range(-10f, 15f));
                rt.anchoredPosition = start;
                rt.localScale = Vector3.one * 0.45f;
                p.color = new Color(1f, 1f, 1f, UnityEngine.Random.Range(0.55f, 0.8f));
                float dur = UnityEngine.Random.Range(0.6f, 0.95f);
                Sequence s = DOTween.Sequence().SetTarget(rt);
                s.AppendInterval(i * 0.05f);
                s.Append(rt.DOAnchorPos(start + new Vector2(UnityEngine.Random.Range(-30f, 30f), UnityEngine.Random.Range(70f, 140f) * size), dur).SetEase(Ease.OutQuad));
                s.Join(rt.DOScale(UnityEngine.Random.Range(1.2f, 1.6f), dur));
                s.Join(p.DOFade(0f, dur).SetEase(Ease.InQuad));
                s.OnComplete(() => Release(p));
            }
        }
        #endregion

        #region UI helpers
        private static RectTransform Node(string name, Transform parent, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        private static Image Img(string name, Transform parent, Sprite sprite, Vector2 pos, Vector2 size)
        {
            RectTransform rt = Node(name, parent, pos, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = true;
            img.raycastTarget = false;
            return img;
        }

        private static Image Sliced(string name, Transform parent, Sprite sprite, Vector2 pos, Vector2 size)
        {
            Image img = Img(name, parent, sprite, pos, size);
            img.preserveAspect = false;
            img.type = Image.Type.Sliced;
            return img;
        }
        #endregion
    }
}
