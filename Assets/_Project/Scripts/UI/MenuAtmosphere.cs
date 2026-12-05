using System.Collections;
using UnityEngine;

namespace CardGamePrototype.UI
{
    /// <summary>Scene-local audio, saved volume preferences and a quiet entrance for menu presentation.</summary>
    public sealed class MenuAtmosphere : MonoBehaviour
    {
        public const string AmbienceKey = "Presentation.AmbienceVolume";
        public const string EffectsKey = "Presentation.EffectsVolume";
        private AudioSource _ambience;
        private AudioSource _effects;
        private AudioClip _hover;
        private AudioClip _click;
        private float _fade;
        private float _lastHover = -1;

        public float AmbienceVolume { get; private set; }
        public float EffectsVolume { get; private set; }

        private void Awake() => Initialize();

        /// <summary>Initializes once, including when the menu is built by an Editor preview.</summary>
        public void Initialize()
        {
            if (_ambience != null) return;
            AmbienceVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(AmbienceKey, 0.35f));
            EffectsVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(EffectsKey, 0.5f));
            _ambience = gameObject.AddComponent<AudioSource>();
            _ambience.playOnAwake = false; _ambience.loop = true; _ambience.spatialBlend = 0;
            _ambience.clip = Resources.Load<AudioClip>("Presentation/Audio/MenuTheme");
            _effects = gameObject.AddComponent<AudioSource>();
            _effects.playOnAwake = false; _effects.spatialBlend = 0;
            _hover = Resources.Load<AudioClip>("Presentation/UiHover");
            _click = Resources.Load<AudioClip>("Presentation/UiClick");
            _ambience.volume = 0;
        }

        private void OnEnable()
        {
            if (!Application.isPlaying) return;
            if (_ambience != null && _ambience.clip != null) _ambience.Play();
            StartCoroutine(FadeIn());
        }

        private IEnumerator FadeIn()
        {
            _fade = 0;
            while (_fade < 1)
            {
                _fade = Mathf.Min(1, _fade + Time.unscaledDeltaTime / 1.2f);
                _ambience.volume = AmbienceVolume * _fade;
                yield return null;
            }
        }

        private void OnDisable()
        {
            StopAllCoroutines();
            if (_ambience != null) _ambience.Stop();
            if (_effects != null) _effects.Stop();
        }

        public void SetAmbienceVolume(float value)
        {
            if (!Application.isPlaying) return;
            AmbienceVolume = Mathf.Clamp01(value);
            if (_ambience != null) _ambience.volume = AmbienceVolume * _fade;
            PlayerPrefs.SetFloat(AmbienceKey, AmbienceVolume);
        }

        public void SetEffectsVolume(float value)
        {
            if (!Application.isPlaying) return;
            EffectsVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(EffectsKey, EffectsVolume);
        }

        public void PlayHover()
        {
            if (!Application.isPlaying || Time.unscaledTime - _lastHover < 0.08f) return;
            _lastHover = Time.unscaledTime;
            if (_hover != null) _effects.PlayOneShot(_hover, EffectsVolume);
        }

        public void PlayClick()
        {
            if (Application.isPlaying && _click != null) _effects.PlayOneShot(_click, EffectsVolume);
        }
    }
}
