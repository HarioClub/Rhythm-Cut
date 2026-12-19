using UnityEngine.EventSystems;

namespace RhythmCut
{
    // Start on press, just as the original game did. A release after dragging
    // across the jacket must never trigger another action.
    public sealed class RhythmButton : UnityEngine.UI.Button
    {
        public override void OnPointerDown(PointerEventData data)
        {
            base.OnPointerDown(data);
            if (data.button == PointerEventData.InputButton.Left && IsActive() && IsInteractable())
                onClick.Invoke();
        }

        public override void OnPointerClick(PointerEventData data) { }
    }
}
