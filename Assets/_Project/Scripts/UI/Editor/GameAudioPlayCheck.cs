#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using CardGamePrototype.Battle;
using CardGamePrototype.Cards;
using CardGamePrototype.Decks;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace CardGamePrototype.UI.Editor
{
    /// <summary>Actual Play Mode audio state and battle-UI integration checks; not a listening test.</summary>
    [InitializeOnLoad]
    public static class GameAudioPlayCheck
    {
        private const string Key = "GameAudioPlayCheck.";
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        private static int _stage, _played;
        private static double _deadline, _next;
        private static GameAudio _audio;
        private static BattleSceneController _controller;
        private static BattleModel _battle;
        private static CardDefinition _sequence, _finisher;
        static GameAudioPlayCheck() { if (SessionState.GetBool(Key + "Active", false)) Register(); }
        private static void Register() { _deadline = EditorApplication.timeSinceStartup + 100; EditorApplication.update -= Tick; EditorApplication.update += Tick; }
        private static void Snapshot(string key)
        {
            SessionState.SetBool(Key + key + ".Exists", PlayerPrefs.HasKey(key));
            SessionState.SetFloat(Key + key + ".Value", PlayerPrefs.GetFloat(key));
        }
        private static void Restore(string key)
        {
            if (SessionState.GetBool(Key + key + ".Exists", false)) PlayerPrefs.SetFloat(key, SessionState.GetFloat(Key + key + ".Value", 0));
            else PlayerPrefs.DeleteKey(key);
        }
        public static void Run()
        {
            if (!Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Use an isolated batch Editor.");
            Snapshot(MenuAtmosphere.AmbienceKey); Snapshot(MenuAtmosphere.EffectsKey);
            PlayerPrefs.SetFloat(MenuAtmosphere.AmbienceKey, .4f); PlayerPrefs.SetFloat(MenuAtmosphere.EffectsKey, .6f);
            SessionState.SetBool(Key + "Active", true); SessionState.SetString(Key + "Result", "");
            _stage = 0; Register(); EditorSceneManager.OpenScene("Assets/Scenes/Battle.unity"); EditorApplication.EnterPlaymode();
        }
        private static void Check(bool condition, string text) { if (!condition) throw new InvalidOperationException("Audio stage " + _stage + ": " + text); }
        private static Button Button(string name) => UnityEngine.Object.FindObjectsByType<Canvas>().Single(c => c.name == "Battle Canvas").GetComponentsInChildren<Button>().Single(b => b.name == name);
        private static AudioSource Music => _audio.GetComponents<AudioSource>().Single(s => s.loop && s.isPlaying && s.clip.name == _audio.Theme + "Theme");
        private static void Bind(CardDefinition card)
        {
            var deck = new RunDeck(new[] { card });
            _battle = new BattleModel(deck, new[] { Resources.Load<CreatureDefinition>("Prototype/Creatures/RootPilgrim") }, randomSeed: 1, playerHealth: 20) { RecordFeedback = true };
            typeof(BattleSceneController).GetField("_battle", Private).SetValue(_controller, _battle);
            typeof(BattleSceneController).GetProperty("CurrentRunDeck").GetSetMethod(true).Invoke(_controller, new object[] { deck });
            typeof(BattleSceneController).GetMethod("RefreshInterface", Private).Invoke(_controller, null);
        }
        private static void Cast(CardDefinition card)
        {
            Button(card.DisplayName).onClick.Invoke(); Button("Enemy Slot 0").onClick.Invoke();
        }
        private static void Tick()
        {
            try
            {
                string result = SessionState.GetString(Key + "Result", "");
                if (!Application.isPlaying)
                {
                    if (result.Length > 0) Finish(result);
                    else if (EditorApplication.timeSinceStartup > _deadline) Finish("FAIL: Play Mode did not start.");
                    return;
                }
                Check(EditorApplication.timeSinceStartup < _deadline, "timeout");
                if (EditorApplication.timeSinceStartup < _next) return;
                Check(UnityEngine.Object.FindAnyObjectByType<SceneFailureHandler>() == null, "no critical error");
                switch (_stage)
                {
                    case 0:
                        _audio = UnityEngine.Object.FindAnyObjectByType<GameAudio>(); if (_audio == null) return;
                        _controller = UnityEngine.Object.FindAnyObjectByType<BattleSceneController>();
                        Check(_audio.Theme == MusicTheme.Battle, "ordinary encounter selects battle theme");
                        Check(UnityEngine.Object.FindObjectsByType<AudioListener>().Length == 1, "one listener");
                        Time.timeScale = 0; _next = EditorApplication.timeSinceStartup + 1; _stage = 1; break;
                    case 1:
                        Check(Music.isPlaying && Mathf.Approximately(Music.volume, .32f), "music uses saved preference and fades while paused");
                        int count = _audio.PlayedSoundCount;
                        _audio.Play(GameSound.Attack); _audio.Play(GameSound.Attack);
                        Check(_audio.PlayedSoundCount == count + 1, "same-cue throttle");
                        foreach (GameSound sound in Enum.GetValues(typeof(GameSound))) _audio.Play(sound);
                        Check(_audio.ActiveVoiceCount <= 6 && _audio.GetComponents<AudioSource>().Length == 8, "bounded six voices and two music sources");
                        count = _audio.PlayedSoundCount; PlayerPrefs.SetFloat(MenuAtmosphere.EffectsKey, 0); _audio.Play(GameSound.Heal);
                        Check(_audio.PlayedSoundCount == count, "muted effects do not start");
                        PlayerPrefs.SetFloat(MenuAtmosphere.EffectsKey, .6f); _audio.StopEffects();
                        _audio.BeginBattle(true); _next = EditorApplication.timeSinceStartup + 1; _stage = 2; break;
                    case 2:
                        Check(_audio.Theme == MusicTheme.Boss && Music.clip.name == "BossTheme" && Mathf.Approximately(Music.volume, .32f), "boss crossfade completes");
                        AudioSource source = Music; int sample = source.timeSamples;
                        Check(ReferenceEquals(GameAudio.Attach(_audio.gameObject, MusicTheme.Boss), _audio) && Music == source && source.timeSamples >= sample,
                            "same theme reuses source without restarting");
                        _sequence = CardDefinition.CreateRuntime("audio_sequence", CardCategory.Spell, ContentRarity.Common, CardCostResource.Mana, 0, false,
                            new[] { new CardEffectDefinition(CardEffect.Damage, CardTarget.SelectedEnemy, 1), new CardEffectDefinition(CardEffect.Heal, CardTarget.Witch, 3),
                                new CardEffectDefinition(CardEffect.Block, CardTarget.Witch, 2) });
                        Bind(_sequence); _played = _audio.PlayedSoundCount; Cast(_sequence);
                        Check(_audio.LastSound == GameSound.Spell && _controller.IsPresenting, "spell cue starts with card animation");
                        Button("End Turn").onClick.Invoke(); _stage = 3; break;
                    case 3:
                        if (_controller.IsPresenting) return;
                        Check(_audio.PlayedSoundCount == _played + 4 && _audio.LastSound == GameSound.Block, "spell, damage, heal and block each emitted once in order");
                        Check(_battle.PlayerHealth == 23 && _battle.PlayerBlock == 2 && _battle.TurnNumber == 1, "audio and duplicate click do not change rules");
                        Button("End Turn").onClick.Invoke(); _stage = 4; break;
                    case 4:
                        if (_controller.IsPresenting) return;
                        Check(_audio.LastSound == GameSound.Draw && _battle.TurnNumber == 2, "enemy phase ends with new-hand cue");
                        _finisher = CardDefinition.CreateRuntime("audio_finish", CardCategory.Spell, ContentRarity.Common, CardCostResource.Mana, 0, false,
                            new[] { new CardEffectDefinition(CardEffect.Damage, CardTarget.SelectedEnemy, 100) });
                        Bind(_finisher); _audio.BeginBattle(false); Cast(_finisher); _stage = 5; break;
                    case 5:
                        if (_controller.IsPresenting) return;
                        Check(_battle.Outcome == BattleOutcome.PlayerWon && _audio.LastSound == GameSound.Victory && _audio.Theme == MusicTheme.Journey,
                            "victory cue waits for visible resolution and changes music");
                        _played = _audio.PlayedSoundCount;
                        typeof(BattleSceneController).GetMethod("ShowResult", Private).Invoke(_controller, new object[] { _battle.PlayCard(999) });
                        Check(_audio.PlayedSoundCount == _played, "refresh cannot repeat victory");
                        _next = EditorApplication.timeSinceStartup + .85; _stage = 6; break;
                    case 6:
                        Check(_audio.LastSound == GameSound.Gold && _audio.PlayedSoundCount == _played + 1, "gold cue once after victory");
                        Button("Skip Reward").onClick.Invoke();
                        Check(_audio.PlayedSoundCount == _played + 1, "skip does not replay gold");
                        _audio.enabled = false;
                        Check(_audio.GetComponents<AudioSource>().All(s => !s.isPlaying), "disable stops loops and effects");
                        Time.timeScale = 1;
                        SessionState.SetString(Key + "Result", "PASS: real Play Mode; battle/boss themes, unscaled crossfade, saved volume and mute, six-voice bound, same-theme reuse, UI-synchronized spell/damage/heal/block/draw, duplicate-input exclusion, victory after resolution, gold once, skip and audio cleanup. Preferences restored. This is an AudioSource state test, not subjective listening.");
                        EditorApplication.ExitPlaymode(); break;
                }
            }
            catch (Exception exception)
            {
                Debug.LogException(exception); SessionState.SetString(Key + "Result", "FAIL: " + exception); Time.timeScale = 1;
                if (Application.isPlaying) EditorApplication.ExitPlaymode(); else Finish("FAIL: " + exception);
            }
        }
        private static void Finish(string result)
        {
            SessionState.SetBool(Key + "Active", false); EditorApplication.update -= Tick;
            Restore(MenuAtmosphere.AmbienceKey); Restore(MenuAtmosphere.EffectsKey); PlayerPrefs.Save();
            if (_sequence != null) UnityEngine.Object.DestroyImmediate(_sequence);
            if (_finisher != null) UnityEngine.Object.DestroyImmediate(_finisher);
            Directory.CreateDirectory("Logs/Presentation"); File.WriteAllText("Logs/Presentation/game-audio-playmode.txt", result);
            Debug.Log(result); EditorApplication.Exit(result.StartsWith("PASS:") ? 0 : 1);
        }
    }
}
#endif
