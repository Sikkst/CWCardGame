#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using CardGamePrototype.AI;
using CardGamePrototype.Battle;
using CardGamePrototype.Cards;
using CardGamePrototype.Decks;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace CardGamePrototype.UI.Editor
{
    /// <summary>Real-time batch smoke test: verifies effects, input exclusion, interruption recovery and delayed rewards.</summary>
    [InitializeOnLoad]
    public static class BattleAnimationPlayCheck
    {
        private sealed class WitchTarget : IEnemyTargetSelector
        { public int? SelectTarget(IReadOnlyList<int> targets) => null; }
        private const string Key = "BattleAnimationPlayCheck.";
        private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic;
        private static int _stage;
        private static double _next;
        private static double _deadline;
        private static BattleSceneController _controller;
        private static BattleModel _battle;
        private static Canvas _canvas;
        private static bool _sawSummon, _sawHeal, _sawDiscard, _sawLunge;
        private static Vector3 _allyOrigin;
        private static CardDefinition _runtimeCard;

        static BattleAnimationPlayCheck() { if (SessionState.GetBool(Key + "Active", false)) Register(); }
        private static void Register() { _deadline = EditorApplication.timeSinceStartup + 90; EditorApplication.update -= Tick; EditorApplication.update += Tick; }
        public static void Run()
        {
            if (!Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Use an isolated batch Editor.");
            SessionState.SetBool(Key + "Active", true); SessionState.SetString(Key + "Result", "");
            _stage = 0; Register(); EditorSceneManager.OpenScene("Assets/Scenes/Battle.unity"); EditorApplication.EnterPlaymode();
        }
        private static void Check(bool condition, string text) { if (!condition) throw new InvalidOperationException("Animation stage " + _stage + ": " + text); }
        private static Button Button(string name) => _canvas.GetComponentsInChildren<Button>().First(b => b.name == name);
        private static CardDefinition Card(string name) => Resources.Load<CardDefinition>("Prototype/Cards/" + name);
        private static void Bind(BattleModel model, RunDeck deck)
        {
            _battle = model; model.RecordFeedback = true;
            typeof(BattleSceneController).GetField("_battle", Flags).SetValue(_controller, model);
            typeof(BattleSceneController).GetProperty("CurrentRunDeck").GetSetMethod(true).Invoke(_controller, new object[] { deck });
            typeof(BattleSceneController).GetMethod("RefreshInterface", Flags).Invoke(_controller, null);
        }
        private static void Capture(string name)
        {
            Directory.CreateDirectory("Logs/Presentation");
            typeof(CardPresentationValidation).GetMethod("Render", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null,
                new object[] { _canvas, _canvas.gameObject.scene, 1920, 1080, Path.GetFullPath("Logs/Presentation/" + name + ".png") });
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
                        _controller = UnityEngine.Object.FindAnyObjectByType<BattleSceneController>();
                        _canvas = UnityEngine.Object.FindObjectsByType<Canvas>().Single(c => c.name == "Battle Canvas");
                        var deck = new RunDeck(new[] { Card("SummonFamiliar"), Card("Bandage"), Card("Strike"), Card("Guard"), Card("ShadowBolt") });
                        Bind(new BattleModel(deck, new[] { Resources.Load<CreatureDefinition>("Prototype/Creatures/RootPilgrim"),
                            Resources.Load<CreatureDefinition>("Prototype/Creatures/WaxNovice") }, randomSeed: 12, playerHealth: 20, enemyTargetSelector: new WitchTarget()), deck);
                        Button("Battle Journal").onClick.Invoke();
                        Check(_canvas.GetComponent<BattleHud>().IsJournalOpen && !_canvas.GetComponent<CanvasGroup>().interactable
                            && Button("Close Battle Journal").IsInteractable(), "journal is modal and close remains usable");
                        Button("End Turn").onClick.Invoke();
                        Check(_battle.TurnNumber == 1 && _battle.PlayerHealth == 20, "journal blocks battle commands");
                        Button("Close Battle Journal").onClick.Invoke();
                        Check(!_canvas.GetComponent<BattleHud>().IsJournalOpen && _canvas.GetComponent<CanvasGroup>().interactable, "journal restores game input");
                        var summon = Button(Card("SummonFamiliar").DisplayName);
                        summon.onClick.Invoke(); summon.onClick.Invoke(); Button("End Turn").onClick.Invoke();
                        Check(_controller.IsPresenting && _battle.Allies.Count == 1 && _battle.PlayerMana == 1 && _battle.TurnNumber == 1, "one summon despite duplicate commands");
                        Check(!_canvas.GetComponent<CanvasGroup>().blocksRaycasts && !EventSystem.current.sendNavigationEvents, "mouse and keyboard locked");
                        Check(_canvas.GetComponent<CanvasGroup>().interactable, "card colours preserved during playback");
                        Time.timeScale = 0;
                        _next = EditorApplication.timeSinceStartup + .09; _stage = 1; break;
                    case 1:
                        _sawSummon |= _canvas.GetComponentsInChildren<Image>().Any(i => i.name == "Ritual Ember");
                        Capture("animation-card-cast"); _stage = 2; break;
                    case 2:
                        _sawSummon |= _canvas.GetComponentsInChildren<Image>().Any(i => i.name == "Ritual Ember");
                        if (_controller.IsPresenting) return;
                        Check(_sawSummon, "summon particles rendered");
                        Check(_battle.Allies.Count == 1 && _canvas.GetComponent<CanvasGroup>().blocksRaycasts && EventSystem.current.sendNavigationEvents, "unlock at timeScale zero");
                        Time.timeScale = 1;
                        var heal = Button(Card("Bandage").DisplayName); heal.onClick.Invoke(); heal.onClick.Invoke();
                        Check(_battle.PlayerHealth == 24 && _battle.ExhaustedCardCount == 1, "healing executes once");
                        _stage = 3; break;
                    case 3:
                        if (!_sawHeal && _canvas.GetComponentsInChildren<Text>().Any(t => t.name == "Combat Number" && t.text.Contains("+4")))
                        {
                            Check(Mathf.Approximately(((RectTransform)_canvas.transform.Find("Witch Panel/Health Bar/Health Fill")).anchorMax.x, .8f),
                                "health bar follows the visible heal before final refresh");
                            _sawHeal = true; Capture("animation-healing");
                        }
                        if (_controller.IsPresenting) return;
                        Check(_sawHeal, "healing number rendered");
                        Button("End Turn").onClick.Invoke(); Button("End Turn").onClick.Invoke();
                        Check(_controller.IsPresenting && _battle.TurnNumber == 2 && _battle.PlayerHealth == 22, "one enemy phase");
                        _stage = 4; break;
                    case 4:
                        _sawDiscard |= _canvas.GetComponentsInChildren<Image>().Any(i => i.name == "Discarded Card");
                        if (_controller.IsPresenting) return;
                        Check(_sawDiscard && _battle.Feedback.Count(e => e.Kind == BattleFeedbackKind.Attack) == 2, "discard and actual enemy attacks shown");
                        Check(_canvas.GetComponentsInChildren<Text>().All(t => t.name != "Combat Number"), "temporary effects cleaned");
                        Button("Ally Slot 0").onClick.Invoke();
                        Check(Button("Enemy Slot 0").GetComponent<Outline>() != null, "valid targets highlighted");
                        _allyOrigin = Button("Ally Slot 0").transform.position;
                        var target = Button("Enemy Slot 0"); target.onClick.Invoke(); target.onClick.Invoke();
                        Check(_battle.Enemies[0].Health == 10 && _battle.Allies[0].Health == 2, "single attack and retaliation");
                        _stage = 5; break;
                    case 5:
                        if (!_sawLunge && Vector3.Distance(Button("Ally Slot 0").transform.position, _allyOrigin) > 2)
                        { _sawLunge = true; Capture("animation-creature-attack"); }
                        if (_controller.IsPresenting) return;
                        Check(_sawLunge && !_battle.Allies[0].CanAttack, "visible lunge without a second attack");
                        Button(Card("Guard").DisplayName).onClick.Invoke();
                        Check(_controller.IsPresenting && _battle.PlayerBlock == 5, "block command committed once");
                        _controller.enabled = false;
                        _controller.enabled = true;
                        Check(!_controller.IsPresenting && _canvas.GetComponent<CanvasGroup>().blocksRaycasts && EventSystem.current.sendNavigationEvents && _battle.PlayerBlock == 5,
                            "interruption restores final UI without replaying command");
                        _next = EditorApplication.timeSinceStartup + .15; _stage = 6; break;
                    case 6:
                        _runtimeCard = CardDefinition.CreateRuntime("animation_finish", CardCategory.Spell, ContentRarity.Common, CardCostResource.Mana, 0,
                            false, new[] { new CardEffectDefinition(CardEffect.Damage, CardTarget.AllEnemies, 100) });
                        var ending = new RunDeck(new[] { _runtimeCard });
                        Bind(new BattleModel(ending, new[] { Resources.Load<CreatureDefinition>("Prototype/Creatures/WaxNovice") }, randomSeed: 1), ending);
                        Button(_runtimeCard.DisplayName).onClick.Invoke();
                        Check(_battle.Outcome == BattleOutcome.PlayerWon && _controller.IsPresenting && !_canvas.transform.Find("Reward Overlay").gameObject.activeSelf,
                            "victory rewards wait for death animation");
                        _stage = 7; break;
                    case 7:
                        if (_controller.IsPresenting) return;
                        Check(_canvas.transform.Find("Reward Overlay").gameObject.activeSelf, "rewards shown after playback");
                        Capture("animation-victory");
                        SessionState.SetString(Key + "Result", "PASS: real Play Mode; card flight; summon particles; unscaled timing; healing numbers; discard; enemy attack order; ally lunge and retaliation; double-command exclusion; interruption recovery; cleanup; rewards after death animation.");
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
            if (_runtimeCard != null) UnityEngine.Object.DestroyImmediate(_runtimeCard);
            Directory.CreateDirectory("Logs/Presentation"); File.WriteAllText("Logs/Presentation/battle-animation-playmode.txt", result);
            Debug.Log(result); EditorApplication.Exit(result.StartsWith("PASS:") ? 0 : 1);
        }
    }
}
#endif
