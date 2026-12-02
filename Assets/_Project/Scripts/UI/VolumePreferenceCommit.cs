using UnityEngine;
using UnityEngine.EventSystems;

namespace CardGamePrototype.UI
{
    /// <summary>Commits volume changes after mouse or keyboard interaction and on closing the control.</summary>
    public sealed class VolumePreferenceCommit : MonoBehaviour, IPointerUpHandler, IDeselectHandler
    {
        public void OnPointerUp(PointerEventData data) => PlayerPrefs.Save();
        public void OnDeselect(BaseEventData data) => PlayerPrefs.Save();
        private void OnDisable() { if (Application.isPlaying) PlayerPrefs.Save(); }
    }
}
