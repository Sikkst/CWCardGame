using CardGamePrototype.Cards;
using CardGamePrototype.Decks;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CardGamePrototype.Core
{
    /// <summary>Owns the in-memory run deck and routes the player between run scenes.</summary>
    public sealed class RunFlowController : MonoBehaviour
    {
        public const string MainMenuScene = "MainMenu";
        public const string DungeonScene = "Dungeon";
        public const string BattleScene = "Battle";

        /// <summary>Cards owned in the current run, or null before a run starts.</summary>
        public RunDeck CurrentRunDeck { get; private set; }

        /// <summary>Number of the current or most recently started encounter.</summary>
        public int EncounterNumber { get; private set; }

        /// <summary>Short name of the last card reward selected in this run.</summary>
        public string LastRewardName { get; private set; }

        /// <summary>Starts a new run and opens the dungeon route.</summary>
        public void StartNewRun()
        {
            CurrentRunDeck = new RunDeck();
            EncounterNumber = 0;
            LastRewardName = string.Empty;
            DontDestroyOnLoad(gameObject);
            SceneManager.LoadScene(DungeonScene);
        }

        /// <summary>Starts the next battle using the current run deck.</summary>
        public void StartBattle()
        {
            if (CurrentRunDeck == null)
            {
                return;
            }

            EncounterNumber++;
            SceneManager.LoadScene(BattleScene);
        }

        /// <summary>Adds a victory reward to the current run deck.</summary>
        public void AddReward(CardType card)
        {
            if (CurrentRunDeck == null)
            {
                return;
            }

            CurrentRunDeck.AddCard(card);
            LastRewardName = card == CardType.Strike ? "Удар" : "Захист";
        }

        /// <summary>Returns to the dungeon without discarding the run deck.</summary>
        public void ReturnToDungeon()
        {
            if (CurrentRunDeck != null)
            {
                SceneManager.LoadScene(DungeonScene);
            }
        }

        /// <summary>Ends the current run and returns to the main menu.</summary>
        public void EndRun()
        {
            Destroy(gameObject);
            SceneManager.LoadScene(MainMenuScene);
        }
    }
}
