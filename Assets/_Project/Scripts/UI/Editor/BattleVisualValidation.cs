#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using CardGamePrototype.Battle;
using CardGamePrototype.Cards;
using CardGamePrototype.Core;
using CardGamePrototype.Decks;
using CardGamePrototype.Rewards;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace CardGamePrototype.UI.Editor
{
    /// <summary>Connects pact art without replacing existing references and renders the real battle UI.</summary>
    public static class BattleVisualValidation
    {
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        private static void Check(bool value, string text) { if (!value) throw new InvalidOperationException(text); }
        private static void Import(string path)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer == null) throw new InvalidOperationException("Missing illustration: " + path);
            importer.textureType = TextureImporterType.Default; importer.mipmapEnabled = false; importer.npotScale = TextureImporterNPOTScale.None;
            importer.wrapMode = TextureWrapMode.Clamp; importer.filterMode = FilterMode.Bilinear; importer.maxTextureSize = 2048;
            importer.textureCompression = TextureImporterCompression.Uncompressed; importer.SaveAndReimport();
        }
        public static void RunAll() { Run(); BattleAnimationPlayCheck.Run(); }
        public static void Run()
        {
            if (!Application.isBatchMode) throw new InvalidOperationException("Use an isolated batch Editor; this check opens a disposable scene.");
            var pacts = Resources.LoadAll<PactDefinition>("Prototype/Pacts").OrderBy(p => p.name).ToArray();
            Check(pacts.Length == 6, "Expected the six prototype pacts");
            foreach (var pact in pacts)
            {
                string path = "Assets/_Project/Art/Pacts/" + pact.name + ".png"; Import(path);
                var serialized = new SerializedObject(pact); var field = serialized.FindProperty("_artwork");
                if (field.objectReferenceValue == null)
                {
                    field.objectReferenceValue = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                    serialized.ApplyModifiedPropertiesWithoutUndo(); AssetDatabase.SaveAssetIfDirty(pact);
                }
                Check(pact.Artwork != null, "Pact art not assigned: " + pact.name);
            }
            Import("Assets/_Project/Resources/Presentation/BattleBackdrop.png");
            Import("Assets/_Project/Resources/Presentation/WitchPortrait.png");
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            pacts = Resources.LoadAll<PactDefinition>("Prototype/Pacts").OrderBy(p => p.name).ToArray();
            var gallery = RuntimeUIFactory.CreateCanvas("Pact Gallery", OccultTheme.Ink); RunScreenStyle.Background(gallery.transform);
            for (int i = 0; i < pacts.Length; i++)
            {
                var button = RunScreenStyle.Button(pacts[i].name, "", gallery.transform, new Vector2(.5f, i < 3 ? .75f : .25f),
                    new Vector2((i % 3 - 1) * 400, 0), new Vector2(320, 490), delegate { });
                RunScreenStyle.PactFace(button, pacts[i]);
                Text description = button.transform.Find("Pact Description").GetComponent<Text>();
                Check(description.preferredHeight <= description.rectTransform.rect.height + 2, "Pact description overflows: " + pacts[i].name);
            }
            RunScreenValidation.Capture(gallery, "pact-catalog"); UnityEngine.Object.DestroyImmediate(gallery.gameObject);
            var host = new GameObject("Battle Visual Check"); var controller = host.AddComponent<BattleSceneController>();
            Canvas canvas = null;
            var summon = CardDefinition.CreateRuntime("visual_summon", CardCategory.Summon, ContentRarity.Rare, CardCostResource.Mana, 0, false,
                Enumerable.Range(0, 7).Select(_ => new CardEffectDefinition(CardEffect.Summon, CardTarget.AlliedBoard,
                    creature: Resources.Load<CreatureDefinition>("Prototype/Creatures/AshFamiliar"))).ToArray());
            var finish = CardDefinition.CreateRuntime("visual_finish", CardCategory.Spell, ContentRarity.Common, CardCostResource.Mana, 0, false,
                new[] { new CardEffectDefinition(CardEffect.Damage, CardTarget.AllEnemies, 100) });
            try
            {
                typeof(BattleSceneController).GetMethod("Initialize", Private).Invoke(controller, null);
                canvas = UnityEngine.Object.FindObjectsByType<Canvas>().Single(c => c.name == "Battle Canvas");
                Check(canvas.transform.Find("Witch Panel/Illustration").GetComponent<RawImage>().texture == Resources.Load<Texture2D>("Presentation/WitchPortrait"),
                    "Battle HUD uses its dedicated witch portrait");
                var deck = new RunDeck(new[] { summon, Card("Strike"), Card("Bandage"), Card("Guard"), Card("ShadowBolt") });
                var formation = new[] { "RootPilgrim", "WaxNovice", "MotherWick", "BoneHound", "AshHound", "GraveThrall", "VoicelessChorister" }
                    .Select(n => Resources.Load<CreatureDefinition>("Prototype/Creatures/" + n)).ToArray();
                var battle = new BattleModel(deck, formation, randomSeed: 1, playerHealth: 20);
                Check(battle.PlayCard(battle.Hand.ToList().IndexOf(summon)).Succeeded && battle.Allies.Count == 7, "Seven allies summoned through real rules");
                typeof(BattleSceneController).GetField("_battle", Private).SetValue(controller, battle); RunScreenValidation.Set(controller, "CurrentRunDeck", deck);
                var run = (RunState)typeof(BattleSceneController).GetField("_standaloneRun", Private).GetValue(controller);
                foreach (var pact in pacts.Where(p => p.name != "CandleOfReprisal")) run.TryAddPact(pact);
                typeof(BattleSceneController).GetMethod("RefreshInterface", Private).Invoke(controller, null);
                RunScreenValidation.Capture(canvas, "battle-styled");
                BattleHud hud = canvas.GetComponent<BattleHud>();
                hud.ShowJournal(canvas.GetComponent<CanvasGroup>(), true); RunScreenValidation.Capture(canvas, "battle-journal");
                var scroll = hud.AbilityLog.GetComponentInParent<ScrollRect>(); Canvas.ForceUpdateCanvases();
                Check(scroll.content.rect.height > scroll.viewport.rect.height, "Long pact journal has scrollable content");
                scroll.verticalNormalizedPosition = 0; RunScreenValidation.Capture(canvas, "battle-journal-bottom");
                hud.ShowJournal(canvas.GetComponent<CanvasGroup>(), false);
                var winner = new BattleModel(new RunDeck(new[] { finish }), new[] { formation[0] }, randomSeed: 1);
                typeof(BattleSceneController).GetField("_battle", Private).SetValue(controller, winner);
                var result = winner.PlayCard(0);
                typeof(BattleSceneController).GetMethod("RecordStandaloneBattle", Private).Invoke(controller, null);
                var offers = new[] { new RewardOption(Card("Strike")), new RewardOption(pacts.Single(p => p.name == "CandleOfReprisal")), new RewardOption(Card("SummonFamiliar")) };
                typeof(BattleSceneController).GetField("_displayedRewardOffer", Private).SetValue(controller, offers);
                typeof(BattleSceneController).GetMethod("ShowResult", Private).Invoke(controller, new object[] { result });
                Transform rewards = canvas.transform.Find("Reward Overlay");
                Check(rewards.Find("Reward 1/Illustration").GetComponent<RawImage>().texture == offers[1].Pact.Artwork, "Real pact reward displays configured artwork");
                RunScreenValidation.Capture(canvas, "pact-reward");
                int gold = run.Gold, cards = controller.CurrentRunDeck.Count;
                var buttons = rewards.GetComponentsInChildren<Button>(); buttons.Single(b => b.name == "Reward 1").onClick.Invoke();
                buttons.Single(b => b.name == "Reward 0").onClick.Invoke();
                Check(run.Pacts.Contains(offers[1].Pact) && run.Gold == gold && controller.CurrentRunDeck.Count == cards && !rewards.gameObject.activeSelf,
                    "Illustrated pact claims once and preserves gold");
                File.WriteAllText("Logs/Presentation/battle-visual-validation.txt", "PASS: six illustrated pacts; full descriptions; seven allies and seven enemies; battle HUD and modal journal; real mixed reward with configured pact illustration, one claim and preserved gold. Previews at 1920x1080, 1280x720, 1024x768.\n");
                Debug.Log("Battle visual validation PASS");
            }
            finally
            {
                if (canvas != null) UnityEngine.Object.DestroyImmediate(canvas.gameObject);
                UnityEngine.Object.DestroyImmediate(host); UnityEngine.Object.DestroyImmediate(summon); UnityEngine.Object.DestroyImmediate(finish);
            }
        }
        private static CardDefinition Card(string name) => Resources.Load<CardDefinition>("Prototype/Cards/" + name);
    }
}
#endif
