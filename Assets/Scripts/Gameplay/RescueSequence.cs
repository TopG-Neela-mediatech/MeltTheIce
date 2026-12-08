using System.Collections;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace tmkoc.melttheice
{
    /// <summary>
    /// The toy waiting in the ice arch behind a frozen door, and the rescue: the ice door melts away, the freed toy hops
    /// down into the play field and does its wind-up dance with a star burst. Levels 5 and 10 then show a medal.
    /// </summary>
    public class RescueSequence : MonoBehaviour
    {
        [SerializeField] private Image toy;
        [SerializeField] private RectTransform toyHome;
        [SerializeField] private RectTransform toyLanding;
        [Tooltip("The frozen door in front of the toy (melts on rescue).")]
        [SerializeField] private RectTransform gate;
        [Tooltip("Optional lock on the door.")]
        [SerializeField] private RectTransform lockIcon;
        [Tooltip("Indexed by ToyType.")]
        [SerializeField] private Sprite[] toySprites;
        [SerializeField] private Sprite penguinHappySprite;
        [SerializeField] private float toyHeight = 210f;

        [Header("Stars")]
        [SerializeField] private RectTransform starParent;
        [SerializeField] private Image starTemplate;

        [Header("Medal")]
        [SerializeField] private CanvasGroup medalPanel;
        [SerializeField] private RectTransform medal;
        [SerializeField] private RectTransform medalRays;
        [SerializeField] private RectTransform medalTitleRoot;
        [SerializeField] private TextMeshProUGUI medalTitle;

        private Vector2 gateHome, gateSize;
        private float gateAlpha = 1f;
        private bool gateHomeSet;
        private Graphic GateGraphic => gate.GetComponent<Graphic>();

        public Sprite ToySprite(ToyType type) => toySprites != null && (int)type < toySprites.Length ? toySprites[(int)type] : null;

        public void ResetScene(LevelData data)
        {
            if (!gateHomeSet) { gateHome = gate.anchoredPosition; gateSize = gate.sizeDelta; gateAlpha = GateGraphic != null ? GateGraphic.color.a : 1f; gateHomeSet = true; }
            toy.rectTransform.DOKill();
            gate.DOKill();
            gate.anchoredPosition = gateHome;
            gate.sizeDelta = gateSize;
            if (GateGraphic != null) { GateGraphic.DOKill(); Color c = GateGraphic.color; c.a = gateAlpha; GateGraphic.color = c; }
            gate.localScale = Vector3.one;
            gate.gameObject.SetActive(true);
            if (lockIcon != null) { lockIcon.DOKill(); lockIcon.gameObject.SetActive(true); lockIcon.localScale = Vector3.one; }

            toy.sprite = ToySprite(data.toy);
            SizeToy();
            toy.rectTransform.SetParent(toyHome, false);
            toy.rectTransform.anchoredPosition = Vector2.zero;
            toy.rectTransform.localScale = Vector3.one;
            toy.rectTransform.localRotation = Quaternion.identity;
            // Waiting idle: a gentle wobble, so the toy feels alive and safe.
            toy.rectTransform.DORotate(new Vector3(0f, 0f, 4f), 0.9f).From(new Vector3(0f, 0f, -4f)).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine);

            for (int i = starParent.childCount - 1; i >= 0; i--)
            {
                Transform c = starParent.GetChild(i);
                if (c != starTemplate.transform) { c.DOKill(); Destroy(c.gameObject); }
            }
            starTemplate.gameObject.SetActive(false);
            medalPanel.DOKill();
            medalPanel.gameObject.SetActive(false);
        }

        private void SizeToy()
        {
            Sprite s = toy.sprite;
            float aspect = s != null ? s.rect.width / s.rect.height : 1f;
            float h = toyHeight, w = h * aspect;
            if (w > toyHeight * 1.45f) { w = toyHeight * 1.45f; h = w / aspect; }
            toy.rectTransform.sizeDelta = new Vector2(w, h);
            toy.preserveAspect = true;
        }

        public IEnumerator Play(ToyType type)
        {
            SoundManager sound = GameManager.Instance.SoundManager;
            toy.rectTransform.DOKill();
            toy.rectTransform.localRotation = Quaternion.identity;

            // The ice door melts: it slumps onto its base, spreads a little and fades.
            if (lockIcon != null) lockIcon.DOScale(0f, 0.3f).SetEase(Ease.InBack);
            sound.PlaySFX(SoundManager.SfxType.IceMelt);
            sound.PlaySFX(SoundManager.SfxType.Gate);
            gate.DOSizeDelta(new Vector2(gateSize.x * 1.06f, gateSize.y * 0.08f), 0.7f).SetEase(Ease.InQuad);
            gate.DOAnchorPosY(gateHome.y - gateSize.y * 0.46f, 0.7f).SetEase(Ease.InQuad);
            if (GateGraphic != null) GateGraphic.DOFade(0f, 0.7f).SetEase(Ease.InQuad);
            yield return new WaitForSeconds(0.75f);

            // The toy hops down into the workshop.
            RectTransform t = toy.rectTransform;
            Vector3 world = t.position;
            t.SetParent(toyLanding.parent, true);
            t.position = world;
            float line = sound.PlayRescue(type);
            Sequence hop = DOTween.Sequence();
            hop.Append(t.DOJumpAnchorPos(toyLanding.anchoredPosition, 160f, 1, 0.9f).SetEase(Ease.OutQuad));
            hop.Join(t.DOScale(1.35f, 0.9f));
            yield return hop.WaitForCompletion();

            if (type == ToyType.Penguin && penguinHappySprite != null) toy.sprite = penguinHappySprite;
            sound.PlaySFX(SoundManager.SfxType.Cheer);
            Burst(t.anchoredPosition, 14);
            // Wind-up dance.
            Sequence dance = DOTween.Sequence();
            dance.Append(t.DORotate(new Vector3(0, 0, 12f), 0.18f));
            dance.Append(t.DORotate(new Vector3(0, 0, -12f), 0.36f));
            dance.Append(t.DORotate(Vector3.zero, 0.18f));
            dance.Join(t.DOPunchScale(Vector3.one * 0.15f, 0.4f, 4));
            dance.SetLoops(2);
            yield return dance.WaitForCompletion();

            float wait = Mathf.Max(0.8f, line - 1.6f);
            yield return new WaitForSeconds(Mathf.Min(wait, 5f));
        }

        private void Burst(Vector2 at, int count)
        {
            for (int i = 0; i < count; i++)
            {
                Image s = Instantiate(starTemplate, starParent);
                s.gameObject.SetActive(true);
                RectTransform rt = s.rectTransform;
                rt.anchoredPosition = at;
                rt.localScale = Vector3.one * Random.Range(0.6f, 1.2f);
                float a = i * Mathf.PI * 2f / count + Random.Range(-0.2f, 0.2f);
                Vector2 to = at + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Random.Range(200f, 320f);
                rt.DOAnchorPos(to, 0.8f).SetEase(Ease.OutCubic);
                rt.DORotate(new Vector3(0, 0, Random.Range(-360f, 360f)), 0.8f, RotateMode.FastBeyond360);
                s.DOFade(0f, 0.4f).SetDelay(0.5f).OnComplete(() => { if (s != null) Destroy(s.gameObject); });
            }
        }

        public IEnumerator ShowMedal(string title, bool final)
        {
            medalPanel.gameObject.SetActive(true);
            medalPanel.alpha = 0f;
            medalTitle.text = title;
            medal.localScale = Vector3.zero;
            medalTitleRoot.localScale = Vector3.zero;
            medalPanel.DOFade(1f, 0.35f);
            medalRays.DORotate(new Vector3(0, 0, -360f), 10f, RotateMode.FastBeyond360).SetLoops(-1).SetEase(Ease.Linear);
            medal.DOScale(1f, 0.6f).SetEase(Ease.OutBack).SetDelay(0.2f);
            medalTitleRoot.DOScale(1f, 0.45f).SetEase(Ease.OutBack).SetDelay(0.6f);
            GameManager.Instance.SoundManager.PlaySFX(SoundManager.SfxType.Cheer);
            float line = GameManager.Instance.SoundManager.PlayMedal(final);
            yield return new WaitForSeconds(Mathf.Clamp(line, 2.8f, 6f));
            medalPanel.DOFade(0f, 0.35f);
            yield return new WaitForSeconds(0.4f);
            medalRays.DOKill();
            medalPanel.gameObject.SetActive(false);
        }
    }
}
