#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using CardGamePrototype.Battle;
using CardGamePrototype.Cards;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CardGamePrototype.UI.Editor
{
    /// <summary>Isolated batch Play Mode check of inspection lifecycle, card targeting and the following turn.</summary>
    [InitializeOnLoad]
    public static class CardPresentationPlayCheck
    {
        private const string Key = "CardPresentationPlayCheck.";
        private static int _stage;
        private static double _next;
        private static double _deadline;
        private static BattleModel _battle;
        private static CardInspection _inspection;
        private static int _health;
        private static int _mana;

        static CardPresentationPlayCheck()
        {
            if (SessionState.GetBool(Key + "Active", false)) Register();
        }
        private static void Register()
        {
            _deadline = EditorApplication.timeSinceStartup + 90;
            EditorApplication.update -= Tick; EditorApplication.update += Tick;
        }
        public static void Run()
        {
            if (!Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Requires an isolated batch Editor process.");
            SessionState.SetBool(Key + "Active", true); SessionState.SetString(Key + "Result", "");
            _stage = 0; Register();
            EditorSceneManager.OpenScene("Assets/Scenes/Battle.unity");
            EditorApplication.EnterPlaymode();
        }
        private static void Check(bool value, string message) { if (!value) throw new InvalidOperationException(message); }
        private static Canvas Canvas => UnityEngine.Object.FindObjectsByType<Canvas>().Single(c => c.name == "Battle Canvas");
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
                Check(EditorApplication.timeSinceStartup < _deadline, "Play Mode presentation timeout");
                if (EditorApplication.timeSinceStartup < _next) return;
                Check(UnityEngine.Object.FindAnyObjectByType<SceneFailureHandler>() == null, "No critical error boundary");
                switch (_stage)
                {
                    case 0:
                        _battle = (BattleModel)typeof(BattleSceneController).GetField("_battle", BindingFlags.Instance | BindingFlags.NonPublic)
                            .GetValue(UnityEngine.Object.FindAnyObjectByType<BattleSceneController>());
                        _health = _battle.PlayerHealth; _mana = _battle.PlayerMana;
                        _inspection = Canvas.GetComponentsInChildren<CardInspection>().First(c => c.transform.parent.name == "Hand Content");
                        _inspection.OnPointerEnter(new PointerEventData(EventSystem.current));
                        Check(Canvas.transform.Find("Card Inspection") != null, "Hover creates inspection");
                        _next = EditorApplication.timeSinceStartup + .2; _stage = 1; break;
                    case 1:
                        Check(Canvas.transform.Find("Card Inspection").GetComponentsInChildren<Graphic>().All(g => !g.raycastTarget), "Inspection does not block input");
                        _inspection.OnPointerExit(new PointerEventData(EventSystem.current));
                        _next = EditorApplication.timeSinceStartup + .1; _stage = 2; break;
                    case 2:
                        Check(Canvas.transform.Find("Card Inspection") == null, "Deferred inspection destruction completed");
                        _inspection.OnSelect(new BaseEventData(EventSystem.current));
                        Check(Canvas.transform.Find("Card Inspection") != null, "Keyboard focus opens inspection");
                        _inspection.OnDeselect(new BaseEventData(EventSystem.current));
                        Check(_battle.PlayerHealth == _health && _battle.PlayerMana == _mana, "Inspection never spends resources");
                        var definition = _battle.Hand.First(c => c.Effects.All(e => e.Effect != CardEffect.Draw)
                            && !c.RequiresAllyTarget && c.Cost <= _battle.PlayerMana);
                        var card = Canvas.GetComponentsInChildren<Button>().First(b => b.transform.parent.name == "Hand Content"
                            && b.name == definition.DisplayName && b.interactable);
                        card.onClick.Invoke();
                        var target = Canvas.GetComponentsInChildren<Button>().FirstOrDefault(b => b.name.StartsWith("Enemy Slot") && b.interactable);
                        if (target != null) target.onClick.Invoke();
                        Check(_battle.Hand.Count == BattleModel.StartingHandSize - 1, "Existing UI command plays exactly one card");
                        _stage = 3; break;
                    case 3:
                        if (UnityEngine.Object.FindAnyObjectByType<BattleSceneController>().IsPresenting) return;
                        Canvas.GetComponentsInChildren<Button>().Single(b => b.name == "End Turn").onClick.Invoke();
                        _next = EditorApplication.timeSinceStartup + .2; _stage = 4; break;
                    case 4:
                        if (UnityEngine.Object.FindAnyObjectByType<BattleSceneController>().IsPresenting) return;
                        Check(_battle.TurnNumber == 2 && _battle.PlayerMana == _battle.PlayerMaxMana, "Next turn refreshes illustrated UI");
                        Check(Canvas.GetComponentsInChildren<CardInspection>().Count(c => c.transform.parent.name == "Hand Content") == _battle.Hand.Count,
                            "Every new hand card has an inspection view");
                        SessionState.SetString(Key + "Result", "PASS: real Play Mode; hover and keyboard inspection; deferred cleanup; " +
                            "no resource mutation from inspection; one card command and target selection; next turn; new hand presentation.");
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
            Directory.CreateDirectory("Logs/Presentation"); File.WriteAllText("Logs/Presentation/card-playmode.txt", result);
            Debug.Log(result); EditorApplication.Exit(result.StartsWith("PASS:") ? 0 : 1);
        }
    }
}
#endif
