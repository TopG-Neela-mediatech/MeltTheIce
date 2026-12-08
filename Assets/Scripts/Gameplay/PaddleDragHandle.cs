using UnityEngine;
using UnityEngine.EventSystems;

namespace tmkoc.melttheice
{
    /// <summary>Invisible drag area over the lower field; forwards touches to the paddle.</summary>
    public class PaddleDragHandle : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler
    {
        [SerializeField] private PaddleController paddle;
        public void OnPointerDown(PointerEventData e) { paddle.PointerHeld = true; paddle.PointerAt(e); }
        public void OnPointerUp(PointerEventData e) => paddle.PointerHeld = false;
        public void OnDrag(PointerEventData e) => paddle.PointerAt(e);
    }
}
