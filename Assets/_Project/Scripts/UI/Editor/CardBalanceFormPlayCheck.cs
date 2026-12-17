#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using CardGamePrototype.Battle;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace CardGamePrototype.UI.Editor
{
    /// <summary>Exercises the real form, coroutine cancellation, completion and stale-result invalidation.</summary>
    [InitializeOnLoad]
    public static class CardBalanceFormPlayCheck
    {
        private const string Key = "CardBalanceFormPlayCheck.";
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        private static int _stage;
        private static double _deadline;
        private static CardBalanceSceneController _controller;
        private static CardBalanceConfiguration _configuration;
        static CardBalanceFormPlayCheck() { if (SessionState.GetBool(Key + "Active", false)) Register(); }
        private static void Register()
        { _deadline = EditorApplication.timeSinceStartup + 120; EditorApplication.update -= Tick; EditorApplication.update += Tick; }
        public static void Run()
        {
            if (!Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Use an isolated batch Editor.");
            SessionState.SetBool(Key + "Active", true); SessionState.SetString(Key + "Result", "");
            _stage = 0; Register(); EditorSceneManager.OpenScene("Assets/Scenes/CardBalance.unity"); EditorApplication.EnterPlaymode();
        }
        private static T Get<T>(string name) => (T)typeof(CardBalanceSceneController).GetField(name, Private).GetValue(_controller);
        private static Button Button(string name) => UnityEngine.Object.FindObjectsByType<Canvas>()
            .Single(c => c.name == "Card Balance Canvas").GetComponentsInChildren<Button>().Single(b => b.name == name);
        private static void Check(bool value, string message)
        { if (!value) throw new InvalidOperationException("Balance form stage " + _stage + ": " + message); }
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
                Check(UnityEngine.Object.FindAnyObjectByType<SceneFailureHandler>() == null, "no critical scene failure");
                switch (_stage)
                {
                    case 0:
                        _controller = UnityEngine.Object.FindAnyObjectByType<CardBalanceSceneController>();
                        if (_controller == null) return;
                        _configuration = UnityEngine.Object.Instantiate(Resources.Load<CardBalanceConfiguration>("Prototype/Configuration/CardBalance"));
                        var serialized = new SerializedObject(_configuration);
                        serialized.FindProperty("_trainingSeeds").intValue = 3;
                        serialized.FindProperty("_validationSeeds").intValue = 3;
                        serialized.FindProperty("_candidateBudget").intValue = 12;
                        serialized.FindProperty("_searchRounds").intValue = 1;
                        serialized.ApplyModifiedPropertiesWithoutUndo();
                        typeof(CardBalanceSceneController).GetField("_configuration", Private).SetValue(_controller, _configuration);
                        var fields = Get<Dictionary<string, InputField>>("_fields");
                        fields["Cost"].text = "1"; fields["Damage"].text = "6";
                        Button("Run Balance").onClick.Invoke();
                        Check(Get<IEnumerator>("_work") != null && !Button("Run Balance").interactable
                            && Button("Cancel").interactable, "running form is locked and cancellable");
                        _stage = 1; break;
                    case 1:
                        Button("Cancel").onClick.Invoke();
                        Check(Get<IEnumerator>("_work") == null && Get<CardBalanceSaveData>("_savedResult") == null
                            && !Get<bool>("_hasReport") && Button("Run Balance").interactable
                            && !Button("Save Balance").interactable, "cancel releases work without a partial result");
                        Button("Run Balance").onClick.Invoke(); _stage = 2; break;
                    case 2:
                        if (Get<IEnumerator>("_work") != null) return;
                        var data = Get<CardBalanceSaveData>("_savedResult");
                        Check(data != null, "completed coroutine creates snapshot"); data.Validate();
                        Check(data.AlgorithmRevision == 3 && Get<Text>("_report").text == data.Report
                            && data.Report.StartsWith("ВИСНОВОК ЩОДО РЕКОМЕНДОВАНОЇ КАРТИ") && data.Report.Contains(data.Conclusion)
                            && Button("Save Balance").interactable && Button("Run Balance").interactable
                            && !Button("Cancel").interactable, "new diagnostic report and controls restored");
                        Check(data.Original.Cost == 1 && data.Original.Damage == 6, "form values reached the simulation");
                        Get<Dictionary<string, InputField>>("_fields")["Damage"].text = "7";
                        Check(Get<CardBalanceSaveData>("_savedResult") == null && !Button("Save Balance").interactable
                            && !Get<bool>("_hasReport"), "edited input invalidates old result");
                        UnityEngine.Object.Destroy(_configuration);
                        SessionState.SetString(Key + "Result", "PASS: actual Play Mode form; input binding, locked controls, cancellation, restart, time-sliced completion, revision-3 report, save availability, stale-result invalidation. No result written to the user's save directory.");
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
            Directory.CreateDirectory("Logs/BalanceV2"); File.WriteAllText("Logs/BalanceV2/form-playmode.txt", result);
            Debug.Log(result); EditorApplication.Exit(result.StartsWith("PASS:") ? 0 : 1);
        }
    }
}
#endif
