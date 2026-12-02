using System.Collections;
using UnityEngine;

namespace CardGamePrototype.UI
{
    /// <summary>Fades a newly opened menu without moving its hit targets or delaying input.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class MenuEntrance : MonoBehaviour
    {
        private void OnEnable()
        {
            if (Application.isPlaying) StartCoroutine(Reveal());
        }
        private IEnumerator Reveal()
        {
            CanvasGroup group = GetComponent<CanvasGroup>();
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / 0.4f)
            { group.alpha = Mathf.SmoothStep(0, 1, t); yield return null; }
            group.alpha = 1;
        }
        private void OnDisable()
        {
            StopAllCoroutines(); GetComponent<CanvasGroup>().alpha = 1;
        }
    }
}
