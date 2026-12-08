using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace tmkoc.melttheice
{
    /// <summary>
    /// Top-bar progress: a portrait of the waiting toy and an ice bar. The bar starts empty (pale "empty ice") and fills
    /// with blue ice as the level's targets are done: every ice hit counts (a thick block is two halves) and every
    /// switch turned on counts as one.
    /// </summary>
    public class ProgressPanel : MonoBehaviour
    {
        [SerializeField] private Image toyPortrait;
        [Tooltip("The bar (empty ice background).")]
        [SerializeField] private RectTransform bar;
        [Tooltip("Masked container (RectMask2D) whose width grows from 0 to the full bar; the blue ice art inside it is full width.")]
        [SerializeField] private RectTransform fill;
        [SerializeField] private float fillTime = 0.45f;
        [Tooltip("The fill is inset this much inside the empty bar.")]
        [SerializeField] private float inset = 6f;

        private IceField field;
        private int total;

        public float Fraction { get; private set; }

        public void Setup(IceField iceField, Sprite toySprite)
        {
            if (field != null) { field.OnIceChanged -= OnIce; field.OnSwitchChanged -= OnSwitch; }
            field = iceField;
            field.OnIceChanged += OnIce;
            field.OnSwitchChanged += OnSwitch;

            toyPortrait.sprite = toySprite;
            total = 0;
            foreach (IceField.IceBlock b in field.Blocks) total += b.Thick ? 2 : 1;
            total += field.Switches.Count;
            Fraction = 0f;
            fill.DOKill();
            bar.DOKill(true);
            SetFillWidth(0f);
        }

        private float FullWidth => Mathf.Max(0f, bar.rect.width - inset * 2f);

        private void SetFillWidth(float w) => fill.sizeDelta = new Vector2(w, fill.sizeDelta.y);

        private void OnIce(IceField.IceBlock b) => Refresh();
        private void OnSwitch(IceField.SwitchTarget s) => Refresh();

        private void Refresh()
        {
            if (field == null || total <= 0) return;
            int done = 0;
            foreach (IceField.IceBlock b in field.Blocks)
                done += (b.Thick ? 2 : 1) - Mathf.Clamp(b.hp, 0, b.Thick ? 2 : 1);
            foreach (IceField.SwitchTarget s in field.Switches) if (s.on) done++;
            float f = Mathf.Clamp01(done / (float)total);
            if (Mathf.Approximately(f, Fraction)) return;
            Fraction = f;
            fill.DOKill();
            fill.DOSizeDelta(new Vector2(FullWidth * f, fill.sizeDelta.y), fillTime).SetEase(Ease.OutCubic);
            bar.DOKill(true);
            bar.localScale = Vector3.one;
            bar.DOPunchScale(new Vector3(0.06f, 0.18f, 0f), 0.35f, 6, 0.6f);
        }

        private void OnDestroy()
        {
            if (field != null) { field.OnIceChanged -= OnIce; field.OnSwitchChanged -= OnSwitch; }
        }
    }
}
