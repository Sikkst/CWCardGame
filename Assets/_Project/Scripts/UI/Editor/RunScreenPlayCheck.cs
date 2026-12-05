#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using CardGamePrototype.Core;
using CardGamePrototype.Dungeon;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CardGamePrototype.UI.Editor
{
    /// <summary>Controlled-fixture Play Mode smoke test through the real scene callbacks.</summary>
    [InitializeOnLoad]
    public static class RunScreenPlayCheck
    {
        private const string Key = "RunScreenPlayCheck.";
        private static int _stage, _price, _gold, _cards, _completed;
        private static double _deadline;
        private static RunFlowController _flow;
        private static RunState _expected;
        private static ShopOffer _offer;
        private static GameAudio _audio;
        private static AudioSource _music;
        private static int _musicSample;
        static RunScreenPlayCheck() { if (SessionState.GetBool(Key + "Active", false)) Register(); }
        private static void Register() { _deadline = EditorApplication.timeSinceStartup + 100; EditorApplication.update -= Tick; EditorApplication.update += Tick; }
        public static void Run()
        {
            if (!Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Use an isolated batch Editor.");
            SessionState.SetBool(Key + "Active", true); SessionState.SetString(Key + "Result", "");
            _stage = 0; Register(); EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity"); EditorApplication.EnterPlaymode();
        }
        private static Canvas View(string name) => UnityEngine.Object.FindObjectsByType<Canvas>().FirstOrDefault(c => c.name == name);
        private static Button Button(Canvas canvas, string name) => canvas.GetComponentsInChildren<Button>().Single(b => b.name == name);
        private static void Check(bool value, string text) { if (!value) throw new InvalidOperationException("Journey stage " + _stage + ": " + text); }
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
                Check(UnityEngine.Object.FindAnyObjectByType<SceneFailureHandler>() == null, "no critical error");
                Canvas canvas;
                switch (_stage)
                {
                    case 0:
                        _flow = UnityEngine.Object.FindAnyObjectByType<RunFlowController>();
                        if (_flow == null) return;
                        _flow.StartNewRun(); _stage = 1; break;
                    case 1:
                        canvas = View("Dungeon Canvas"); if (canvas == null) return;
                        Check(canvas.GetComponentsInChildren<Button>().All(b => b.name != "Main Menu" && b.name != "End Run"), "active route has no menu exit");
                        _audio = _flow.GetComponent<GameAudio>();
                        Check(_audio != null && _audio.Theme == MusicTheme.Journey, "journey music owned by persistent run");
                        Check(Enumerable.Range(1, 10).All(i => canvas.transform.Find("Room Route/Room " + i) != null), "ten room nodes");
                        RunScreenValidation.Fixture(_flow, DungeonRoomType.Shop); SceneManager.LoadScene(RunFlowController.DungeonScene); _stage = 2; break;
                    case 2:
                        canvas = View("Shop Canvas"); if (canvas == null) return;
                        Check(canvas.GetComponentsInChildren<Button>().All(b => b.name != "Main Menu" && b.name != "End Run"), "shop has no menu exit");
                        Check(_flow.GetComponent<GameAudio>() == _audio, "shop reuses journey audio");
                        _music = _audio.GetComponents<AudioSource>().Single(s => s.loop && s.isPlaying && s.clip.name == "JourneyTheme");
                        _musicSample = _music.timeSamples;
                        _offer = _flow.CurrentShop.Offers.First(o => o.Type == ShopProductType.Card);
                        int index = _flow.CurrentShop.Offers.ToList().IndexOf(_offer);
                        _gold = _flow.CurrentRun.Gold; _cards = _flow.CurrentRun.Deck.Count; _price = _offer.Price;
                        Check(Button(canvas, "Shop Offer " + index).interactable, "eligible offer enabled");
                        Button(canvas, "Shop Offer " + index).onClick.Invoke(); _stage = 3; break;
                    case 3:
                        canvas = View("Shop Canvas");
                        if (canvas == null || !canvas.GetComponentsInChildren<Text>().Any(t => t.text == "ПРОДАНО")) return;
                        Check(_flow.CurrentRun.Gold == _gold - _price && _flow.CurrentRun.Deck.Count == _cards + 1, "purchase survives scene reload");
                        Check(_flow.GetComponent<GameAudio>() == _audio && _music.isPlaying && _music.timeSamples >= _musicSample
                            && (_audio.EffectsVolume <= 0 || _audio.LastSound == GameSound.Gold),
                            "shop refresh preserves music position and plays successful purchase cue");
                        Check(!_flow.BuyShopOffer(_flow.CurrentRun.Dungeon.CurrentRoom, _offer) && _flow.CurrentRun.Gold == _gold - _price, "sold item cannot charge again");
                        RunScreenValidation.Fixture(_flow, DungeonRoomType.Event); SceneManager.LoadScene(RunFlowController.DungeonScene); _stage = 4; break;
                    case 4:
                        canvas = View("Event Canvas"); if (canvas == null) return;
                        Check(canvas.GetComponentsInChildren<Button>().All(b => b.name != "Main Menu" && b.name != "End Run"), "living event has no menu exit");
                        var room = _flow.CurrentRun.Dungeon.CurrentRoom;
                        int choice = room.Event.Choices.ToList().FindIndex(c => !c.IsSafeExit && EventResolver.CanChoose(_flow.CurrentRun, c, out _));
                        if (choice < 0) choice = room.Event.Choices.ToList().FindIndex(c => c.IsSafeExit);
                        _expected = (RunState)typeof(RunState).GetMethod("CreatePreview", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(_flow.CurrentRun, null);
                        _completed = _flow.CurrentRun.Dungeon.CompletedRoomCount;
                        Check(EventResolver.TryApply(_expected, room.Event.Choices[choice], out _), "expected event outcome");
                        Button(canvas, "Event Choice " + choice).onClick.Invoke(); _stage = 5; break;
                    case 5:
                        canvas = View("Event Canvas"); if (canvas == null || !canvas.GetComponentsInChildren<Button>().Any(b => b.name == "Continue")) return;
                        Check(_flow.CurrentRun.Gold == _expected.Gold && _flow.CurrentRun.Health == _expected.Health && _flow.CurrentRun.Deck.Count == _expected.Deck.Count
                            && _flow.CurrentRun.Pacts.Count == _expected.Pacts.Count, "event applies once and renders result");
                        Check(canvas.GetComponentsInChildren<Button>().All(b => !b.name.StartsWith("Event Choice")), "choices replaced after resolution");
                        Button(canvas, "Continue").onClick.Invoke(); _stage = 6; break;
                    case 6:
                        canvas = View("Dungeon Canvas"); if (canvas == null) return;
                        Check(_flow.CurrentRun.Dungeon.CompletedRoomCount == _completed + 1, "continue advances one room");
                        Check(canvas.GetComponentsInChildren<Button>().All(b => b.name != "Main Menu" && b.name != "End Run"), "continuation does not restore a menu exit");
                        var progress = _flow.CurrentRun.Dungeon;
                        while (progress.CurrentRoom != null) { progress.TryEnterRoom(progress.CurrentRoom); progress.TryCompleteRoom(progress.CurrentRoom); }
                        SceneManager.LoadScene(RunFlowController.DungeonScene); _stage = 7; break;
                    case 7:
                        canvas = View("Dungeon Canvas");
                        if (canvas == null || !canvas.GetComponentsInChildren<Button>().Any(b => b.name == "End Run")) return;
                        Check(_flow.CurrentRun.IsVictorious, "completed run has a terminal exit");
                        Button(canvas, "End Run").onClick.Invoke(); _stage = 8; break;
                    case 8:
                        if (SceneManager.GetActiveScene().name != RunFlowController.MainMenuScene || View("Main Menu Canvas") == null) return;
                        SessionState.SetString(Key + "Result", "PASS: real Play Mode; no menu exits on active route, shop or living event; purchase and event continuation work; completed run retains terminal exit to menu. Controlled fixtures skip unrelated battles.");
                        EditorApplication.ExitPlaymode(); break;
                }
            }
            catch (Exception exception)
            {
                Debug.LogException(exception); SessionState.SetString(Key + "Result", "FAIL: " + exception);
                if (Application.isPlaying) EditorApplication.ExitPlaymode(); else Finish("FAIL: " + exception);
            }
        }
        private static void Finish(string result)
        {
            SessionState.SetBool(Key + "Active", false); EditorApplication.update -= Tick;
            Directory.CreateDirectory("Logs/Presentation"); File.WriteAllText("Logs/Presentation/journey-playmode.txt", result);
            Debug.Log(result); EditorApplication.Exit(result.StartsWith("PASS:") ? 0 : 1);
        }
    }
}
#endif
