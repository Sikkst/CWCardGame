#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using CardGamePrototype.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CardGamePrototype.UI.Editor
{
    /// <summary>Batch-only Play Mode smoke test of menu animation, audio lifecycle and scene transitions.</summary>
    [InitializeOnLoad]
    public static class MenuPresentationPlayCheck
    {
        private const string Prefix = "MenuPresentationPlayCheck.";
        private const string AmbienceKey = "Presentation.AmbienceVolume";
        private const string EffectsKey = "Presentation.EffectsVolume";
        private static int _stage;
        private static double _next;
        private static double _deadline;
        private static MenuAtmosphere _audio;
        private static Button _hovered;

        static MenuPresentationPlayCheck()
        {
            if (!SessionState.GetBool(Prefix + "Active", false)) return;
            _deadline = EditorApplication.timeSinceStartup + 90;
            EditorApplication.update += Tick;
        }

        public static void Run()
        {
            if (!Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("This smoke test requires an isolated Editor batch process.");
            Snapshot("Ambience", AmbienceKey, .35f);
            Snapshot("Effects", EffectsKey, .5f);
            SessionState.SetBool(Prefix + "Active", true);
            SessionState.SetString(Prefix + "Result", "");
            _stage = 0;
            _deadline = EditorApplication.timeSinceStartup + 90;
            // The project can disable domain reload: register here as well as in the static constructor.
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
            EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity");
            EditorApplication.EnterPlaymode();
        }

        private static void Snapshot(string name, string key, float fallback)
        {
            SessionState.SetBool(Prefix + name + "Exists", PlayerPrefs.HasKey(key));
            SessionState.SetFloat(Prefix + name + "Value", PlayerPrefs.GetFloat(key, fallback));
        }

        private static Button Button(string name) => UnityEngine.Object.FindObjectsByType<Button>(FindObjectsInactive.Include)
            .Single(b => b.name == name && b.gameObject.scene.name == "MainMenu");

        private static void Check(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException("Play Mode presentation: " + message);
        }

        private static void Tick()
        {
            try
            {
                string result = SessionState.GetString(Prefix + "Result", "");
                if (!Application.isPlaying)
                {
                    if (result.Length > 0) { Finish(result); return; }
                    if (EditorApplication.timeSinceStartup > _deadline) Finish("FAIL: Play Mode did not start.");
                    return;
                }
                if (EditorApplication.timeSinceStartup > _deadline) throw new TimeoutException("Menu smoke test timed out.");
                if (EditorApplication.timeSinceStartup < _next) return;
                Check(UnityEngine.Object.FindAnyObjectByType<SceneFailureHandler>() == null, "no critical error screen");
                switch (_stage)
                {
                    case 0:
                        _audio = UnityEngine.Object.FindAnyObjectByType<MenuAtmosphere>();
                        Check(_audio != null, "menu audio exists");
                        _next = EditorApplication.timeSinceStartup + 1.5;
                        _stage = 1; break;
                    case 1:
                        Check(_audio.GetComponents<AudioSource>().Any(s => s.loop && s.isPlaying), "ambience is playing");
                        Check(Button("Start Run").GetComponentInParent<CanvasGroup>().alpha > .99f, "menu fade completed");
                        var sliders = _audio.GetComponentsInChildren<Slider>();
                        Check(sliders.Length == 2, "volume controls exist");
                        Check(Mathf.Approximately(_audio.AmbienceVolume,
                            SessionState.GetFloat(Prefix + "AmbienceValue", .35f)), "saved ambience volume loaded");
                        Check(Mathf.Approximately(sliders[0].value, _audio.AmbienceVolume), "ambience slider matches volume");
                        float old = _audio.AmbienceVolume;
                        sliders[0].value = 0;
                        Check(_audio.AmbienceVolume == 0, "ambience can be muted");
                        sliders[0].value = old;
                        old = _audio.EffectsVolume;
                        sliders[1].value = .2f;
                        Check(Mathf.Approximately(_audio.EffectsVolume, .2f), "effects volume responds");
                        sliders[1].value = old;
                        _hovered = Button("Choose Deck");
                        _hovered.GetComponent<MenuButtonFeedback>().OnPointerEnter(new PointerEventData(EventSystem.current));
                        _next = EditorApplication.timeSinceStartup + .2;
                        _stage = 2; break;
                    case 2:
                        Check(_hovered.transform.localScale.x > 1.005f, "hover animation completed");
                        _hovered.GetComponent<MenuButtonFeedback>().OnPointerExit(new PointerEventData(EventSystem.current));
                        _hovered.onClick.Invoke();
                        var flow = UnityEngine.Object.FindAnyObjectByType<RunFlowController>();
                        string initial = flow.StartingDeck.DisplayName;
                        Button("Next Deck").onClick.Invoke();
                        Check(flow.StartingDeck.DisplayName != initial, "deck selection changed");
                        Button("Confirm Deck").onClick.Invoke();
                        Check(Button("Start Run").isActiveAndEnabled, "menu restored");
                        Button("Balance Card").onClick.Invoke();
                        _next = EditorApplication.timeSinceStartup + .5;
                        _stage = 3; break;
                    case 3:
                        Check(SceneManager.GetSceneByName("CardBalance").isLoaded, "balancing scene opened");
                        Check(!_audio.gameObject.activeInHierarchy, "menu hidden behind tool");
                        Check(_audio.GetComponents<AudioSource>().All(s => !s.isPlaying), "hidden menu audio stopped");
                        SceneManager.UnloadSceneAsync("CardBalance");
                        _next = EditorApplication.timeSinceStartup + 1.6;
                        _stage = 4; break;
                    case 4:
                        Check(!SceneManager.GetSceneByName("CardBalance").isLoaded, "tool closed");
                        Check(_audio.gameObject.activeInHierarchy, "menu reactivated");
                        Check(_audio.GetComponents<AudioSource>().Any(s => s.loop && s.isPlaying), "ambience resumed once");
                        Check(_audio.GetComponents<AudioSource>().Count(s => s.loop) == 1, "one ambience source");
                        Button("Start Run").onClick.Invoke();
                        _next = EditorApplication.timeSinceStartup + .5;
                        _stage = 5; break;
                    case 5:
                        Check(SceneManager.GetSceneByName("Dungeon").isLoaded, "run entered dungeon");
                        var active = UnityEngine.Object.FindAnyObjectByType<RunFlowController>();
                        Check(active != null && active.CurrentRun != null, "run state created");
                        Check(active.CurrentRun.Dungeon.TotalRoomCount == 10, "existing ten-room structure retained");
                        SessionState.SetString(Prefix + "Result", "PASS: menu fade, hover animation, audio playback state, " +
                            "independent volume callbacks, deck selection, balancing scene open/close, ambience suspend/resume, new run to dungeon. " +
                            "Audibility was not assessed by this automated check.");
                        EditorApplication.ExitPlaymode(); break;
                }
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                SessionState.SetString(Prefix + "Result", "FAIL: " + exception);
                if (Application.isPlaying) EditorApplication.ExitPlaymode();
                else Finish("FAIL: " + exception);
            }
        }

        private static void Finish(string result)
        {
            foreach (var item in new[] { ("Ambience", AmbienceKey), ("Effects", EffectsKey) })
            {
                if (SessionState.GetBool(Prefix + item.Item1 + "Exists", false))
                    PlayerPrefs.SetFloat(item.Item2, SessionState.GetFloat(Prefix + item.Item1 + "Value", 0));
                else PlayerPrefs.DeleteKey(item.Item2);
            }
            PlayerPrefs.Save();
            Directory.CreateDirectory("Logs/Presentation");
            File.WriteAllText("Logs/Presentation/menu-playmode.txt", result + "\nVolume preferences restored after test.\n");
            SessionState.SetBool(Prefix + "Active", false);
            EditorApplication.update -= Tick;
            Debug.Log(result);
            EditorApplication.Exit(result.StartsWith("PASS:") ? 0 : 1);
        }
    }
}
#endif
