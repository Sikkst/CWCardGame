# Reproducible automated battle

This is the first test-stand step: one isolated automatic battle with a complete
action journal. It runs without scenes, animations or a live run. The test player
is a deterministic greedy baseline; the supplied scenario references EnemyAI.asset,
which now selects tactical MCTS. An empty Enemy AI reference retains the seeded
random baseline for older scenarios. The normal player's controls are unchanged.

## Unity Editor

1. Open **Card Game > Battle Test**. The supplied scenario is loaded automatically:
   `Assets/Data/Resources/Prototype/Configuration/BattleTest.asset`.
2. Choose a Starting Deck template, Encounter, Seed and limits. The initial example
   uses PhysicalStartingDeck versus Floor1Boss, seed 12345, 30 turns and 500 commands.
3. Full Health begins at maximum health after the template's starting pacts. Disable
   it to specify living health within that adjusted maximum. Legacy RunFlowController
   Inspector pact additions are not part of this isolated scenario.
4. Click Run Battle to inspect the report, or Check Reproducibility to run twice
   and compare the entire text byte-for-byte in memory. Copy Report copies it;
   Save Report opens a file chooser and writes UTF-8 text to the selected path.
5. A scenario can be created through **Assets > Create > Card Game > Battle Test
   Scenario**. Window edits use Unity serialization/Undo, and running saves only
   the selected scenario asset if dirty. It never saves unrelated assets.

The window works in Edit Mode; no scene component, prefab reference or Play Mode
setup is required. Deck/encounter/pact/card assets are read as configuration and
are never modified by the simulation. It creates no rewards and changes no active
RunFlowController or run progress. The report remains in the Editor window until
replaced; saving/copying is explicit. No packages are added.

## Rules and policy

BattleModel.CanPlayCard and CanAttackWithCreature share exactly the same preflight
used by their executing commands. They inspect copied rule state without paying,
drawing, consuming the real random streams or changing attack readiness/pact flags.
The existing private preflight copy is not a complete search-state/RNG clone.

ITestPlayerPolicy returns an immutable BattleAction. RuleBasedTestPlayer v1 scores
visible damage, kills, summons, effective healing/block, draw and stat effects;
it considers selected enemy/ally combinations and ready creature attacks. It uses
the model's legality checks, stable hand/board order for ties, and no random stream.
It avoids lethal health payments and ends the turn if no positively scored legal
action remains. It does not inspect the hidden draw order or future enemy targets.
The runner executes returned commands through the same BattleModel APIs as the UI.

This is a baseline, not an optimal player. It can undervalue multi-card combinations,
delayed triggers, already sufficient defense or a strategically useful low-scoring
action. Its choices and results are not intrinsic card power or proof of balance.
Card editing and batch statistics are available through CardBalance. Tactical enemy
MCTS is documented in ../AI/MCTS.md; full-run simulations remain a later extension.

The runner creates fresh deck, state, pact bonuses and enemy selector for every
simulation. Shuffle and enemy targeting have separate seeded System.Random streams.
The seed plus identical assets/rules/policies/runtime reproduces a journal. A seed
alone does not preserve a result after content or runtime changes. The report records
actual card effects, status values, referenced creature/ability definitions and
ordered enemy setup, alongside policy names and inputs; it does not overwrite assets
or provide a standalone save/replay importer.

## Results and limits

BattleTestReport contains seed/input identifiers, player/enemy policy names, initial
and final states, ordered action steps, outcome, stop reason, processed turn count,
remaining witch/enemy health, and successful card-play counts by stable card Id.
Each step records the originating player turn, card index/targets or attacker/target
IDs, acceptance/rejection, rule message, resulting hand/board/piles/resources, ability
logs and, after End Turn, the resolved enemy attack log. No timestamps enter the
report, so repeated text can be compared deterministically. Read-only report data
does not hold mutable battle state or definition references.

Stop reasons are distinct:

- PlayerWon / PlayerLost: completed battle outcomes.
- TurnLimit / ActionLimit: incomplete test, BattleOutcome stays InProgress.
- InvalidAction: a policy returned no command or an executing command was rejected.
- RuleError: an exception occurred; the full exception and final state are retained.

An invalid scenario fails explicitly before simulation starts. Runtime failures are
shown in red by the window and logged as errors; they are never counted as defeat.
The turn limit allows all actions and the enemy response of that many player turns.
EndPlayerTurn also performs the model's ordinary next-hand draw; a capped report may
therefore show the next turn's prepared state while TurnsPlayed remains the last
processed turn. No action of that extra turn executes. A real win/loss on the last
allowed command takes precedence over a cap. Commands are bounded at 1–10000 and
turns at 1–1000 (defaults 500/30), including zero-cost draw cycles. An error step is
an attempted command; successful card counts exclude rejected actions.

## Programmatic usage

```csharp
BattleTestReport report = BattleTestRunner.Run(scenario);
string journal = report.ToText();

// Supply another player policy or a fresh enemy policy per seeded simulation.
report = BattleTestRunner.Run(scenario, customPlayer,
    seed => new RandomEnemyTargetSelector(seed));
```

Custom policies must honor their read-only selection contract and use stable names.
A stateful custom policy must be reset by its caller. The enemy factory must return
a new, appropriately seeded selector on each call; a reused random selector cannot
promise repeatability. Nothing here installs a replacement production enemy AI.

## Verification

Isolated automated checks cover real-content repeatability across 90 scenarios
(each run twice), exact action/turn limits, true defeat versus incomplete tests,
invalid/null/throwing policies, fresh enemy selectors, explicit/full starting health,
read-only reports, nonmutating legality checks and RNG, bounded draw loops, and live
run/content preservation. Previous card/creature/pact/dungeon/event/shop checks pass.
Compilation includes the Editor code against installed Unity Editor assemblies.

In the actual Unity Editor, the imported default scenario ran twice identically:
PlayerWon, 2 processed turns, 5 commands, 29/30 health. The Battle Test window and
its Check Reproducibility button were exercised successfully. Save/Copy dialogs
were not exercised; no export file was created during this check. No production
Play Mode battle or balance conclusion is implied by these isolated runs.

Files added: Battle/BattleAction.cs, Battle/BattleTestScenario.cs,
Battle/BattleTestReport.cs, Battle/BattleTestRunner.cs, AI/ITestPlayerPolicy.cs,
AI/RuleBasedTestPlayer.cs, Battle/Editor/BattleTestWindow.cs and their .meta files;
Battle/Editor.meta; this BattleTesting.md and .meta; the configured
Data/Resources/Prototype/Configuration/BattleTest.asset and .meta. Existing
Battle/BattleModel.cs shares its preflight with the new read-only APIs, and
Battle/BattleRules.md links this guide. Temporary Editor integration probes are
removed. Unity also updated CWCardGame.slnx with the generated Assembly-CSharp-Editor
project reference for the new Editor folder. No existing gameplay content, scenes, prefabs, packages or ProjectSettings
are changed or deleted by this step.
