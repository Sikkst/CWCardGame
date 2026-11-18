using CardGamePrototype.Core;
using CardGamePrototype.UI;
using UnityEngine;
using UnityEngine.UI;

namespace CardGamePrototype.Dungeon
{
    /// <summary>Shows run progress and starts the next encounter.</summary>
    public sealed class DungeonSceneController : MonoBehaviour
    {
        private void Awake()
        {
            RunFlowController runFlow = FindAnyObjectByType<RunFlowController>();
            Canvas canvas = RuntimeUIFactory.CreateCanvas("Dungeon Canvas", new Color(0.06f, 0.1f, 0.09f, 1f));

            RuntimeUIFactory.CreateLabel("Title", "ПІДЗЕМЕЛЛЯ", canvas.transform,
                new Vector2(0.5f, 0.73f), Vector2.zero, new Vector2(1000f, 130f), 54, TextAnchor.MiddleCenter);

            string status = runFlow == null || runFlow.CurrentRunDeck == null
                ? "Забіг не розпочато. Поверніться до головного меню."
                : string.Format("Зіткнення {0}\nКолода забігу: {1} карт{2}", runFlow.EncounterNumber + 1,
                    runFlow.CurrentRunDeck.Count,
                    string.IsNullOrEmpty(runFlow.LastRewardName) ? string.Empty : "\nОстання нагорода: " + runFlow.LastRewardName);
            RuntimeUIFactory.CreateLabel("Run Status", status, canvas.transform,
                new Vector2(0.5f, 0.52f), Vector2.zero, new Vector2(1100f, 180f), 32, TextAnchor.MiddleCenter);

            Button startBattleButton = RuntimeUIFactory.CreateButton("Start Battle", "ПОЧАТИ БІЙ", canvas.transform,
                new Vector2(0.5f, 0.3f), Vector2.zero, new Vector2(390f, 110f),
                runFlow == null ? (UnityEngine.Events.UnityAction)delegate { } : runFlow.StartBattle,
                new Color(0.19f, 0.34f, 0.48f, 1f), 30);
            startBattleButton.interactable = runFlow != null && runFlow.CurrentRunDeck != null;

            RuntimeUIFactory.EnsureEventSystem();
        }
    }
}
