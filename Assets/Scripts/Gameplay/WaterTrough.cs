using DG.Tweening;
using UnityEngine;

namespace tmkoc.melttheice
{
    /// <summary>Meltwater collects in the trough at the bottom: the water rises with every useful hit.</summary>
    public class WaterTrough : MonoBehaviour
    {
        [SerializeField] private RectTransform playArea;
        [Tooltip("Bottom-pivoted water body inside the trough.")]
        [SerializeField] private RectTransform water;
        [SerializeField] private float minHeight = 30f;
        [SerializeField] private float maxHeight = 96f;

        public float SurfaceY
        {
            get
            {
                Vector3 top = water.TransformPoint(new Vector3(0f, water.rect.yMax, 0f));
                return playArea.InverseTransformPoint(top).y;
            }
        }

        public void SetLevel(float fraction, bool animate)
        {
            float h = Mathf.Lerp(minHeight, maxHeight, Mathf.Clamp01(fraction));
            water.DOKill();
            if (!animate) { water.sizeDelta = new Vector2(water.sizeDelta.x, h); return; }
            water.DOSizeDelta(new Vector2(water.sizeDelta.x, h), 0.6f).SetDelay(0.35f).SetEase(Ease.OutQuad);
        }
    }
}
