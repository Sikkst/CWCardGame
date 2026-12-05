using System;
using System.Collections;
using CardGamePrototype.Battle;
using CardGamePrototype.Cards;
using UnityEngine;

namespace CardGamePrototype.UI
{
    public enum MusicTheme { Journey, Battle, Boss }
    public enum GameSound { Physical, Spell, Summon, Attack, Damage, Block, Heal, Draw, Discard, Death, Gold, Reward, Pact, Victory, Defeat }

    /// <summary>Presentation audio owned by the existing run object, or by a standalone scene. Never executes rules.</summary>
    public sealed class GameAudio : MonoBehaviour
    {
        private const int VoiceLimit = 6;
        private readonly AudioSource[] _music = new AudioSource[2];
        private readonly AudioSource[] _voices = new AudioSource[VoiceLimit];
        private readonly float[] _voiceStart = new float[VoiceLimit];
        private readonly float[] _lastSound = new float[Enum.GetValues(typeof(GameSound)).Length];
        private AudioClip[] _clips;
        private AudioClip[] _themes;
        private Coroutine _transition;
        private Coroutine _goldCue;
        private int _activeMusic;
        private bool _initialized;
        private bool _finished;
        public MusicTheme Theme { get; private set; }
        public GameSound? LastSound { get; private set; }
        public int PlayedSoundCount { get; private set; }
        public int ActiveVoiceCount { get { int count = 0; foreach (var voice in _voices) if (voice != null && voice.isPlaying) count++; return count; } }
        public float MusicVolume => Mathf.Clamp01(PlayerPrefs.GetFloat(MenuAtmosphere.AmbienceKey, .35f));
        public float EffectsVolume => Mathf.Clamp01(PlayerPrefs.GetFloat(MenuAtmosphere.EffectsKey, .5f));

        /// <summary>Reuses the run's component so room refreshes do not restart its theme. Editor previews stay silent.</summary>
        public static GameAudio Attach(GameObject owner, MusicTheme theme)
        {
            if (!Application.isPlaying) return null;
            GameAudio audio = owner.GetComponent<GameAudio>();
            if (audio == null) audio = owner.AddComponent<GameAudio>();
            audio.Initialize(); audio.SetTheme(theme); return audio;
        }

        private AudioSource Source(bool loop, int priority)
        {
            AudioSource source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false; source.loop = loop; source.spatialBlend = 0; source.priority = priority;
            source.volume = 0; return source;
        }

        private static AudioClip Load(string name)
        {
            AudioClip clip = Resources.Load<AudioClip>("Presentation/Audio/" + name);
            if (clip == null) throw new InvalidOperationException("Missing presentation audio: " + name);
            return clip;
        }

        private void Initialize()
        {
            if (_initialized) return;
            _themes = new[] { Load("JourneyTheme"), Load("BattleTheme"), Load("BossTheme") };
            _clips = new AudioClip[_lastSound.Length];
            for (int i = 0; i < _clips.Length; i++) { _clips[i] = Load(((GameSound)i).ToString()); _lastSound[i] = -100; }
            for (int i = 0; i < _music.Length; i++) _music[i] = Source(true, 64);
            for (int i = 0; i < _voices.Length; i++) _voices[i] = Source(false, 128);
            _initialized = true;
        }

        public void BeginBattle(bool boss)
        {
            _finished = false;
            StopEffects();
            if (_goldCue != null) { StopCoroutine(_goldCue); _goldCue = null; }
            SetTheme(boss ? MusicTheme.Boss : MusicTheme.Battle);
        }

        public void SetTheme(MusicTheme theme)
        {
            if (!_initialized || !isActiveAndEnabled) return;
            AudioSource current = _music[_activeMusic];
            if (current.clip == _themes[(int)theme] && current.isPlaying) return;
            if (_transition != null) StopCoroutine(_transition);
            Theme = theme;
            int next = 1 - _activeMusic;
            _music[next].Stop(); _music[next].clip = _themes[(int)theme]; _music[next].volume = 0; _music[next].Play();
            _activeMusic = next;
            _transition = StartCoroutine(Crossfade(current, _music[next]));
        }

        private IEnumerator Crossfade(AudioSource previous, AudioSource next)
        {
            float start = previous.volume;
            for (float time = 0; time < .8f; time += Time.unscaledDeltaTime)
            {
                float blend = Mathf.SmoothStep(0, 1, time / .8f);
                previous.volume = start * (1 - blend); next.volume = MusicVolume * .8f * blend;
                yield return null;
            }
            previous.Stop(); previous.volume = 0; next.volume = MusicVolume * .8f; _transition = null;
        }

        /// <summary>Bounded voices and per-cue rate limiting keep group effects from producing an unbounded mix.</summary>
        public void Play(GameSound sound)
        {
            if (!_initialized || !isActiveAndEnabled || !Application.isPlaying) return;
            int index = (int)sound; float now = Time.unscaledTime;
            if (now - _lastSound[index] < .045f || EffectsVolume <= 0) return;
            _lastSound[index] = now;
            int selected = 0;
            for (int i = 0; i < _voices.Length; i++)
            {
                if (!_voices[i].isPlaying) { selected = i; break; }
                if (_voiceStart[i] < _voiceStart[selected]) selected = i;
            }
            AudioSource voice = _voices[selected]; voice.Stop(); voice.clip = _clips[index];
            voice.volume = EffectsVolume * .28f; voice.pitch = 1; voice.Play(); _voiceStart[selected] = now;
            LastSound = sound; PlayedSoundCount++;
        }

        public void PlayFeedback(BattleFeedbackEvent item)
        {
            switch (item.Kind)
            {
                case BattleFeedbackKind.CardPlayed:
                    Play(item.Card.Category == CardCategory.PhysicalAction ? GameSound.Physical
                        : item.Card.Category == CardCategory.Spell ? GameSound.Spell : GameSound.Draw); break;
                case BattleFeedbackKind.Attack: Play(GameSound.Attack); break;
                case BattleFeedbackKind.Damage:
                    if (item.HealthChange < 0) Play(GameSound.Damage); else if (item.BlockChange < 0) Play(GameSound.Block); break;
                case BattleFeedbackKind.Heal: if (item.HealthChange > 0) Play(GameSound.Heal); break;
                case BattleFeedbackKind.Block: if (item.BlockChange != 0) Play(GameSound.Block); break;
                case BattleFeedbackKind.Stats: Play(GameSound.Spell); break;
                case BattleFeedbackKind.Summon: Play(GameSound.Summon); break;
                case BattleFeedbackKind.Death: Play(GameSound.Death); break;
                case BattleFeedbackKind.Draw: Play(GameSound.Draw); break;
                case BattleFeedbackKind.Discard: Play(GameSound.Discard); break;
            }
        }

        /// <summary>Called after visible resolution. Duplicate refreshes cannot replay the victory or gold cue.</summary>
        public void EndBattle(bool won, int gold)
        {
            if (_finished) return;
            _finished = true; StopEffects();
            Play(won ? GameSound.Victory : GameSound.Defeat);
            SetTheme(MusicTheme.Journey);
            if (won && gold > 0) _goldCue = StartCoroutine(GoldAfterVictory());
        }

        private IEnumerator GoldAfterVictory()
        {
            yield return new WaitForSecondsRealtime(.65f); Play(GameSound.Gold); _goldCue = null;
        }

        public void StopEffects()
        {
            foreach (AudioSource voice in _voices) if (voice != null) voice.Stop();
        }

        private void OnDisable()
        {
            StopAllCoroutines(); _transition = _goldCue = null;
            foreach (AudioSource source in _music) if (source != null) source.Stop();
            StopEffects();
        }
    }
}
