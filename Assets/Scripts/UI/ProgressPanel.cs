using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace tmkoc.melttheice
{
    /// <summary>
    /// Top panel: a portrait of the waiting toy and one tile per required target. Ice tiles show the block's
    /// state (full / partly melted / melted) and switch tiles turn green, so progress is readable without numbers.
    /// </summary>
    public class ProgressPanel : MonoBehaviour
    {
        [SerializeField] private Image toyPortrait;
        [SerializeField] private RectTransform tilesParent;
        [SerializeField] private Image tileTemplate;
        [SerializeField] private float maxRowWidth = 470f;
        [SerializeField] private float spacing = 6f;

        [Header("Sprites")]
        [SerializeField] private Sprite iceSprite;
        [SerializeField] private Sprite thickSprite;
        [SerializeField] private Sprite halfSprite;
        [SerializeField] private Sprite emptySprite;
        [SerializeField] private Sprite switchOffSprite;
        [SerializeField] private Sprite switchOnSprite;

        private IceField field;
        private readonly List<Image> iceTiles = new List<Image>();
        private readonly List<Image> switchTiles = new List<Image>();

        public void Setup(IceField iceField, Sprite toySprite)
        {
            if (field != null) { field.OnIceChanged -= OnIce; field.OnSwitchChanged -= OnSwitch; }
            field = iceField;
            field.OnIceChanged += OnIce;
            field.OnSwitchChanged += OnSwitch;

            toyPortrait.sprite = toySprite;
            tileTemplate.gameObject.SetActive(false);
            foreach (Image t in iceTiles) { t.rectTransform.DOKill(); t.gameObject.SetActive(false); Destroy(t.gameObject); }
            foreach (Image t in switchTiles) { t.rectTransform.DOKill(); t.gameObject.SetActive(false); Destroy(t.gameObject); }
            iceTiles.Clear(); switchTiles.Clear();

            int n = field.Blocks.Count + field.Switches.Count;
            float w = Mathf.Min(70f, (maxRowWidth - (n - 1) * spacing) / Mathf.Max(1, n));
            Vector2 size = new Vector2(w, w / 1.25f);
            var layout = tilesParent.GetComponent<HorizontalLayoutGroup>();
            if (layout != null) layout.spacing = spacing;

            foreach (IceField.IceBlock b in field.Blocks)
                iceTiles.Add(NewTile(b.Thick ? thickSprite : iceSprite, size));
            foreach (IceField.SwitchTarget s in field.Switches)
                switchTiles.Add(NewTile(switchOffSprite, new Vector2(size.y, size.y)));
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)transform);
        }

        private Image NewTile(Sprite sprite, Vector2 size)
        {
            Image t = Instantiate(tileTemplate, tilesParent);
            t.gameObject.SetActive(true);
            t.sprite = sprite;
            t.preserveAspect = true;
            t.rectTransform.sizeDelta = size;
            t.rectTransform.localScale = Vector3.one;
            return t;
        }

        private void OnIce(IceField.IceBlock b)
        {
            if (b.index >= iceTiles.Count) return;
            Image t = iceTiles[b.index];
            t.sprite = b.Melted ? emptySprite : halfSprite;
            Pop(t.rectTransform);
        }

        private void OnSwitch(IceField.SwitchTarget s)
        {
            if (s.index >= switchTiles.Count) return;
            Image t = switchTiles[s.index];
            t.sprite = s.on ? switchOnSprite : switchOffSprite;
            Pop(t.rectTransform);
        }

        private static void Pop(RectTransform rt)
        {
            rt.DOKill(true);
            rt.localScale = Vector3.one;
            rt.DOPunchScale(Vector3.one * 0.3f, 0.35f, 6);
        }

        private void OnDestroy()
        {
            if (field != null) { field.OnIceChanged -= OnIce; field.OnSwitchChanged -= OnSwitch; }
        }
    }
}
