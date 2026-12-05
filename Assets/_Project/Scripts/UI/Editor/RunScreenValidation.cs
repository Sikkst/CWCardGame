#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using CardGamePrototype.Core;
using CardGamePrototype.Cards;
using CardGamePrototype.Battle;
using CardGamePrototype.Decks;
using CardGamePrototype.Dungeon;
using CardGamePrototype.Rewards;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CardGamePrototype.UI.Editor
{
    /// <summary>Renders real journey views and checks that presentation preserves stock and run state.</summary>
    public static class RunScreenValidation
    {
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
        public static void Set(object owner, string property, object value) => owner.GetType().GetProperty(property).GetSetMethod(true).Invoke(owner, new[] { value });
        public static RunState Fixture(RunFlowController flow, DungeonRoomType? type = null)
        {
            for (int seed = 0; seed < 100; seed++)
            {
                var progress = DungeonProgress.Generate(new System.Random(seed), PrototypeContent.Dungeon);
                if (type.HasValue && !progress.Rooms.Any(r => r.Type == type)) continue;
                var run = new RunState(PrototypeContent.StartingDecks.Decks[0].CreateRunDeck(), progress);
                run.AddGold(500); run.RecordBattleHealth(18);
                if (type.HasValue)
                {
                    while (progress.CurrentRoom.Type != type) { progress.TryEnterRoom(progress.CurrentRoom); progress.TryCompleteRoom(progress.CurrentRoom); }
                    progress.TryEnterRoom(progress.CurrentRoom);
                }
                Set(flow, "CurrentRun", run);
                if (type == DungeonRoomType.Shop) Set(flow, "CurrentShop", new ShopVisit(progress.CurrentRoom, run, new System.Random(5)));
                return run;
            }
            throw new InvalidOperationException("No fixture route found.");
        }
        public static void Capture(Canvas canvas, string name)
        {
            Directory.CreateDirectory("Logs/Presentation");
            foreach (var size in new[] { new Vector2Int(1920, 1080), new Vector2Int(1280, 720), new Vector2Int(1024, 768) })
                typeof(CardPresentationValidation).GetMethod("Render", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null,
                    new object[] { canvas, canvas.gameObject.scene, size.x, size.y, Path.GetFullPath("Logs/Presentation/" + name + "-" + size.x + ".png") });
        }
        private static Canvas Canvas(string name) => UnityEngine.Object.FindObjectsByType<Canvas>().Single(c => c.name == name);
        public static void RunAll() { Run(); RunScreenPlayCheck.Run(); }
        public static void Run()
        {
            if (!Application.isBatchMode) throw new InvalidOperationException("Run in an isolated batch Editor: preview uses a temporary scene.");
            foreach (string asset in new[] { "DungeonBackdrop", "ShopBackdrop", "MoonWell" })
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath("Assets/_Project/Resources/Presentation/" + asset + ".png");
                importer.textureType = TextureImporterType.Default; importer.npotScale = TextureImporterNPOTScale.None;
                importer.mipmapEnabled = false; importer.wrapMode = TextureWrapMode.Clamp; importer.maxTextureSize = 2048;
                importer.textureCompression = TextureImporterCompression.Uncompressed; importer.SaveAndReimport();
            }
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var flow = new GameObject("Journey Preview Flow").AddComponent<RunFlowController>();
            var host = new GameObject("Journey Preview").AddComponent<DungeonSceneController>();
            try
            {
                RunState run = Fixture(flow);
                typeof(DungeonSceneController).GetMethod("Initialize", Private).Invoke(host, null);
                Canvas route = Canvas("Dungeon Canvas");
                Require(route.transform.Find("Room Route").childCount >= 10, "Ten route nodes created");
                Capture(route, "journey-route"); UnityEngine.Object.DestroyImmediate(route.gameObject);
                while (run.Dungeon.CurrentRoom != null) { run.Dungeon.TryEnterRoom(run.Dungeon.CurrentRoom); run.Dungeon.TryCompleteRoom(run.Dungeon.CurrentRoom); }
                typeof(DungeonSceneController).GetMethod("Initialize", Private).Invoke(host, null);
                route = Canvas("Dungeon Canvas"); Capture(route, "journey-victory"); UnityEngine.Object.DestroyImmediate(route.gameObject);
                foreach (var definition in Resources.LoadAll<DungeonEventDefinition>("Prototype/Events"))
                {
                    run = Fixture(flow, DungeonRoomType.Event);
                    // Exercise every story asset using a detached room fixture's readonly event field.
                    var room = run.Dungeon.CurrentRoom;
                    typeof(DungeonRoom).GetField("<Event>k__BackingField", Private).SetValue(room, definition);
                    DungeonEventView.Show(flow, room);
                    Canvas view = Canvas("Event Canvas");
                    Require(view.GetComponentsInChildren<Button>().Count(b => b.name.StartsWith("Event Choice")) == definition.Choices.Count, "Every event choice remains visible");
                    Require(view.GetComponentsInChildren<RawImage>().All(i => i.texture != null), "Event artwork loaded");
                    Capture(view, "event-" + definition.Id); UnityEngine.Object.DestroyImmediate(view.gameObject);
                    if (definition.Id == "MoonWell")
                    {
                        run.RecordBattleHealth(0); DungeonEventView.Show(flow, room); view = Canvas("Event Canvas");
                        Require(view.GetComponentsInChildren<Button>().Single().name == "End Run", "Lethal event keeps one terminal exit without live choices");
                        Capture(view, "event-defeat"); UnityEngine.Object.DestroyImmediate(view.gameObject);
                    }
                }
                run = Fixture(flow, DungeonRoomType.Shop);
                DungeonShopView.Show(flow, run.Dungeon.CurrentRoom);
                Canvas shop = Canvas("Shop Canvas"); Capture(shop, "journey-shop"); UnityEngine.Object.DestroyImmediate(shop.gameObject);
                ShopOffer offer = flow.CurrentShop.Offers.First(); int gold = run.Gold;
                Require(flow.CurrentShop.TryBuy(run, offer, out _) && !flow.CurrentShop.TryBuy(run, offer, out _), "A product can be purchased once");
                Require(run.Gold == gold - offer.Price, "One price charged");
                DungeonShopView.Show(flow, run.Dungeon.CurrentRoom); shop = Canvas("Shop Canvas");
                Require(shop.GetComponentsInChildren<Text>().Any(t => t.text == "ПРОДАНО"), "Sold state visible");
                Capture(shop, "journey-shop-sold"); UnityEngine.Object.DestroyImmediate(shop.gameObject);
                var rewards = RuntimeUIFactory.CreateCanvas("Pact Preview", OccultTheme.Ink); RunScreenStyle.Background(rewards.transform);
                var pact = Resources.LoadAll<PactDefinition>("Prototype/Pacts").First();
                var button = RunScreenStyle.Button("Pact", "", rewards.transform, new Vector2(.5f, .5f), Vector2.zero, new Vector2(320, 490), delegate { });
                RunScreenStyle.PactFace(button, pact); Capture(rewards, "journey-pact"); UnityEngine.Object.DestroyImmediate(rewards.gameObject);
                flow.gameObject.SetActive(false);
                ValidateRewards();
                File.WriteAllText("Logs/Presentation/journey-validation.txt", "PASS: three event assets, ten-room route and victory, shop availability and sold stock, single charge, mixed card/pact rewards with one claim and guaranteed gold; previews at 1920x1080, 1280x720 and 1024x768.\n");
                Debug.Log("Journey presentation validation PASS");
            }
            finally { UnityEngine.Object.DestroyImmediate(host.gameObject); UnityEngine.Object.DestroyImmediate(flow.gameObject); }
        }

        private static void ValidateRewards()
        {
            var host = new GameObject("Reward Preview"); var controller = host.AddComponent<BattleSceneController>();
            CardDefinition finisher = CardDefinition.CreateRuntime("reward_preview", CardCategory.Spell, ContentRarity.Common, CardCostResource.Mana, 0, false,
                new[] { new CardEffectDefinition(CardEffect.Damage, CardTarget.AllEnemies, 100) });
            Canvas canvas = null;
            try
            {
                typeof(BattleSceneController).GetMethod("Initialize", Private).Invoke(controller, null); canvas = Canvas("Battle Canvas");
                var deck = new RunDeck(new[] { finisher }); var battle = new BattleModel(deck,
                    new[] { Resources.Load<CreatureDefinition>("Prototype/Creatures/WaxNovice") }, randomSeed: 1);
                typeof(BattleSceneController).GetField("_battle", Private).SetValue(controller, battle); Set(controller, "CurrentRunDeck", deck);
                var result = battle.PlayCard(0);
                typeof(BattleSceneController).GetMethod("RecordStandaloneBattle", Private).Invoke(controller, null);
                var pact = Resources.LoadAll<PactDefinition>("Prototype/Pacts").First();
                var offers = new[] { new RewardOption(Resources.Load<CardDefinition>("Prototype/Cards/Strike")), new RewardOption(pact),
                    new RewardOption(Resources.Load<CardDefinition>("Prototype/Cards/SummonFamiliar")) };
                typeof(BattleSceneController).GetField("_displayedRewardOffer", Private).SetValue(controller, offers);
                typeof(BattleSceneController).GetMethod("ShowResult", Private).Invoke(controller, new object[] { result });
                var overlay = canvas.transform.Find("Reward Overlay");
                Require(overlay.GetComponentsInChildren<Button>().Count(b => b.name.StartsWith("Reward ")) == 3, "Three mixed reward choices");
                Capture(canvas, "journey-rewards");
                var state = (RunState)typeof(BattleSceneController).GetField("_standaloneRun", Private).GetValue(controller);
                int gold = state.Gold;
                var buttons = overlay.GetComponentsInChildren<Button>();
                buttons.Single(b => b.name == "Reward 1").onClick.Invoke();
                buttons.Single(b => b.name == "Reward 0").onClick.Invoke();
                Require(state.Pacts.Contains(pact) && deck.Count == 1 && state.Gold == gold && gold > 0 && !overlay.gameObject.activeSelf,
                    "One pact claim closes offer, blocks a stale second claim and preserves gold");
            }
            finally
            {
                if (canvas != null) UnityEngine.Object.DestroyImmediate(canvas.gameObject);
                UnityEngine.Object.DestroyImmediate(host); UnityEngine.Object.DestroyImmediate(finisher);
            }
        }
    }
}
#endif
