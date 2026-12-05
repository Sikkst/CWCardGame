using System;
using CardGamePrototype.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CardGamePrototype.UI
{
    /// <summary>Scene-local failure boundary. A failed command is never retried against partially changed state.</summary>
    public sealed class SceneFailureHandler : MonoBehaviour
    {
        private Text _message;

        /// <summary>Executes a UI or initialization command unless this scene has already failed.</summary>
        public static void Execute(Scene scene, Action action)
        {
            if (!scene.IsValid() || Find(scene) != null) return;
            try { action(); }
            catch (Exception exception) { Show(scene, exception); }
        }

        private static SceneFailureHandler Find(Scene scene)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                var handler = root.GetComponent<SceneFailureHandler>();
                if (handler != null) return handler;
            }
            return null;
        }

        /// <summary>Logs the original exception, invalidates the run, and presents an isolated recovery screen.</summary>
        public static void Show(Scene scene, Exception exception)
        {
            if (Find(scene) != null) return;
            var go = new GameObject("Critical Error Handler");
            SceneManager.MoveGameObjectToScene(go, scene);
            var handler = go.AddComponent<SceneFailureHandler>();
            // Mark the scene failed before logging or building UI, including reentrant callbacks.
            Debug.LogException(exception);
            foreach (var audio in UnityEngine.Object.FindObjectsByType<GameAudio>()) audio.enabled = false;
            foreach (var audio in UnityEngine.Object.FindObjectsByType<MenuAtmosphere>()) audio.enabled = false;
            foreach (var flow in UnityEngine.Object.FindObjectsByType<RunFlowController>())
                flow.AbortRunAfterError();
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Selectable control in root.GetComponentsInChildren<Selectable>(true)) control.interactable = false;
                foreach (GraphicRaycaster raycaster in root.GetComponentsInChildren<GraphicRaycaster>(true)) raycaster.enabled = false;
            }
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            handler.CreateScreen(scene);
        }

        private void CreateScreen(Scene scene)
        {
            Canvas canvas = RuntimeUIFactory.CreateCanvas("Critical Error Canvas", new Color(0.07f, 0.035f, 0.06f));
            SceneManager.MoveGameObjectToScene(canvas.gameObject, scene);
            canvas.sortingOrder = short.MaxValue;
            _message = RuntimeUIFactory.CreateLabel("Error", "КРИТИЧНА ПОМИЛКА\n\nПродовження поточної дії небезпечне. Забіг скинуто без нагород.\nПоверніться до меню та розпочніть новий забіг.\n\nТехнічні подробиці записано в журнал Unity.",
                canvas.transform, new Vector2(0.5f, 0.6f), Vector2.zero, new Vector2(1500f, 400f), 32, TextAnchor.MiddleCenter);
            RecoveryButton("Menu", "ДО ГОЛОВНОГО МЕНЮ", canvas.transform, 0.37f, ReturnToMenu);
            RecoveryButton("Quit", "ВИЙТИ З ГРИ", canvas.transform, 0.67f, Quit);
            RuntimeUIFactory.EnsureEventSystem();
        }

        private static void RecoveryButton(string name, string label, Transform root, float x, UnityEngine.Events.UnityAction action)
        {
            Button button = RuntimeUIFactory.CreateButton(name, label, root, new Vector2(x, 0.30f), Vector2.zero,
                new Vector2(500f, 85f), action, new Color(0.40f, 0.23f, 0.35f), 27);
            // Recovery is the only allowed command after a failure; it handles its own errors.
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(action);
        }

        private void ReturnToMenu()
        {
            try
            {
                foreach (var flow in UnityEngine.Object.FindObjectsByType<RunFlowController>())
                {
                    flow.AbortRunAfterError();
                    // Disable immediately; Destroy is deferred until the end of the frame.
                    flow.gameObject.SetActive(false);
                    Destroy(flow.gameObject);
                }
                SceneManager.LoadScene(RunFlowController.MainMenuScene);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                _message.text = "Не вдалося відкрити головне меню.\nЗавершіть гру та перевірте журнал помилок.";
            }
        }

        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
