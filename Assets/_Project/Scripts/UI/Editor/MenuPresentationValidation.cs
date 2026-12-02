#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using CardGamePrototype.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CardGamePrototype.UI.Editor
{
    /// <summary>Imports the new presentation assets and checks real menu wiring without changing saved scenes.</summary>
    public static class MenuPresentationValidation
    {
        private const string AssetsPath = "Assets/_Project/Resources/Presentation/";

        [MenuItem("Card Game/Validate Menu Presentation")]
        public static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Stop Play Mode before validating menu presentation.");
            ConfigureImports();
            Scene preview = EditorSceneManager.NewPreviewScene();
            GameObject owner = null;
            Canvas canvas = null;
            GameObject eventSystem = null;
            try
            {
                bool hadEventSystem = UnityEngine.Object.FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>() != null;
                Canvas[] existingCanvases = UnityEngine.Object.FindObjectsByType<Canvas>();
                owner = new GameObject("Menu Validation", typeof(RunFlowController));
                SceneManager.MoveGameObjectToScene(owner, preview);
                var menu = owner.AddComponent<MainMenuSceneController>();
                typeof(MainMenuSceneController).GetMethod("Initialize", BindingFlags.NonPublic | BindingFlags.Instance)
                    .Invoke(menu, null);
                canvas = UnityEngine.Object.FindObjectsByType<Canvas>()
                    .Single(c => c.name == "Main Menu Canvas" && !existingCanvases.Contains(c));
                SceneManager.MoveGameObjectToScene(canvas.gameObject, preview);
                if (!hadEventSystem)
                    eventSystem = UnityEngine.Object.FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>()?.gameObject;
                if (eventSystem != null)
                    SceneManager.MoveGameObjectToScene(eventSystem, preview);
                Require(Resources.Load<Texture2D>("Presentation/MenuBackdrop") != null, "Backdrop resource");
                foreach (string clip in new[] { "MenuDrone", "UiHover", "UiClick" })
                {
                    var audio = Resources.Load<AudioClip>("Presentation/" + clip);
                    Require(audio != null && audio.length > 0 && audio.channels == 2, clip + " audio resource");
                }
                Require(canvas.GetComponentsInChildren<Slider>(true).Length == 2, "Two independent volume controls");
                var atmosphere = canvas.GetComponent<MenuAtmosphere>();
                atmosphere.Initialize();
                var sliders = canvas.GetComponentsInChildren<Slider>(true);
                sliders[0].SetValueWithoutNotify(atmosphere.AmbienceVolume);
                sliders[1].SetValueWithoutNotify(atmosphere.EffectsVolume);

                var flow = owner.GetComponent<RunFlowController>();
                string initial = flow.StartingDeck.DisplayName;
                Button Find(string name) => canvas.GetComponentsInChildren<Button>(true).Single(b => b.name == name);
                Require(Find("Start Run").interactable, "Start button enabled");
                Require(Find("Start Run").image.color == Color.white, "Button color is not multiplied twice");
                foreach (Button button in canvas.GetComponentsInChildren<Button>(true))
                    Require(button.GetComponent<MenuButtonFeedback>() != null, button.name + " focus feedback");
                string output = Path.GetFullPath("Logs/Presentation");
                Directory.CreateDirectory(output);
                Render(canvas, preview, 1920, 1080, Path.Combine(output, "menu-1920.png"));
                Render(canvas, preview, 1280, 720, Path.Combine(output, "menu-1280.png"));
                Render(canvas, preview, 1024, 768, Path.Combine(output, "menu-4x3.png"));

                Find("Choose Deck").onClick.Invoke();
                Require(Find("Next Deck").gameObject.activeInHierarchy, "Deck selection opens");
                Find("Next Deck").onClick.Invoke();
                Require(flow.StartingDeck.DisplayName != initial, "Next deck updates actual selected template");
                Find("Previous Deck").onClick.Invoke();
                Require(flow.StartingDeck.DisplayName == initial, "Previous deck restores template");
                Render(canvas, preview, 1920, 1080, Path.Combine(output, "decks-1920.png"));
                Find("Confirm Deck").onClick.Invoke();
                Require(Find("Start Run").gameObject.activeInHierarchy, "Confirmation returns to menu");
                Require(flow.CurrentRun == null, "Presentation has not created or modified a run");
                Require(UnityEngine.Object.FindAnyObjectByType<SceneFailureHandler>() == null, "No initialization failure");
                File.WriteAllText(Path.Combine(output, "menu-validation.txt"),
                    "PASS: resources imported; stereo clips; separate volume controls; all menu buttons have focus feedback; " +
                    "deck next/previous/confirm; no run mutation. Rendered menu at 1920x1080,1280x720,1024x768 and deck preview.\n" +
                    "Editor Edit Mode validation. Audible playback and frame animations require Play Mode review.\n");
                Debug.Log("Menu presentation validation passed. Outputs: " + output);
            }
            finally
            {
                if (canvas != null) UnityEngine.Object.DestroyImmediate(canvas.gameObject);
                if (owner != null) UnityEngine.Object.DestroyImmediate(owner);
                if (eventSystem != null && eventSystem.scene == preview) UnityEngine.Object.DestroyImmediate(eventSystem);
                EditorSceneManager.ClosePreviewScene(preview);
            }
        }

        private static void Require(bool condition, string label)
        {
            if (!condition) throw new InvalidOperationException("Menu presentation check failed: " + label);
        }

        private static void ConfigureImports()
        {
            var texture = (TextureImporter)AssetImporter.GetAtPath(AssetsPath + "MenuBackdrop.png");
            texture.textureType = TextureImporterType.Default;
            texture.npotScale = TextureImporterNPOTScale.None;
            texture.mipmapEnabled = false; texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear; texture.maxTextureSize = 2048;
            texture.textureCompression = TextureImporterCompression.Uncompressed;
            texture.SaveAndReimport();
            foreach (string name in new[] { "MenuDrone", "UiHover", "UiClick" })
            {
                var importer = (AudioImporter)AssetImporter.GetAtPath(AssetsPath + name + ".wav");
                var settings = importer.defaultSampleSettings;
                settings.loadType = AudioClipLoadType.DecompressOnLoad;
                settings.compressionFormat = AudioCompressionFormat.PCM;
                importer.defaultSampleSettings = settings;
                importer.forceToMono = false; importer.SaveAndReimport();
            }
        }

        private static void Render(Canvas canvas, Scene scene, int width, int height, string path)
        {
            var cameraObject = new GameObject("Menu Preview Camera", typeof(Camera));
            SceneManager.MoveGameObjectToScene(cameraObject, scene);
            Camera camera = cameraObject.GetComponent<Camera>();
            camera.scene = scene;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = OccultTheme.Ink;
            camera.transform.position = new Vector3(0, 0, -10);
            camera.orthographic = true;
            var target = new RenderTexture(width, height, 24);
            RenderTexture previous = RenderTexture.active;
            CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
            try
            {
                canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera;
                canvas.planeDistance = 1;
                camera.targetTexture = target;
                // Match the actual runtime CanvasScaler formula for an offscreen target.
                scaler.enabled = false;
                canvas.scaleFactor = Mathf.Sqrt((width / 1920f) * (height / 1080f));
                foreach (Text label in canvas.GetComponentsInChildren<Text>())
                {
                    label.cachedTextGenerator.Invalidate();
                    label.SetAllDirty();
                }
                Canvas.ForceUpdateCanvases();
                var volume = canvas.GetComponent<MenuAtmosphere>();
                var sliders = canvas.GetComponentsInChildren<Slider>();
                if (sliders.Length == 2)
                {
                    sliders[0].SetValueWithoutNotify(volume.AmbienceVolume);
                    sliders[1].SetValueWithoutNotify(volume.EffectsVolume);
                }
                Canvas.ForceUpdateCanvases();
                camera.Render();
                RenderTexture.active = target;
                var image = new Texture2D(width, height, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0, 0, width, height), 0, 0); image.Apply();
                Color[] probe = image.GetPixels(0, 0, Mathf.Min(width, 500), Mathf.Min(height, 500));
                Require(probe.Any(pixel => (pixel - probe[0]).maxColorComponent > 0.05f), "Preview contains rendered graphics");
                File.WriteAllBytes(path, image.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(image);
            }
            finally
            {
                RenderTexture.active = previous; camera.targetTexture = null;
                canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.worldCamera = null;
                scaler.enabled = true;
                target.Release(); UnityEngine.Object.DestroyImmediate(target);
                UnityEngine.Object.DestroyImmediate(cameraObject);
            }
        }
    }
}
#endif
