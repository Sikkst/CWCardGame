using CardGamePrototype.Core;
using UnityEngine;
using UnityEngine.UI;

namespace CardGamePrototype.UI
{
    /// <summary>Builds the main menu and starts a new run.</summary>
    public sealed class MainMenuSceneController : MonoBehaviour
    {
        private void Awake()
        {
            RunFlowController runFlow = GetComponent<RunFlowController>();
            Canvas canvas = RuntimeUIFactory.CreateCanvas("Main Menu Canvas", new Color(0.075f, 0.09f, 0.13f, 1f));

            RuntimeUIFactory.CreateLabel("Title", "CARD GAME\nPROTOTYPE", canvas.transform,
                new Vector2(0.5f, 0.68f), Vector2.zero, new Vector2(1000f, 250f), 64, TextAnchor.MiddleCenter);
            RuntimeUIFactory.CreateLabel("Subtitle", "Підземелля починається з першого бою.", canvas.transform,
                new Vector2(0.5f, 0.48f), Vector2.zero, new Vector2(1000f, 90f), 30, TextAnchor.MiddleCenter);
            RuntimeUIFactory.CreateButton("Start Run", "ПОЧАТИ ЗАБІГ", canvas.transform,
                new Vector2(0.5f, 0.3f), Vector2.zero, new Vector2(390f, 110f), runFlow.StartNewRun,
                new Color(0.19f, 0.34f, 0.48f, 1f), 30);

            RuntimeUIFactory.EnsureEventSystem();
        }
    }
}
