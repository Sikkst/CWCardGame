using CardGamePrototype.Core;
using CardGamePrototype.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CardGamePrototype.Dungeon
{
    /// <summary>Displays the route, dispatches event presentation and shows the final run result.</summary>
    public sealed class DungeonSceneController : MonoBehaviour
    {
        private void Awake()
        {
            SceneFailureHandler.Execute(gameObject.scene, Initialize);
        }

        private void Initialize()
        {
            RunFlowController runFlow = FindAnyObjectByType<RunFlowController>();
            RunState run = runFlow != null ? runFlow.CurrentRun : null;
            DungeonProgress dungeon = run?.Dungeon;
            DungeonRoom room = dungeon?.CurrentRoom;
            GameAudio.Attach(runFlow != null ? runFlow.gameObject : gameObject, MusicTheme.Journey);
            if (room != null && room.Type == DungeonRoomType.Event && dungeon.IsRoomEntered)
            {
                DungeonEventView.Show(runFlow, room);
                return;
            }
            if (room != null && room.Type == DungeonRoomType.Shop && dungeon.IsRoomEntered)
            {
                DungeonShopView.Show(runFlow, room);
                return;
            }
            Canvas canvas = RuntimeUIFactory.CreateCanvas("Dungeon Canvas", new Color(0.06f, 0.1f, 0.09f, 1f));
            RunScreenStyle.Background(canvas.transform);

            string title = run != null && run.IsVictorious ? "ПІДЗЕМЕЛЛЯ ПОДОЛАНО!"
                : run != null && !run.IsAlive ? "ЗАБІГ ЗАВЕРШЕНО ПОРАЗКОЮ"
                : dungeon != null && dungeon.IsRoomEntered && room != null ? GetRoomName(room.Type)
                : room?.Floor != null ? room.Floor.DisplayName : "ПІДЗЕМЕЛЛЯ";
            RunScreenStyle.Label("Title", title, canvas.transform,
                new Vector2(0.5f, 0.85f), Vector2.zero, new Vector2(1500f, 100f), 48, TextAnchor.MiddleCenter);

            string status = run == null ? "Забіг не розпочато. Поверніться до головного меню."
                : string.Format("{0}\nЗдоров’я: {1}/{2} • Золото: {3}\nКолода: {4} карт • Пактів: {5}{6}",
                    GetProgressText(run), run.Health, run.MaxHealth, run.Gold, run.Deck.Count, run.Pacts.Count,
                    string.IsNullOrEmpty(runFlow.LastRewardName) ? string.Empty : "\nОстання нагорода: " + runFlow.LastRewardName);
            RunScreenStyle.Label("Run Status", status, canvas.transform,
                new Vector2(0.5f, 0.66f), Vector2.zero, new Vector2(1400f, 200f), 28, TextAnchor.MiddleCenter);

            string route = "";
            if (room != null) RunScreenStyle.Route(canvas.transform, dungeon, room.FloorNumber);
            if (room?.Floor != null && !string.IsNullOrEmpty(room.Floor.Description))
                route += "\n" + room.Floor.Description;
            if (run != null && run.IsVictorious)
                route = dungeon.Rooms[dungeon.TotalRoomCount - 1].Floor?.VictoryText ?? string.Empty;
            RunScreenStyle.Label("Floor Route", route, canvas.transform,
                new Vector2(0.5f, run != null && run.IsVictorious ? .45f : .285f), Vector2.zero,
                new Vector2(1420f, run != null && run.IsVictorious ? 220f : 65f), 23, TextAnchor.MiddleCenter);

            string pactNames = "";
            if (run != null)
                foreach (var pact in run.Pacts)
                    pactNames += (pactNames.Length == 0 ? "Пакти: " : ", ")
                        + RarityPresentation.Colorize(pact.DisplayName + " (" + RarityPresentation.GetName(pact.Rarity) + ")", pact.Rarity);
            RunScreenStyle.Label("Pacts", pactNames, canvas.transform,
                new Vector2(0.5f, 0.215f), Vector2.zero, new Vector2(1450f, 65f), 21, TextAnchor.MiddleCenter);

            if (run != null && run.IsAlive && !dungeon.IsCompleted)
            {
                bool visiting = dungeon.IsRoomEntered && !room.IsBattle;
                string label = visiting ? "ПРОДОВЖИТИ ШЛЯХ" : "УВІЙТИ: " + GetRoomName(room.Type);
                Button enterButton = RunScreenStyle.Button("Enter Room", label, canvas.transform,
                    new Vector2(0.5f, 0.13f), Vector2.zero, new Vector2(620f, 82f),
                    visiting ? runFlow.CompleteNonCombatRoom : runFlow.EnterCurrentRoom,
                    true, 28);
                enterButton.interactable = visiting || !dungeon.IsRoomEntered;
            }
            if (run == null || !run.IsAlive || dungeon.IsCompleted)
                RunScreenStyle.Button("End Run", run == null ? "ДО ГОЛОВНОГО МЕНЮ" : "ЗАВЕРШИТИ ЗАБІГ", canvas.transform,
                    new Vector2(0.5f, 0.10f), Vector2.zero, new Vector2(530f, 75f),
                    delegate { if (runFlow != null) runFlow.EndRun(); else SceneManager.LoadScene(RunFlowController.MainMenuScene); },
                    true, 24);
            RuntimeUIFactory.EnsureEventSystem();
        }

        private static string GetProgressText(RunState run)
        {
            if (run.IsVictorious) return string.Format("Фінального боса переможено. Пройдено {0} із {1} кімнат.",
                run.Dungeon.CompletedRoomCount, run.Dungeon.TotalRoomCount);
            DungeonRoom room = run.Dungeon.CurrentRoom;
            return room == null ? "Забіг завершено."
                : string.Format("Поверх {0}/{1}: {6} • Кімната {2}/{3}: {4}\nПройдено кімнат: {5}/{7}",
                    room.FloorNumber, run.Dungeon.FloorCount, room.RoomNumber, DungeonProgress.RoomsPerFloor,
                    GetRoomName(room.Type), run.Dungeon.CompletedRoomCount,
                    room.Floor != null ? room.Floor.DisplayName : "—", run.Dungeon.TotalRoomCount);
        }

        private static string GetRoomName(DungeonRoomType type)
        {
            switch (type)
            {
                case DungeonRoomType.Battle: return "БІЙ";
                case DungeonRoomType.Event: return "ПОДІЯ";
                case DungeonRoomType.Shop: return "МАГАЗИН";
                case DungeonRoomType.Boss: return "БОС";
                default: throw new System.ArgumentOutOfRangeException(nameof(type));
            }
        }
    }
}
