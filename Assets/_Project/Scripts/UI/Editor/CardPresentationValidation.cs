#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using CardGamePrototype.Battle;
using CardGamePrototype.Cards;
using CardGamePrototype.Decks;
using CardGamePrototype.Core;
using CardGamePrototype.Rewards;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CardGamePrototype.UI.Editor
{
    /// <summary>Connects catalog illustrations and exercises battle presentation in a disposable preview.</summary>
    public static class CardPresentationValidation
    {
        private const string ArtPath = "Assets/_Project/Art/CardIllustrations/";
        private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;

        [MenuItem("Card Game/Validate Card Presentation")]
        public static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode first.");
            foreach (string file in Directory.GetFiles("Assets/Data/Resources/Prototype/Cards", "*.asset"))
            {
                string name = Path.GetFileNameWithoutExtension(file);
                string artwork = name == "Strike" ? "RitualKnife" : name == "SummonFamiliar" ? "AshFamiliar"
                    : name == "SummonWisp" ? "WanderingWisp" : name;
                ConfigureSample("Cards/" + name, artwork);
            }
            foreach (string file in Directory.GetFiles("Assets/Data/Resources/Prototype/Creatures", "*.asset"))
            {
                string name = Path.GetFileNameWithoutExtension(file);
                ConfigureSample("Creatures/" + name, name.StartsWith("TestBoss") ? "MotherWick" : name);
            }
            PrototypeContent.Catalog.Validate();
            string output = Path.GetFullPath("Logs/Presentation");
            Directory.CreateDirectory(output);
            Scene preview = EditorSceneManager.NewPreviewScene();
            bool hadEvents = UnityEngine.Object.FindAnyObjectByType<EventSystem>() != null;
            GameObject events = null;
            Canvas gallery = null;
            Canvas battleCanvas = null;
            GameObject owner = null;
            try
            {
                var cards = new[] { Load<CardDefinition>("Cards/Strike"), Load<CardDefinition>("Cards/ShadowBolt"), Load<CardDefinition>("Cards/SummonFamiliar") };
                var wax = Load<CreatureDefinition>("Creatures/WaxNovice");
                var deck = new RunDeck(new[] { cards[0], cards[1], cards[2], Load<CardDefinition>("Cards/Guard"), Load<CardDefinition>("Cards/Bandage") });
                var model = new BattleModel(deck, Enumerable.Repeat(wax, 7), randomSeed: 12345);
                gallery = RuntimeUIFactory.CreateCanvas("Card Samples", OccultTheme.Ink);
                SceneManager.MoveGameObjectToScene(gallery.gameObject, preview);
                RuntimeUIFactory.CreateLabel("Title", "КАРТИ ТА ІСТОТИ • ПЕРШИЙ НАБІР", gallery.transform,
                    new Vector2(.5f, .94f), Vector2.zero, new Vector2(1700, 70), 38, TextAnchor.MiddleCenter).color = OccultTheme.Paper;
                for (int i = 0; i < cards.Length; i++)
                {
                    var panel = RuntimeUIFactory.CreatePanel("Sample " + i, gallery.transform, OccultTheme.Ink);
                    RectTransform rect = (RectTransform)panel.transform;
                    rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
                    rect.anchoredPosition = new Vector2(45 + i * 465, -170);
                    rect.sizeDelta = new Vector2(370, 650);
                    CardFaceView.BuildCard(rect, cards[i], true);
                }
                var creaturePanel = RuntimeUIFactory.CreatePanel("Enemy Sample", gallery.transform, OccultTheme.Ink);
                var creatureRect = (RectTransform)creaturePanel.transform;
                creatureRect.anchorMin = creatureRect.anchorMax = creatureRect.pivot = new Vector2(0, 1);
                creatureRect.anchoredPosition = new Vector2(1440, -170); creatureRect.sizeDelta = new Vector2(370, 650);
                CardFaceView.BuildCreatureDetails(creatureRect, model.Enemies[0], true);
                Render(gallery, preview, 1920, 1080, Path.Combine(output, "card-samples-1920.png"));
                foreach (Text rules in gallery.GetComponentsInChildren<Text>().Where(t => t.name == "Card Rules"))
                    Require(rules.preferredHeight <= rules.rectTransform.rect.height + 1, "Sample full description fits");
                foreach (CardDefinition definition in PrototypeContent.Catalog.Cards)
                {
                    var probe = RuntimeUIFactory.CreatePanel("Description Check", gallery.transform, OccultTheme.Ink);
                    ((RectTransform)probe.transform).sizeDelta = new Vector2(370, 650);
                    CardFaceView.BuildCard((RectTransform)probe.transform, definition, true);
                    Text rules = probe.GetComponentsInChildren<Text>().Single(t => t.name == "Card Rules");
                    Require(rules.preferredHeight <= 200, "Full description fits: " + definition.DisplayName);
                    UnityEngine.Object.DestroyImmediate(probe);
                }
                gallery.gameObject.SetActive(false);
                RenderCatalog(preview, output);

                Canvas[] before = UnityEngine.Object.FindObjectsByType<Canvas>();
                owner = new GameObject("Battle Presentation Check");
                SceneManager.MoveGameObjectToScene(owner, preview);
                var controller = owner.AddComponent<BattleSceneController>();
                typeof(BattleSceneController).GetMethod("Initialize", PrivateInstance).Invoke(controller, null);
                battleCanvas = UnityEngine.Object.FindObjectsByType<Canvas>().Single(c => c.name == "Battle Canvas" && !before.Contains(c));
                SceneManager.MoveGameObjectToScene(battleCanvas.gameObject, preview);
                if (!hadEvents)
                {
                    events = UnityEngine.Object.FindAnyObjectByType<EventSystem>()?.gameObject;
                    if (events != null) SceneManager.MoveGameObjectToScene(events, preview);
                }
                typeof(BattleSceneController).GetField("_battle", PrivateInstance).SetValue(controller, model);
                typeof(BattleSceneController).GetProperty("CurrentRunDeck").GetSetMethod(true).Invoke(controller, new object[] { deck });
                Refresh(controller);
                Require(battleCanvas.GetComponentsInChildren<CardInspection>().Length == 12, "Five hand cards and seven enemies support inspection");
                Render(battleCanvas, preview, 1920, 1080, Path.Combine(output, "battle-cards-1920.png"));
                Render(battleCanvas, preview, 1280, 720, Path.Combine(output, "battle-cards-1280.png"));
                var inspect = battleCanvas.GetComponentsInChildren<CardInspection>().First(c => c.name == cards[0].DisplayName);
                int health = model.PlayerHealth, mana = model.PlayerMana, handCount = model.Hand.Count;
                inspect.OnPointerEnter(new PointerEventData(EventSystem.current));
                Require(battleCanvas.transform.Find("Card Inspection") != null, "Inspection opens outside clipped hand viewport");
                Require(battleCanvas.transform.Find("Card Inspection").GetComponentsInChildren<Graphic>().All(g => !g.raycastTarget), "Inspection never blocks targets");
                Render(battleCanvas, preview, 1920, 1080, Path.Combine(output, "card-inspection-1920.png"));
                inspect.OnPointerExit(new PointerEventData(EventSystem.current));
                Require(battleCanvas.transform.Find("Card Inspection") == null, "Inspection closes on exit");
                Require(model.PlayerHealth == health && model.PlayerMana == mana && model.Hand.Count == handCount, "Inspection does not change battle state");
                int summonIndex = Enumerable.Range(0, model.Hand.Count).Single(i => model.Hand[i] == cards[2]);
                typeof(BattleSceneController).GetMethod("PlayCard", PrivateInstance).Invoke(controller, new object[] { summonIndex });
                Require(model.Allies.Count == 1 && model.Allies[0].Definition.Artwork != null && model.Allies[0].Health == 3, "Actual summon creates illustrated 2/3 ally");
                Render(battleCanvas, preview, 1920, 1080, Path.Combine(output, "battle-familiar-1920.png"));
                var winningCard = CardDefinition.CreateRuntime("presentation_victory", CardCategory.Spell, ContentRarity.Common,
                    CardCostResource.Mana, 0, false, new[] { new CardEffectDefinition(CardEffect.Damage, CardTarget.AllEnemies, 100) });
                try
                {
                    var victory = new BattleModel(new RunDeck(new[] { winningCard }), new[] { wax }, randomSeed: 7);
                    typeof(BattleSceneController).GetField("_battle", PrivateInstance).SetValue(controller, victory);
                    var run = (RunState)typeof(BattleSceneController).GetField("_standaloneRun", PrivateInstance).GetValue(controller);
                    foreach (PactDefinition pact in Resources.LoadAll<PactDefinition>("Prototype/Pacts")) run.TryAddPact(pact);
                    BattleCommandResult result = victory.PlayCard(0);
                    Require(result.Succeeded && victory.Outcome == BattleOutcome.PlayerWon, "Victory fixture resolved through rules");
                    typeof(BattleSceneController).GetMethod("ShowResult", PrivateInstance).Invoke(controller, new object[] { result });
                    Transform rewards = battleCanvas.transform.Find("Reward Overlay");
                    Require(rewards.gameObject.activeInHierarchy && rewards.GetComponentsInChildren<CardInspection>().Length >= 1,
                        "Real reward offer uses illustrated cards");
                    Render(battleCanvas, preview, 1920, 1080, Path.Combine(output, "card-rewards-1920.png"));
                    int previousCount = controller.CurrentRunDeck.Count;
                    rewards.GetComponentsInChildren<Button>().First(b => b.GetComponent<CardInspection>() != null).onClick.Invoke();
                    Require(controller.CurrentRunDeck.Count == previousCount + 1 && !rewards.gameObject.activeInHierarchy,
                        "Illustrated reward adds exactly one card and closes offer");
                }
                finally { UnityEngine.Object.DestroyImmediate(winningCard); }
                File.WriteAllText(Path.Combine(output, "card-validation.txt"), "PASS: 15 catalog cards and 13 creature definitions have illustrations (three technical TestBoss assets reuse MotherWick); all catalog descriptions fit; rendered full catalog; five hand cards, seven enemies; non-blocking inspection and cleanup; no state mutation from inspection; real summon resolves to illustrated 2/3 ally; illustrated reward adds exactly one card. Editor preview rendering at Full HD and 720p.\n");
                Debug.Log("Card presentation validation passed: " + output);
            }
            finally
            {
                if (gallery != null) UnityEngine.Object.DestroyImmediate(gallery.gameObject);
                if (battleCanvas != null) UnityEngine.Object.DestroyImmediate(battleCanvas.gameObject);
                if (owner != null) UnityEngine.Object.DestroyImmediate(owner);
                if (events != null) UnityEngine.Object.DestroyImmediate(events);
                EditorSceneManager.ClosePreviewScene(preview);
            }
        }

        private static T Load<T>(string name) where T : UnityEngine.Object => Resources.Load<T>("Prototype/" + name);
        private static void Require(bool condition, string label) { if (!condition) throw new InvalidOperationException(label); }
        private static void Refresh(BattleSceneController controller) => typeof(BattleSceneController).GetMethod("RefreshInterface", PrivateInstance).Invoke(controller, null);

        private static void RenderCatalog(Scene preview, string output)
        {
            var cards = PrototypeContent.Catalog.Cards;
            for (int page = 0; page * 4 < cards.Count; page++)
            {
                Canvas canvas = RuntimeUIFactory.CreateCanvas("Catalog Gallery", OccultTheme.Ink);
                SceneManager.MoveGameObjectToScene(canvas.gameObject, preview);
                try
                {
                    RuntimeUIFactory.CreateLabel("Title", "КАТАЛОГ КАРТ • " + (page + 1), canvas.transform,
                        new Vector2(.5f, .94f), Vector2.zero, new Vector2(1600, 70), 38, TextAnchor.MiddleCenter);
                    for (int i = 0; i < 4 && page * 4 + i < cards.Count; i++)
                    {
                        CardDefinition card = cards[page * 4 + i];
                        Require(card.Artwork != null, "Illustration exists: " + card.DisplayName);
                        var panel = RuntimeUIFactory.CreatePanel("Catalog Card", canvas.transform, OccultTheme.Ink);
                        var rect = (RectTransform)panel.transform;
                        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
                        rect.anchoredPosition = new Vector2(45 + i * 465, -170); rect.sizeDelta = new Vector2(370, 650);
                        CardFaceView.BuildCard(rect, card, true);
                    }
                    Render(canvas, preview, 1920, 1080, Path.Combine(output, "catalog-cards-" + (page + 1) + ".png"));
                }
                finally { UnityEngine.Object.DestroyImmediate(canvas.gameObject); }
            }
            CreatureDefinition[] creatures = Resources.LoadAll<CreatureDefinition>("Prototype/Creatures")
                .Where(c => !c.Id.StartsWith("test_")).OrderBy(c => c.Id).ToArray();
            foreach (CreatureDefinition creature in Resources.LoadAll<CreatureDefinition>("Prototype/Creatures"))
                Require(creature.Artwork != null, "Creature illustration exists: " + creature.DisplayName);
            for (int page = 0; page * 4 < creatures.Length; page++)
            {
                Canvas canvas = RuntimeUIFactory.CreateCanvas("Creature Gallery", OccultTheme.Ink);
                SceneManager.MoveGameObjectToScene(canvas.gameObject, preview);
                try
                {
                    RuntimeUIFactory.CreateLabel("Title", "ІСТОТИ • " + (page + 1), canvas.transform,
                        new Vector2(.5f, .94f), Vector2.zero, new Vector2(1600, 70), 38, TextAnchor.MiddleCenter);
                    for (int i = 0; i < 4 && page * 4 + i < creatures.Length; i++)
                    {
                        var creature = creatures[page * 4 + i];
                        var model = new BattleModel(new RunDeck(), new[] { creature }, randomSeed: 1);
                        var panel = RuntimeUIFactory.CreatePanel("Creature Portrait", canvas.transform, OccultTheme.Ink);
                        var rect = (RectTransform)panel.transform;
                        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
                        rect.anchoredPosition = new Vector2(45 + i * 465, -140); rect.sizeDelta = new Vector2(370, 850);
                        CardFaceView.BuildCreatureDetails(rect, model.Enemies[0], creature.Id != "ash_familiar" && creature.Id != "wandering_wisp");
                    }
                    Render(canvas, preview, 1920, 1080, Path.Combine(output, "catalog-creatures-" + (page + 1) + ".png"));
                }
                finally { UnityEngine.Object.DestroyImmediate(canvas.gameObject); }
            }
        }

        private static void ConfigureSample(string definition, string artwork)
        {
            string path = ArtPath + artwork + ".png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Default; importer.npotScale = TextureImporterNPOTScale.None;
            importer.mipmapEnabled = false; importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.maxTextureSize = 2048; importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            var asset = Load<UnityEngine.Object>(definition);
            var serialized = new SerializedObject(asset);
            var field = serialized.FindProperty("_artwork");
            if (field.objectReferenceValue == null)
            {
                field.objectReferenceValue = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                serialized.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.SaveAssetIfDirty(asset);
            }
        }

        private static void Render(Canvas canvas, Scene scene, int width, int height, string path)
        {
            var go = new GameObject("Card Preview Camera", typeof(Camera));
            SceneManager.MoveGameObjectToScene(go, scene);
            var camera = go.GetComponent<Camera>(); camera.scene = scene;
            camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = OccultTheme.Ink;
            camera.transform.position = new Vector3(0, 0, -10); camera.orthographic = true;
            var target = new RenderTexture(width, height, 24);
            RenderTexture previous = RenderTexture.active;
            var scaler = canvas.GetComponent<CanvasScaler>();
            try
            {
                canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 1;
                camera.targetTexture = target; scaler.enabled = false;
                canvas.scaleFactor = Mathf.Sqrt((width / 1920f) * (height / 1080f));
                foreach (Text text in canvas.GetComponentsInChildren<Text>()) { text.cachedTextGenerator.Invalidate(); text.SetAllDirty(); }
                Canvas.ForceUpdateCanvases(); camera.Render(); RenderTexture.active = target;
                var image = new Texture2D(width, height, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0, 0, width, height), 0, 0); image.Apply();
                File.WriteAllBytes(path, image.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(image);
            }
            finally
            {
                RenderTexture.active = previous; camera.targetTexture = null;
                canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.worldCamera = null; scaler.enabled = true;
                target.Release(); UnityEngine.Object.DestroyImmediate(target); UnityEngine.Object.DestroyImmediate(go);
            }
        }
    }
}
#endif
