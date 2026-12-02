# Minimal Battle Loop

For the isolated, seeded automatic fight and its Editor window, see
[BattleTesting.md](BattleTesting.md). This uses the same rules as the playable battle.

## Abbey of extinguished candles: first floor content

Floor1 is now Обитель згаслих свічок: a buried witch sanctuary whose protective
flame consumed blood, memories and names. The witch seeks the Seal of the Last
Flame. This is narrative, not a new artifact system. The route still has ten rooms,
one shop and a final boss at room 10. Every random event is understandable on its own.

Initial creatures, attack / maximum health:

| Asset / name | Stats | Existing ability rules |
| --- | --- | --- |
| WaxNovice / Восковий послушник | 1/6 | Basic enemy |
| RootPilgrim / Кореневий прочанин | 1/12 | Durable, low attack |
| VoicelessChorister / Безголоса хористка | 1/5 | OnDeath: heal living FriendlyCreatures 2 |
| AshHound / Попелястий гончак | 3/4 | Fragile, high attack |
| MotherWick / Мати Ґноту | 2/20 | OnAttack: FriendlyCreatures gain +1 attack for the battle |
| CandleAttendant / Свічник-служитель | 0/4 | Boss support, strengthened by MotherWick |

FriendlyCreatures is relative to the source. Chorister healing affects surviving
enemies, not herself, dead creatures, the witch or her allies. Group death cannot
resurrect anything. MotherWick buffs herself and living servants after her own active
attack; retaliation does not trigger it. Formation setup applies no buff. The boss
is first in board order, so servants use the new attack value that same enemy turn.
With all three alive targeting the witch, turn 1 deals 2+1+1 and ends at attacks
3/1/1; turn 2 deals 3+2+2 and ends at 4/2/2. These passives reveal no future targets.

Five ordinary formations, sampled uniformly with replacement:

| Encounter asset | Formation in board order |
| --- | --- |
| Floor1Patrol: Варта згаслого притулку | WaxNovice, WaxNovice |
| Floor1Pack: Ті, що стережуть підношення | AshHound, WaxNovice |
| RootProcession: Прочани під корінням | RootPilgrim, WaxNovice |
| SilentChoir: Молитва без голосів | VoicelessChorister, WaxNovice, WaxNovice |
| AshVigil: Остання нічна варта | AshHound, RootPilgrim, VoicelessChorister |

Floor1Boss is Мати Ґноту — хранителька останнього вогню, with MotherWick followed
by two CandleAttendants. Existing Floor1Patrol/Pack/Boss IDs and GUIDs are preserved.
Killing MotherWick stops buffs but does not win until both servants die. Without
servants, MotherWick buffs only herself. Simultaneous witch/last-enemy death remains
defeat. Earlier test creatures and optional Floor2/Floor3 content are preserved.

Floor1 now includes all three existing events, with unchanged costs, conditions,
effects and GUIDs. MoonWell is the former ritual washing place offering healing for
15 gold. AshManuscript records how sacrifices progressed from herbs/blood to names;
its choices grant BloodSpark for 4 health (requiring at least 5), 20 gold, or leave.
RootWhispers is displayed as Імена під корінням: sacrificed names offer a pact,
recognize an existing pact, or let the witch leave. No event order is required.

The unchanged shop pool/prices belong to Крамниця за завісою; a description introduces
Сліпий міняйло, trading stolen offerings and spirits' services. FloorDefinition now
has optional Description/Victory Text; EncounterDefinition and ShopDefinition have
optional Description fields. Old assets may leave them empty. Dungeon displays the
floor name/goal and the completed floor's ending. Battle initially shows the encounter
description, including the boss's line about learning to burn longer, then normal
action messages take over. ShopVisit snapshots its merchant description. The battle
side panel lists up to three present enemy passives beside recent logs/statuses,
without exposing future intentions. No battle rules, AI or generation rules change.

After winning the entire final formation and resolving rewards, the ending describes
the flame going out, names fading, and the first letter of the witch's own name
appearing on the claimed seal.

Manual Unity verification: start from MainMenu and check the abbey title/objective.
Inspect Floor1's five formations, three events and boss. Wound another enemy and
kill a chorister: only living enemies heal 2, capped. In room 10 check the initial
2/20 boss and two 0/4 servants, their buff after her attack, and no victory while
servants remain. Read events/shop text; win the whole boss fight and resolve rewards
to see the ending. Defaults need no scene or Inspector rewiring.

Automated checks include relative targeting, buff timing, group deaths, generation
and 54 deterministic fresh starter-versus-formation smoke fights. All 54 won under
the test policy; this does not establish full-run balance, economy or ten-minute
pacing. Temporary in-Editor validation also successfully loaded all linked assets
and executed the actual imported boss ability. New content has not had a visual
Play Mode pass: window control returned `activate_window` timeout during recovery.

Files for this batch:

- New Creatures assets under Assets/Data/Resources/Prototype: WaxNovice.asset,
  RootPilgrim.asset, VoicelessChorister.asset, AshHound.asset, MotherWick.asset,
  CandleAttendant.asset, each with .meta.
- New Encounters assets: RootProcession.asset, SilentChoir.asset, AshVigil.asset,
  each with .meta.
- Modified data: Encounters/Floor1Patrol.asset, Floor1Pack.asset, Floor1Boss.asset;
  Floors/Floor1.asset; Events/MoonWell.asset, AshManuscript.asset, RootWhispers.asset;
  Configuration/Shop.asset.
- Modified scripts under Assets/Scripts: Dungeon/FloorDefinition.cs,
  Dungeon/EncounterDefinition.cs, Dungeon/ShopDefinition.cs, Dungeon/ShopVisit.cs,
  Dungeon/DungeonShopView.cs, Dungeon/DungeonSceneController.cs,
  Battle/BattleSceneController.cs; this Battle/BattleRules.md is updated too.
  Temporary Editor validation files are removed afterward. Existing .meta, scenes,
  prefabs, packages and ProjectSettings are preserved; no gameplay content is deleted.

## Implemented starter decks, exhaustion and card-triggered pacts

The three selectable templates now implement the agreed first content batch. Each
has ten cards, one starting pact and 30/30 initial health. Existing template/card
GUIDs and IDs are preserved, so menu, shop and event references remain valid.

| Template / pact | Exact composition |
| --- | --- |
| PhysicalStartingDeck / SteelCovenant | 3 Strike, 2 Guard, 2 Cleave, 1 Hamstring, 1 Preparation, 1 Bandage |
| MagicStartingDeck / CandleOfReprisal | 3 ShadowBolt, 2 Guard, 2 BloodSpark, 1 AshCircle, 1 VeilWhisper, 1 ShadowStitch |
| SummoningStartingDeck / FamiliarsCovenant | 3 SummonFamiliar, 2 SummonWisp, 1 Strike, 2 Guard, 1 PackMark, 1 SharedBreath |

New cards (gold prices are not assigned by this batch; cost below is the play cost):

| Asset | Type / cost | Effects |
| --- | --- | --- |
| Cleave | Physical / 2 mana | 10 damage to selected enemy |
| Hamstring | Physical / 1 mana | 3 damage, then -1 attack on selected enemy for two of its turn ends |
| Preparation | Physical / 1 mana | Draw 2 |
| Bandage | Physical / 1 mana | Heal witch 4; exhaust |
| ShadowBolt | Spell / 1 mana | 5 damage to selected enemy |
| AshCircle | Spell / 2 mana | 4 damage to every enemy |
| VeilWhisper | Spell / 1 mana | Draw 2 |
| ShadowStitch | Spell / 1 mana | Heal witch 5; exhaust |
| SummonWisp | Summon / 1 mana | Summon a 1/2 WanderingWisp; its OnDeath heals witch 1 |
| PackMark | Spell / 1 mana | Selected ally gains +1 attack / +2 max health for the battle, preserving wounds |
| SharedBreath | Spell / 1 mana | Heal witch 4, then each ally 2; exhaust |

Existing Strike is displayed as Ритуальний ніж (1 mana, 6 damage), Guard as
Захисна стійка (1 mana, 5 block), and SummonFamiliar as Попелястий фамільяр
(2 mana, 2/3). BloodSpark remains 2 health for 8 damage. No existing creature stats
are changed. The new common cards use the existing palette; Cleave is rare, as are
the existing BloodSpark and SummonFamiliar. All three new starting pacts are rare.

CardDefinition.Exhausts is a serialized checkbox, default false for old assets.
After a successful play, an exhausting card goes to a battle-local exhausted list,
not the discard pile. Its draw effects cannot redraw itself: the played card enters
neither discard nor exhausted storage until its effects finish. Unplayed exhausting
cards still discard normally at turn end. Multiple copies exhaust independently.
Rejected actions do not exhaust anything. A lethal health payment still retires
the played card but triggers no effects. A new battle copies the unchanged run deck,
so all exhausted cards return. Hand/reward/shop/menu text marks Exhausts automatically;
the battle pile summary also shows ExhaustedCardCount. The three healing cards use
this mechanic to prevent repeated reshuffle healing within a fight.

PactBonus retains serialized values 0/1 and appends PhysicalActionBlock (2) and
FirstHealthCardMana (3). RunState aggregates these independently, with checked
arithmetic, and copies them into event/shop preview states. RunFlowController passes
a snapshot into every BattleModel; acquiring pacts between fights affects the next
battle, without altering a battle already in progress.

- SteelCovenant / Сталевий завіт: +1 block after all effects and triggered creature
  abilities of each successfully played physical action, provided the witch is
  still alive. It fires once per card, including draw/heal physical actions, not
  once per effect. Spells, summons, creature attacks and rejected plays do not fire it.
  Guard therefore grants 6 block. This delayed block cannot prevent damage inflicted
  by the physical card itself. Block overflow rejects the whole play in preflight.
- CandleOfReprisal / Свічка відплати: after the first strictly positive health
  payment in each player turn, restore 1 mana up to the current capacity, before
  resolving card effects. If payment kills the witch, no refund or effects occur.
  A zero-health cost does not qualify. The first positive payment consumes the
  trigger even if mana was already full. Failed preflight never consumes it. The
  flag is copied during preview, resets when a new player turn begins, and starts
  unused in each new battle. Multiple pacts of this bonus add their refund amounts,
  sharing the same first-payment trigger.
- FamiliarsCovenant / Завіт фамільярів: existing AlliedCreatureDamage bonus +1.
  Familiar enters as 3/3, wisp as 2/2. Retaliation uses the bonus too. PackMark stacks
  with it without refreshing attack readiness. This is a new +1 starter asset; the
  older FeralCovenant reward/shop pact and its +5 value are preserved.

All fifteen cards are registered in CardCatalog and CardRewards. The default shop
pool and event definitions are preserved, with their existing card references.
The three new pacts are starting-pact assets; this batch does not add them to the
random pact/shop pools. Old BloodCovenant, FeralCovenant and WaxCharm assets remain
available but are no longer the selected templates' starting pacts. Starter lists,
one-floor route, mana progression and seven-creature limits are unchanged.

Manual verification in Unity:

1. Start MainMenu. Inspect each ten-card composition and its pact. All show 30/30
   health. Start a new run for each deck; no scene or Inspector rewiring is needed.
2. Physical: play Guard and confirm 6 block. Play an attack or Preparation and
   confirm one additional block. Bandage heals once and increments Exhausted; later
   reshuffles must not return it. In the next fight it is available again.
3. Magic: spend 1 mana, then play BloodSpark. Health decreases by 2 and mana rises
   by 1. A second BloodSpark that turn must not refund; the next turn resets it.
   Playing the first BloodSpark at full mana must not allow a later refund that turn.
   Paying the last health causes defeat before any refund or card effect.
4. Summoning: verify familiar 3/3 and wisp 2/2, both initially unable to attack.
   Wisp death heals the witch 1. PackMark buffs one ally; SharedBreath heals the
   witch/group then exhausts. An allied attack must not trigger SteelCovenant if
   that pact is supplied as an additional test starting pact.
5. Hamstring's attack debuff persists through two enemy turns, then expires. Restore
   any temporary Inspector test additions after checking.

Automated checks use real serialized card/template/status/ability definitions with
Unity data stubs, including nine seeded starter intro fights. They verify mechanics,
not final balance, ten-minute pacing or Unity rendering. Unity Play Mode remains
manual QA; later content batches will establish enemies, bosses and economy balance.

Files for this batch:

- New assets in Assets/Data/Resources/Prototype/Cards: Cleave.asset, Hamstring.asset,
  Preparation.asset, Bandage.asset, ShadowBolt.asset, AshCircle.asset, VeilWhisper.asset,
  ShadowStitch.asset, SummonWisp.asset, PackMark.asset, SharedBreath.asset.
- New data: Creatures/WanderingWisp.asset; Statuses/Hamstrung.asset;
  Pacts/SteelCovenant.asset, CandleOfReprisal.asset, FamiliarsCovenant.asset.
  Each new asset has a .meta; the new Statuses folder also has Statuses.meta.
- Modified data: Cards/Strike.asset, Guard.asset, SummonFamiliar.asset, BloodSpark.asset;
  Configuration/PhysicalStartingDeck.asset, MagicStartingDeck.asset,
  SummoningStartingDeck.asset, CardCatalog.asset, CardRewards.asset.
- Modified scripts in Assets/Scripts: Cards/CardDefinition.cs, Rewards/PactDefinition.cs,
  Core/RunState.cs, Core/RunFlowController.cs, Battle/BattleModel.cs,
  Battle/BattleSceneController.cs, UI/MainMenuSceneController.cs,
  Dungeon/DungeonShopView.cs; this Battle/BattleRules.md is updated too.
  No files were deleted; existing .meta, scene, prefab, package and ProjectSettings
  files were preserved.

## One-floor prototype and expansion

The active prototype now uses one floor with ten rooms. The existing Dungeon.asset
contains only Floor1. Rooms 1–9 still contain exactly one shop and random battle/event
rooms; room 10 uses Floor1's boss encounter and is the final boss. Victory keeps the
existing reward choice/skip, then shows the run summary at 10/10 rooms. Defeat,
including simultaneous witch/final-enemy death, still ends the run without rewards.

The floor count comes from DungeonDefinition.Floors, which requires at least one
valid, distinct floor rather than exactly three. DungeonProgress captures FloorCount
and exposes TotalRoomCount for that generated route. IsFinalBoss is assigned once
to the boss of the last configured floor. Progress text and victory totals use the
generated route's counts instead of fixed three-floor/30-room values. Layout-only
Generate(random) defaults to one floor; Generate(random, floorCount) supports explicit
counts in independent rule checks. Real runs use Generate(random, definition).

To expand later: stop Play Mode, select Configuration/Dungeon.asset, and add valid
Floor assets to Floors in traversal order. Each floor keeps ten rooms, its own shop,
content pools and boss. The last listed boss becomes final automatically; earlier
bosses lead to the next floor. Start a new run after configuration changes. Existing
Floor2/Floor3 assets and all their content remain preserved but inactive in the
default prototype. No scene, prefab, package or ProjectSettings changes are needed.
This step changes route length; the ten-minute pacing target still needs content
and balance testing, and no timer or time limit is introduced here.

Manual verification: start MainMenu, select a deck and begin a run. Dungeon should
show floor 1/1 and progress out of 10. Visit its one shop, resolve events and battles,
then win room 10. Its title should identify the final boss; after rewards the summary
must show 10/10 with no next-room action. To check expansion, temporarily append
Floor2/Floor3 to Dungeon.asset, start a fresh run, and confirm floor 1/3 and 30 total
rooms, with only floor 3's boss final. Restore the one-floor configuration afterward.
Unity Play Mode and UI rendering require manual verification.

Files modified for this step: Dungeon/DungeonDefinition.cs, Dungeon/DungeonProgress.cs,
Dungeon/DungeonRoom.cs, Dungeon/DungeonSceneController.cs under Assets/Scripts;
Assets/Data/Resources/Prototype/Configuration/Dungeon.asset; this BattleRules.md.
No files were created or deleted; existing .meta files and content assets are preserved.

## Starting deck selection

StartingDeckListDefinition is an ordered ScriptableObject roster of one or more
StartingDeckDefinition templates. It is not limited to three entries. It validates
every template, rejects null entries and duplicate deck IDs, and requires one shared
CardCatalog. The default roster is
Assets/Data/Resources/Prototype/Configuration/StartingDecks.asset.

MainMenu uses Previous/Next buttons to browse the roster in asset order, wrapping
at either end. A single-template roster disables navigation. The left scroll area
shows the template name, description, total card count, initial full health, mana,
creature attack bonus and effective starting pacts with rarity and descriptions.
The right scroll area lists every card entry, copy count, category, rarity, play
cost/resource and description. Long content scrolls instead of being truncated.
Changing the preview does not create a run or change any shared asset.

RunFlowController.SelectStartingDeck accepts only an exact listed asset before a
run exists. StartNewRun uses the selected template; with no selection it uses the
first listed one. ActiveStartingDeck records the template used for the current run.
Once a run starts, selection is locked until the run ends. The run owns a new deck
list, while templates remain static. Starting pacts apply once; the new witch starts
at full health after their bonuses. Starting pacts remain excluded from later pact
offers through the existing reward/shop ownership checks.

RunFlowController has an optional Starting Deck List Inspector override. For
compatibility, its older Starting Deck field still works as a one-entry roster when
no list override is assigned. An explicit list override takes precedence. With
neither override, the default StartingDecks asset is loaded. The legacy Starting
Pacts additions are merged with the selected template, deduplicated by pact Id
(template first), and shown in the same preview. There are no hidden extra bonuses
when beginning the run. All listed templates must use the same catalog as rewards,
events and shops; startup validates the chosen run configuration before replacing state.

Current selectable templates, all ten cards (full rules and costs above):

| Template | Composition | Starting pact / initial state |
| --- | --- | --- |
| PhysicalStartingDeck | 3 Strike, 2 Guard, 2 Cleave, 1 Hamstring, 1 Preparation, 1 Bandage | SteelCovenant, 30/30 health |
| MagicStartingDeck | 3 ShadowBolt, 2 Guard, 2 BloodSpark, 1 AshCircle, 1 VeilWhisper, 1 ShadowStitch | CandleOfReprisal, 30/30 health |
| SummoningStartingDeck | 3 SummonFamiliar, 2 SummonWisp, 1 Strike, 2 Guard, 1 PackMark, 1 SharedBreath | FamiliarsCovenant, 30/30 health, +1 creature attack |

WaxCharm is preserved from the earlier temporary magic starter and is not currently
assigned to a selected starter or reward/shop pool. The implemented templates use
the agreed first content batch; their numerical balance still requires playtesting. The legacy
StartingDeck.asset is preserved for existing references and direct standalone
Battle/RunDeck defaults; it is not the new menu roster.

Authoring in Unity (stop Play Mode first):

1. Create a template via Assets > Create > Card Game > Starting Deck. Set its unique
   Id, name, description, shared Catalog, Cards with positive Copies, and Starting
   Pacts. Use one entry per card identity. Empty Starting Pacts is supported.
2. Create a list via Assets > Create > Card Game > Starting Deck List, or edit
   Configuration/StartingDecks.asset. Add templates and arrange them in menu order.
3. Use Validate Configuration on the list. To use a different list, assign it to
   Run Flow Controller > Starting Deck List in MainMenu. Existing defaults require
   no scene, prefab or Inspector rewiring.
4. Add/reorder templates by editing the list; editing a template's composition
   affects new runs, without changing an existing run's deck. Start a fresh Play
   session after editing configuration; live asset editing is not supported.

Manual verification: open MainMenu, browse all three templates and compare card
counts and pact descriptions to the Inspector. Start each in a separate run and
confirm the exact ten-card composition, initial 30/30 health for all three, and
starting passive in Dungeon. Check 3 mana in the first battle. Purchased/reward
cards must not alter the template. Temporarily add a fourth template or remove
entries down to one to verify list-driven navigation; restore the roster afterward.
Scroll the previews with long content. Actual Unity layout, scrolling, import and
Play Mode require manual verification; automated checks cover independent rules.

Files for the selection stage:

- New script: Assets/Scripts/Decks/StartingDeckListDefinition.cs and its .meta.
- New configuration assets under Assets/Data/Resources/Prototype/Configuration:
  StartingDecks.asset, PhysicalStartingDeck.asset, MagicStartingDeck.asset,
  SummoningStartingDeck.asset, each with a .meta.
- New pact: Assets/Data/Resources/Prototype/Pacts/WaxCharm.asset and its .meta.
- Modified scripts: Core/RunFlowController.cs, Cards/PrototypeContent.cs,
  UI/MainMenuSceneController.cs; this Battle/BattleRules.md is updated too.
  No files were deleted. Existing templates, .meta files, scenes, prefabs,
  packages and ProjectSettings were preserved.

## Shops, prices and purchases

ShopDefinition is a ScriptableObject with Display Name, Offer Count (1–6), and a
Products pool. Each ShopProductDefinition has a unique Id, Type and positive gold
Price. Card products reference a CardDefinition, pact products a PactDefinition,
and healing products have a positive Heal Amount. Gold prices belong to shop
products; a card's mana/health play cost is independent and remains unchanged.

Each FloorDefinition now requires a Shop reference. The supplied floors share
Assets/Data/Resources/Prototype/Configuration/Shop.asset, but different shop assets
can be assigned for different floors. Dungeon startup validates product references,
prices and card membership in the shared run catalog. Duplicate product IDs and
repeated card/pact identities within one shop pool are rejected. An empty Products
pool is valid: a player can always leave an empty shop.

Entering a shop creates one ShopVisit owned by the run controller. It samples up
to Offer Count distinct products uniformly without replacement, excluding already
owned pact IDs. The visit is generated at entry, so pacts acquired in earlier
events or fights are considered. There is no guaranteed category or rarity roll in
this stage; add products/prices to author the pool. The same card may already exist
in the run deck and can still be purchased. Repeated card/pact entries in the pool
cannot be used to multiply their odds.

Each ShopOffer snapshots its product identity, type, price and heal amount, with
static card/pact references and a visit-local sold-out flag. Entering again, buying
or rebuilding the Dungeon screen does not reroll or replenish stock. Each position,
including healing, can be bought once. Several different positions may be bought
while visiting. Other floors generate independent stock, even when they share the
same ShopDefinition. No sold-out flags or current stock are stored in assets.

ShopVisit.CanBuy checks room/run ownership, entry, offered-instance identity,
sold-out state, pact ownership, current health and gold. A state preview detects
pact stat overflow before spending. An unavailable purchase changes neither run
resources nor stock. A valid purchase spends its exact price and grants one card,
one pact or capped healing. MaxHealth pacts do not heal by themselves. Healing at
full health is disabled. An already owned pact cannot be charged again, including
ownership acquired after stock creation.

RunFlowController.BuyShopOffer also rejects calls from another room or during a
battle. Sold offers remain visible and disabled after scene reloads; old room or
offer callbacks cannot buy from the next shop. Leaving without a purchase is always
allowed for a living witch, advances one room and clears the active visit. A new
run resets stock, messages and run resources. Purchased cards, health and pacts
persist to subsequent battles, and purchased pacts are excluded from later rewards.
There is no disk save, restock, selling, card removal or discount system in this stage.

Temporary default content: the shop is named Крамниця за завісою. Five positions
are sampled from seven products: Strike 25 gold, Guard 25, SummonFamiliar 35,
BloodSpark 40, BloodCovenant 70, FeralCovenant 100, and healing up to 12 health for
20 gold. These prices and assortment are test balance values, not final economy.

To configure in Unity (stop Play Mode first):

1. Select Configuration/Shop.asset, or create one via Assets > Create > Card Game >
   Shop. Set Display Name and Offer Count, then add products with distinct Ids.
2. Choose Card/Pact/Heal, enter a positive gold Price, and assign the corresponding
   card/pact or Heal Amount. Register cards in CardCatalog. Unused type-specific
   reference fields do not affect the product.
3. Assign the shop asset to the desired Floor asset's Shop field. Use Validate
   Configuration, then start a new run from MainMenu. Existing defaults need no
   scene, prefab or Inspector rewiring.

Manual verification: visit the floor's shop, confirm visible prices and disabled
offers when gold is insufficient. With enough gold, buy a card: gold must decrease
by exactly its price, deck count increase by one, and the item remain sold. Buy a
pact and verify its passive bonus and exclusion from future rewards. Wound the
witch, buy healing and confirm its cap; at full health healing must be disabled.
Buy another product, then leave without buying the remaining ones. Later rooms
must retain the purchases; a later shop must have fresh independent stock. UI
layout, Unity import and Play Mode require manual QA; rule checks run outside Unity.

Files for the shop stage:

- New scripts under Assets/Scripts/Dungeon: ShopDefinition.cs, ShopVisit.cs,
  DungeonShopView.cs, each with a new .meta.
- New asset: Assets/Data/Resources/Prototype/Configuration/Shop.asset and its .meta.
- Modified scripts: Core/RunFlowController.cs, Dungeon/FloorDefinition.cs,
  Dungeon/DungeonDefinition.cs, Dungeon/DungeonRoom.cs, Dungeon/DungeonSceneController.cs.
- Modified data: Floors/Floor1.asset, Floor2.asset, Floor3.asset, plus this
  Battle/BattleRules.md. No files were deleted; existing .meta files, scenes,
  prefabs, packages and ProjectSettings were preserved.

## Random dungeon events

DungeonEventDefinition is a ScriptableObject with unique Id, Display Name,
Description and 2–4 authored choices. Each EventChoiceDefinition has Text,
Result Text, Conditions and an ordered Effects list. Every event must include
one unconditional choice with no effects, so a living player can always leave.

FloorDefinition now requires a nonempty Events pool. An event room selects one
event uniformly from its own floor when generating the route, with replacement.
The selected asset stays on DungeonRoom.Event; revisiting/reloading the screen
does not reroll it. Shops and combat rooms have no event. Events may be shared
across floors, but different assets cannot share an Id. Real run startup also
checks that event reward/condition cards belong to the starting deck's catalog.

All listed conditions must be true when the choice is made:

| Condition | Requirement |
| --- | --- |
| GoldAtLeast / HealthAtLeast | Current resource >= positive Amount |
| HasCard | Run deck contains the referenced card Id |
| HasPact / LacksPact | Run owns / does not own the referenced pact Id |

Supported ordered effects:

| Effect | Consequence |
| --- | --- |
| AddGold / SpendGold | Add Amount / require and spend Amount |
| Heal | Restore Amount up to current maximum health |
| Damage | Lose Amount health, clamped at zero |
| AddCard | Add the referenced card to the run deck, Amount = 1 |
| AddPact | Acquire the referenced unique pact, Amount = 1 |

Use multiple AddCard entries to grant several cards. Conditions check the original
run state; effects then resolve in list order. For example, AddGold can fund a later
SpendGold, and MaxHealth pacts affect the cap of later healing. Pact acquisition
does not itself heal. Owned pact rewards are unavailable even without LacksPact;
they cannot charge gold/health again. Ordinary duplicate cards are allowed.

EventResolver preflights the full sequence on an independent RunState preview.
An unmet condition, unaffordable later payment, duplicate pact or resource overflow
leaves real health, deck, gold and pacts unchanged. Invalid content configuration
raises an explicit error instead of being hidden. Preview state shares only static
assets and the route reference; it never advances the route. A valid choice applies
its deterministic effects to the real run once via RunFlowController.

Lethal health payment is allowed. The UI marks it as lethal; zero health ends the
run immediately, without later healing, cards, gold or pacts in the sequence. A
dead witch cannot continue the room or select another choice. Conditions can require
more health than the payment if the author wants to prevent lethal choices.

The existing Dungeon scene dispatches entered event rooms to DungeonEventView.
The screen shows story, current resources, conditions and effect summaries. Disabled
choices show why they are unavailable. After choosing, it shows Result Text and
updated resources, with Continue for a living witch or Main Menu after death.
RunFlowController stores resolution against the room instance, not the shared event
asset. Double clicks and stale callbacks cannot claim another outcome, even in a
later room using the same event. CompleteNonCombatRoom refuses unresolved events;
after a choice it advances exactly once. This remains in-memory progress only.

Sample occult events (temporary content and balance):

- MoonWell / Криниця місячної води: pay 15 gold, heal up to 15, or leave.
- AshManuscript / Рукопис у попелі: require at least 5 health, pay 4 and gain
  BloodSpark; alternatively take 20 gold, or leave.
- RootWhispers / Голос під корінням: pay 6 health for BloodCovenant if unowned;
  existing owners can instead receive 12 gold. Leaving is always available. The
  first choice can kill a witch with 6 or less health before the pact is granted.

The active floor uses MoonWell/AshManuscript/RootWhispers. Preserved optional Floor2 uses
AshManuscript/RootWhispers and Floor3 MoonWell/RootWhispers. Event room frequency remains the existing 25% roll in slots
other than the guaranteed shop and boss; no event is guaranteed on every floor.

Authoring in Unity (stop Play Mode first):

1. Use Assets > Create > Card Game > Dungeon Event. Set Id/name/description and
   2–4 Choices; each needs Text and Result Text.
2. Add required Conditions and ordered Effects. Set Amount for resource effects;
   for AddCard/AddPact use Amount 1 and the corresponding asset reference. Register
   any card used by the event in CardCatalog. Other unused reference fields do not
   affect the choice.
3. Include a leave choice with empty Conditions and Effects. Add the event once to
   the desired Floor asset's Events list. Use Validate Configuration on the event
   and Dungeon asset, then start a fresh run from MainMenu.
4. No scene or Inspector rewiring is required for the supplied defaults. To test
   one event specifically, temporarily make it the only event in a floor's Events
   pool; restore the pool afterward. This changes content, not event room frequency.

Manual checks: enter an event with insufficient gold; the paid choice must be
disabled with a reason, while leaving works. Obtain gold, revisit a MoonWell in a
new room, pay and check gold/healing in the result and later Dungeon/Battle screens.
Choose BloodSpark in AshManuscript and confirm it joins the next combat deck.
Acquire BloodCovenant in RootWhispers: maximum health rises without healing and the
pact must be absent from later battle rewards. Repeated selection cannot apply
again. At <=6 health its sacrifice option should warn about death and end the run.
Unity import, layout, Inspector and Play Mode still require manual verification.

Files for the event stage:

- New scripts under Assets/Scripts/Dungeon: EventChoiceDefinition.cs,
  DungeonEventDefinition.cs, EventResolver.cs, DungeonEventView.cs, each with a .meta.
- New assets under Assets/Data/Resources/Prototype/Events: MoonWell.asset,
  AshManuscript.asset, RootWhispers.asset, each with a .meta; Events.meta is new.
- Modified scripts: Core/RunState.cs, Core/RunFlowController.cs,
  Dungeon/FloorDefinition.cs, Dungeon/DungeonDefinition.cs, Dungeon/DungeonRoom.cs,
  Dungeon/DungeonProgress.cs and Dungeon/DungeonSceneController.cs.
- Modified data: Floors/Floor1.asset, Floor2.asset, Floor3.asset. This
  Battle/BattleRules.md is updated. No files were deleted; existing .meta files,
  scenes, prefabs, packages and ProjectSettings were preserved.

## Configurable encounters and floor bosses

Static content is authored with three ScriptableObject types:

- EncounterDefinition: unique Id, Display Name and an ordered Enemies array of
  1–7 CreatureDefinition references. Repeated references are allowed: each slot
  becomes an independent runtime creature. Stats and abilities come from the
  existing creature definitions; encounter selection does not scale them implicitly.
- FloorDefinition: unique Id, Display Name, a nonempty Encounters pool and one Boss
  encounter. Ordinary encounters are selected uniformly with replacement, so rooms
  may repeat a formation. Boss encounters cannot appear in that floor's normal pool.
- DungeonDefinition: one or more distinct floor assets in traversal order. The
  last configured floor's boss is final because of its position in the generated route.

The default root is Assets/Data/Resources/Prototype/Configuration/Dungeon.asset.
RunFlowController has an optional Dungeon Definition Inspector override. StartNewRun
validates the entire configured content and assigns encounters once while generating
the route. Each room retains its Floor and Encounter references across scene changes.
Shop/event rooms have no encounter. RunFlowController.CreateBattle uses the current
room's formation; it never chooses another encounter or falls back to a hard-coded
enemy list. The direct standalone Battle scene uses floor 1's first regular encounter.
The layout-only Generate(random) overload remains available for independent rule
checks; a real run uses Generate(random, dungeonDefinition).

Validation rejects missing/invalid creatures, empty or oversized formations, absent
bosses, empty pools, duplicate encounter IDs within a floor, repeated floor IDs, and
different encounter assets sharing an ID across floors. Sharing the same encounter
asset between floors is allowed. Bad configuration raises an explicit error before
a new run is published. Assets never store wounds, attack readiness or run progress.

The supplied assets are temporary test content, not final themes or balance.
Only Floor1 is active by default; Floor2/Floor3 remain available for expansion:

| Floor | Regular formations | Boss formation |
| --- | --- | --- |
| 1 | Five abbey formations described above | MotherWick (2 attack, 20 health) + two 0/4 servants |
| 2 | hound/thrall/hound; 2 thralls + 2 hounds | thrall + TestBoss2 (3 attack, 18 health) + hound |
| 3 | 2 thralls + 3 hounds; 4 thralls + 3 hounds | thrall/hound/TestBoss3 (4 attack, 24 health)/hound/thrall |

Boss encounters follow normal combat rules: all enemies must die, and simultaneous
witch/last-enemy death is defeat. After each boss victory, choose/skip the normal
reward and return. Earlier configured floors advance; the last shows the final victory summary and
cannot start another room. There is no additional boss AI or exclusive reward pool
in this stage. Actual themes, enemy abilities and difficulty balance remain content work.

To author content in Unity (stop Play Mode first):

1. Create creatures via Assets > Create > Card Game > Creature, setting Id, name,
   attack, health and optional abilities.
2. Create an Encounter via Assets > Create > Card Game > Encounter. Set a unique
   Id/name and drag creatures into Enemies in desired board order (1–7 slots).
3. Create a Dungeon Floor via Assets > Create > Card Game > Dungeon Floor. Set
   Id/name, assign regular Encounters, and assign a separate encounter to Boss.
4. Create a Dungeon via Assets > Create > Card Game > Dungeon; assign one or more
   floors in order. For defaults edit the supplied Dungeon.asset; for an alternate
   root assign it to Run Flow Controller > Dungeon Definition in MainMenu.
5. Use Validate Configuration on the root asset, then start a new run. No scene or
   prefab rewiring is needed for the supplied defaults. Editing assets mid-run is
   not a supported way to test a new configuration; begin a fresh run.

Manual verification: edit a regular encounter's Enemies array and start from
MainMenu. Check the floor name in Dungeon, encounter name in Battle, enemy count,
order and stats. Room 10 must use that floor's configured Boss rather than a regular
roll. Complete the last configured floor's boss and reward choice: the summary must show victory with
no next-room action. Losing to that boss must still end in defeat. Automatic checks
cover these rules outside Unity; Unity import, Inspector and Play Mode need manual QA.

Files for this stage:

- New scripts under Assets/Scripts/Dungeon: EncounterDefinition.cs,
  FloorDefinition.cs, DungeonDefinition.cs, each with a new .meta.
- New data under Assets/Data/Resources/Prototype: Configuration/Dungeon.asset;
  Floors/Floor1.asset, Floor2.asset, Floor3.asset;
  Encounters/Floor1Patrol.asset, Floor1Pack.asset, Floor1Boss.asset,
  Floor2Patrol.asset, Floor2Pack.asset, Floor2Boss.asset,
  Floor3Patrol.asset, Floor3Pack.asset, Floor3Boss.asset;
  Creatures/TestBoss1.asset, TestBoss2.asset, TestBoss3.asset.
  Every new asset has a new .meta; the new Encounters and Floors folders also have .meta files.
- Modified scripts: Dungeon/DungeonProgress.cs, Dungeon/DungeonRoom.cs,
  Core/RunFlowController.cs, Cards/PrototypeContent.cs,
  Dungeon/DungeonSceneController.cs, Battle/BattleSceneController.cs.
  This Battle/BattleRules.md is updated as well. No files were deleted and no
  existing .meta, scene, prefab, package or ProjectSettings files were modified.

## Linear dungeon structure

RunState owns a DungeonProgress instance, generated once for each new run. The
route has ten rooms per configured floor (one floor in the default prototype). Each floor has exactly one Shop in a random
position 1–9 and exactly one Boss at position 10. The remaining eight positions
independently roll Battle (75%) or Event (25%); these are provisional generation
values, not a guarantee that every floor contains an event. There are no branches
or player-selected destinations. DungeonProgress.Generate accepts a System.Random
for reproducible seeded rule checks. Loading scenes never regenerates the route.

DungeonRoom holds immutable floor/room numbers and type. Room 10 of the last
configured floor is the final boss. DungeonProgress tracks the current room, entered state and completed count.
The Dungeon screen shows the current floor, room, progress and all ten room types
on that floor. The current room is bracketed and completed rooms have a + prefix.

RunFlowController.EnterCurrentRoom dispatches combat rooms to Battle and noncombat
rooms to a visit screen in the existing Dungeon scene. StartBattle refuses shops,
events, already entered rooms, active battles, dead runs and completed routes.
CreateBattle requires an entered combat room. Battle/boss rooms advance only via
ReturnToDungeon after victory has been recorded and the reward chosen or skipped.
Repeated entry, completion and return calls cannot skip rooms or repeat rewards.
Defeat leaves the current room uncompleted and ends further progression.

Completing a nonfinal boss room advances to room 1 of the next configured floor.
After the final boss, resolve the usual reward and select Run Summary. Dungeon
shows the victory result with the actual room total (10/10 by default) and a Main Menu button; no further room
can start. Health, cards, gold and pacts persist throughout the route. Starting a
new run creates a fresh layout and clears the old run's progress. This is in-memory
progress only; disk saves are a later feature.

Shops use the assortment and purchase rules above; event rooms use their choices
and run consequences.
Boss rooms use their floor's configured boss encounter and
the common reward pool. The active abbey theme is implemented above; balance and later floor themes remain content
work. No scene, prefab or package changes are required for the supplied defaults.

Manual verification in Unity:

1. Start from MainMenu. Confirm floor 1, room 1, a ten-room route, one Shop and a
   Boss at room 10. Enter the current room; only that room is accessible.
2. In a Shop, buy available items or leave without purchases; Continue advances
   one room. In an Event, resolve a choice before continuing. In combat,
   win and choose/skip a reward;
   Return to Dungeon advances one room while retaining run resources.
3. Complete room 10. In the default prototype, its boss leads after rewards to the
   victory summary with no next-room action. Expanded configurations advance until the last floor.
4. Lose a battle: no progression or victory reward. Return to MainMenu, start
   again and confirm a fresh route at floor 1, room 1, with reset run resources.

## Victory rewards

The existing CardRewards asset now configures both cards and pacts. No scene or
prefab rewiring is required. Defaults are provisional balance values:

- Guaranteed Gold: 20, credited once immediately after victory, before choosing.
- Pact Chance: 0.2 per choice. A pact replaces a card in that slot; several pact
  choices are possible. Zero disables pacts entirely.
- Card Rarity Weights and Pact Rarity Weights: Common 70, Rare 22, Epic 7,
  Legendary 1, configured independently. These are weights, not fixed percentages
  when some rarity buckets are empty or exhausted.

For each slot, first select card/pact, then a nonempty rarity bucket by its weight,
then an asset uniformly inside that bucket. More assets of one rarity do not raise
that rarity's total probability. Zero-weight rarities are excluded. Empty buckets
are omitted and remaining weights are normalized. An unavailable category falls
back to the other eligible category (pacts must still be enabled). The offer has
up to three distinct assets and may be smaller if content is exhausted.

Owned pact IDs, including starting pacts, are excluded. Cards already in the run
deck remain eligible. Claiming one offered option either adds a card to the deck
or applies a pact outside the deck; no second claim is allowed. Pact ownership is
checked again on claim. Skip finalizes the offer and retains all victory gold.
An empty offer still grants gold and allows skipping. Defeat grants no rewards.
Repeated battle completion cannot reroll choices, credit gold again or overwrite
run stats after acquiring a pact. Offers and gold persist across scene navigation
within this in-memory run; this does not implement saving to disk.

Configuration: select Assets/Data/Resources/Prototype/Configuration/CardRewards.asset.
Edit Cards, Pacts, Guaranteed Gold, Pact Chance, and both rarity weight groups;
use its Inspector context menu Validate Configuration, then start a new run.
The default Pacts list references BloodCovenant and FeralCovenant. Pacts do not
need card catalog entries. Existing serialized asset and scene references are preserved.

Manual verification in Unity:

1. Start from MainMenu, win a battle. Confirm +20 gold and three choices; skip,
   return to Dungeon and confirm gold remains. Win again: gold should reach 40.
2. Temporarily set Pact Chance to 1 on CardRewards and start a new run. With the
   two default pacts expect two pact choices and one card. Choose a pact; confirm
   the deck count is unchanged and its passive bonus appears in Dungeon.
3. Win the next battle: the acquired pact must be absent. Acquire the other pact;
   later offers should contain cards only. Starting pacts are also excluded.
4. Set Pact Chance to 0 to verify card-only offers. Set a rarity's weight to 0
   to exclude it. Restore the default settings after testing.
5. Lose a battle: no reward overlay or additional gold. Directly opening Battle
   also supports local gold/pact selection, but does not create a persistent run.

## Creature abilities and temporary stat statuses

CreatureDefinition has an Abilities array. Each entry has a display name, trigger
(OnSummon, OnAttack or OnDeath), and an ordered Effects list using the same effect
definitions as cards. Existing creature assets default to an empty array; no new
abilities are automatically assigned to prototype content.

Trigger timing:

- OnSummon is queued after a creature is added to its board. For a multi-summon
  effect, all creatures are placed first, then their abilities resolve in board order.
  The initial encounter formation is setup, not a summon event.
- OnAttack is queued after the active attack and simultaneous retaliation. Defending
  does not fire OnAttack or consume a player's attack. The event remains valid if the
  attacker died during combat, but effects targeting its dead Source skip it.
- OnDeath is queued once, after all dead creatures from the current effect/combat
  are removed and their slots freed. Simultaneous deaths use allied board order,
  then enemy board order. Attack abilities enter the queue before those death abilities.

The queue is FIFO. An ability finishes its own Effects before child events queued
by those effects execute. The queue then drains before the parent card continues
to its next effect. Victory waits for all pending events: a last enemy's death
ability may summon a replacement. Witch death always ends resolution immediately
after the current group effect and cannot be undone by pending healing. Newly born
enemies do not join an enemy attack order that is already running.

Abilities cannot request SelectedAlly/SelectedEnemy. In addition to absolute Witch
and existing group targets, they support these automatic relative targets:

| Target | Meaning |
| --- | --- |
| Source | The ability's creature, if still alive |
| AttackTarget | Actual defender; only on OnAttack. May be the witch for an enemy attack |
| FriendlyCreatures / OpposingCreatures | Living creatures on the source's side / other side |
| FriendlyCharacters / OpposingCharacters | Same groups, including the witch on her side |
| FriendlyBoard / OpposingBoard | Summon destination relative to the source |

Stat changes/statuses target creatures only; when AttackTarget is the witch they
do nothing. Summon abilities use only remaining slots if the destination board is
full, unlike card summons which are preflighted for full capacity. Recursive summon
asset references are validated without recursive stack overflow. A limit of 128
triggered abilities per action surfaces cyclic content explicitly; card and player
creature-attack preflight rejects such a chain before changing real state. An invalid
chain encountered during automatic enemy/turn processing raises a configuration error.

Create a reusable StatusDefinition with `Assets > Create > Card Game > Status`.
Set unique Id, Display Name, signed Attack Change/Health Change, and Duration Turns
(at least 1). Apply it through Effect = ApplyStatus, Amount = 1, a creature target,
and the Status reference. Each entry applies one independent stack. This foundation
currently covers temporary creature stats, not witch statuses or periodic effects.

The duration decrements at the end of the affected creature's side's turn, including
the current turn if applied during it. Duration 1 means until the nearest such turn
end; Duration 2 can preserve a newly summoned ally's bonus through its next attack
turn. Repeated applications add their modifiers and keep independent clocks. All
statuses on the side tick first, then expiration deaths and abilities resolve.

Base stats, temporary modifiers and wounds are stored separately. Displayed attack
and maximum health clamp to [0, int.MaxValue]; removing a debuff restores the exact
underlying value. Permanent ModifyStats changes survive expiration. Health changes
preserve wounds. Expiring bonus health can therefore kill a wounded creature and
trigger OnDeath. A dead creature is removed and cannot later recover on status expiry.
Status duration and all stat changes belong only to the current battle, never assets
or the run. Healing/buffs do not refresh attack readiness.

UI shows status counts on creatures, recent executed abilities in the left panel,
and up to three status names/durations for the selected creature. Future intentions
remain hidden.

Manual verification in Unity (temporary changes to existing test assets):

1. Open `Assets/Data/Resources/Prototype/Creatures/AshFamiliar.asset`. Add an Abilities
   entry named `Test birth`, Trigger OnSummon, with Effect Block / Target Witch / Amount 2.
2. Start a run from MainMenu and play SummonFamiliar. The witch should gain 2 block
   once; the left log should list that birth ability.
3. Create a Status asset with Attack Change +2, Health Change 0, Duration Turns 1.
   On a test card, add ApplyStatus / SelectedAlly / Amount 1 and assign that asset.
   Register the card in the catalog and starting deck as usual.
4. Apply it to a ready ally, inspect the increased attack and use its attack. End the
   turn: the status should disappear and base attack return. For a newly summoned
   ally use Duration Turns 2 if the bonus should last until its first attack turn.
5. Additional ability entries with OnAttack / Damage / AttackTarget or OnDeath /
   Heal / Witch can be configured through the same Effects list. Revert test content
   after checking; no scene or prefab rewiring is required.

## Ordered card effects and targets

CardDefinition now contains an ordered Effects array. Each entry defines Effect,
Target and Amount, plus Creature for summoning or signed Attack Change / Health
Change for stat modification. The display description is still authored separately.

Supported effects:

| Effect | Targets | Parameters |
| --- | --- | --- |
| Damage, Heal, Block | Witch, SelectedAlly, SelectedEnemy, AllAllies, AllEnemies, AllCreatures, AllFriendly, AllCharacters | Nonnegative Amount |
| Draw | Witch | Number of cards to draw |
| ModifyStats | SelectedAlly, SelectedEnemy, AllAllies, AllEnemies, AllCreatures | Signed Attack Change and Health Change |
| ApplyStatus | Same creature targets | Status reference, Amount 1 |
| Summon | AlliedBoard | Positive Amount (number of creatures), Creature definition |

AllFriendly includes the witch and living allies. AllCharacters includes both sides
and the witch; AllCreatures excludes the witch. Witch and group targets require no
manual selection. A card may require one chosen ally and one chosen enemy; all effects
using SelectedAlly share that Id, and all SelectedEnemy effects share the other Id.
Both must be alive on their respective side before the card can be played. An exhausted
ally is still a valid healing/buff target. Selecting the card then either side of the
board gathers the required targets; Cancel spends nothing.

Action resolution order:

1. Validate card data, required selected targets and available payment resource.
2. Preview the sequence on independent creature copies, including health payment,
   to check board capacity and arithmetic bounds. This preview never draws, changes
   the real piles or consumes their random stream. An illegal sequence changes no state.
3. Pay once and remove the card from hand. Lethal health payment discards it and loses
   immediately, without executing effects.
4. Resolve Effects from top to bottom. Each group uses current living targets, so a
   group buff after a summon affects the new creature. Finish a group effect on every
   member before removing dead creatures. A selected creature killed by an earlier
   effect is skipped later; it is never replaced or resurrected.
5. A dead witch stops subsequent effects. Otherwise all effects finish, even if the
   last enemy has already died. This allows damage + draw or damage + self-damage to
   resolve fully. At the end, discard the played card once and evaluate the outcome;
   witch death takes priority over victory.

Draw takes cards from the draw pile and reshuffles only the existing discard when
needed; it stops if neither has cards. The card currently resolving is not yet in
the discard, so it cannot draw itself. There is no hand cap; the hand scrolls
horizontally when it exceeds the viewport. The opening/turn draw remains five cards.

Stat changes last for this battle. Attack is clamped at zero. Health Change adjusts
both maximum and current health by the same signed amount, retaining existing damage;
zero current/max health kills the creature. Healing is capped at the new maximum.
Creature block absorbs damage just like the witch's, and clears at the start of its
side's next turn. Readiness is not refreshed by healing, block or stat changes.
Summon cards must contain at least one Summon effect; they may also draw, heal or
apply other effects. Other card categories cannot contain Summon.

Authoring examples (create/configure assets, then register in catalog/deck/pool):

- Damage + draw: Effects[0] = Damage / SelectedEnemy / Amount 6;
  Effects[1] = Draw / Witch / Amount 1. Cost is charged only once.
- Heal an ally: Heal / SelectedAlly / Amount 4.
- Group buff: ModifyStats / AllAllies / Attack Change 1 / Health Change 2.
- Summon then buff: Summon / AlliedBoard / Amount 1 / Creature AshFamiliar,
  followed by the group buff above.

All four existing card assets have been converted in place, preserving their GUIDs
and behavior. Legacy single-effect fields remain hidden for compatibility with other
user-authored assets; use the Card asset context menu `Migrate Legacy Effect` to
populate its Effects array and save. Newly created cards require a nonempty Effects
array. Existing scenes and Inspector references require no manual rewiring.

## Card types, costs and rarity presentation

Each CardDefinition has one category (PhysicalAction, Spell, Summon), a cost paid
with mana or health, and Common/Rare/Epic/Legendary rarity. PactDefinition has the
same four rarity levels, but pacts are passive rewards rather than playable cards.
Category is independent of rarity: a physical action and spell with the same rarity
use the same colors. Higher rarity does not automatically scale numbers; strength
is authored through cost, effects and creature stats. Reward rarity weights are
configured separately on CardRewards.

RarityPresentation is the shared UI palette: grey for common, blue for rare, purple
for epic and gold for legendary. Card backgrounds in both hand and rewards use it.
Unavailable cards darken their rarity color; targeting selection uses an outline
instead of replacing the rarity background. Pact labels in Dungeon use matching
accent colors. Card type and price are shown as text rather than encoded in color.

Cards now support sequences of Damage, Block, Summon, Heal, Draw and ModifyStats as
described above. Healing never revives a dead target. To author a healing spell,
create a Card, choose Category = Spell, add a Heal entry to Effects and set its Target
and Amount, then configure Cost Resource, Cost and Rarity. Register it in the catalog
and desired deck/reward pool. Creature abilities and temporary stat statuses are described above.

To check colors, change Rarity on any existing Card asset and start a new battle;
hand cards and offered rewards should use the new palette without changing their
category or stats. No scene or Inspector-reference wiring changes are required.

## Configurable card content foundation

Three ScriptableObject assets replace the hard-coded starter and reward card lists:

- `Assets/Data/Resources/Prototype/Configuration/CardCatalog.asset`: four current
  cards, each registered once with a unique Id. Registration alone does not put a card
  into a deck or rewards.
- `StartingDeck.asset` in the same folder: legacy standalone prototype deck with
  four Strikes, three Guards, three SummonFamiliars and an empty Starting Pacts list.
  MainMenu now uses the configurable StartingDecks roster described above.
- `CardRewards.asset`: four current cards including BloodSpark, which is not in the
  starting deck, plus two passive pacts. Up to three distinct choices are sampled
  using the victory reward settings described above.

Creating a new card with an existing effect:

1. Use `Assets > Create > Card Game > Card`, configure its unique Id and card data.
2. Add that asset to the Cards array in CardCatalog.
3. To include it in a starting deck, add one entry in that template's Cards array and
   set Copies. Use one entry per card, not repeated entries.
4. To make it eligible for rewards, add it once to CardRewards' Cards array.
5. Use the asset's Inspector context menu `Validate Configuration` to check a catalog,
   deck or reward pool before entering Play Mode. StartNewRun also validates them.

Create additional templates through `Assets > Create > Card Game > Starting Deck`
or `Card Reward Pool`. Both must reference the same catalog for a given run. Templates
have display names/descriptions, copy counts and starting pacts; none contain mutable
run progress. Editing a template affects newly started runs, not the deck already in
play. Creating new mechanics still requires implementing their rules.

RunFlowController exposes optional Starting Deck List, legacy Starting Deck and Reward
Pool Inspector overrides. With no overrides it loads the menu roster and reward pool
through PrototypeContent. Its original
Starting Pacts field remains available as additional starting pacts for compatibility;
duplicate pact Ids across it and the deck template are applied once. MainMenu shows
the selected deck, composition and effective starting pacts. No manual scene wiring is required for defaults.

The reward offer is generated exactly once on victory. Refreshing UI or calling battle
completion again cannot reroll it. Only one offered card or pact can be claimed;
Skip finalizes the choice without either. A smaller pool offers fewer choices, and
an empty pool still allows skipping and continuing with guaranteed gold. The pool
and catalog are never consumed or modified when drawing an offer.

Verification: change a copy count in a listed template and select it in MainMenu;
check the deck total in Dungeon. Change CardRewards membership, win a new encounter
and confirm only those cards appear. Skip and confirm the deck total stays unchanged.
For reward-only content, keep the card out of selectable templates and in CardRewards.

## Run progress and passive pacts (development stage 6)

RunState owns the run deck, current/maximum witch health, gold and acquired pacts.
A fresh run starts at 30/30 health and zero gold. BattleModel receives a snapshot
of health and creature-damage bonuses; it does not mutate the run during combat.
RunFlowController records final health exactly once after an encounter completes,
before card rewards or returning to Dungeon. Damage and health costs therefore
carry to the next encounter. New battles reset mana to 3/3, block to zero, the allied
board and turn counter. A zero-health run cannot start another battle. Ending or
restarting the run discards its progress; saving to disk is still out of scope.

Pacts are owned outside the deck and do not enter draw/hand/discard piles. Duplicate
pact Ids are rejected. Different pacts with the same bonus add together. Acquiring
a MaxHealth pact increases only the maximum, not current health. Starting pacts are
applied before a fresh run is filled to its initial maximum health. Healing is capped
at the current maximum and cannot revive a defeated run.

AlliedCreatureDamage is applied once to the attack of each summoned ally for that
battle. This also affects retaliation. It does not change card damage, enemy attack,
or CreatureDefinition assets. Pact acquisition via RunFlowController is restricted
to between battles. Acquiring a pact after a battle cannot be overwritten by repeated
battle-completion callbacks.

Gold has validated add/spend operations, is retained between scenes, and is displayed
in Battle and Dungeon. Automatic victory gold and random pact choices are configured
by CardRewards as described in Victory rewards above.

Manual pact verification in Unity:

1. Stop Play Mode and open `Assets/Scenes/MainMenu.unity`.
2. Select `Run Flow Controller` and find `Starting Pacts` on its RunFlowController component.
3. Set Size to 2. Drag `Assets/Data/Resources/Prototype/Pacts/BloodCovenant.asset`
   and `FeralCovenant.asset` into the two elements (leave no empty elements).
4. Start Play Mode from MainMenu. Dungeon should show 40/40 health and two pacts.
5. Enter Battle and summon a familiar. It should have 7 attack (2 base + 5 bonus).
6. Take damage, win, choose a reward and return to Dungeon. The remaining health
   must be retained. Start another encounter: same health, 3/3 mana and an empty allied board.

The Starting Pacts array defaults to empty; setting it is only needed for this test.

## Enemy target selection (development stage 5)

Each living enemy attacks once in board order. Before each attack, the battle model
provides context-aware policies with an isolated EnemyTurnSimulation. Gameplay uses
MctsEnemyTargetSelector to search the remaining original attackers' target choices
through the end of the current enemy turn. See ../AI/MCTS.md for the horizon,
configuration, evaluation and tests. Legacy IEnemyTargetSelector implementations
still receive the living ally Ids; RandomEnemyTargetSelector remains an A/B baseline.
Null denotes the witch. With no allies, the witch is the only target. Decisions use
their own random stream so they do not alter the shuffled card sequence.

The selector can simulate commands only on copied tactical state. BattleModel
validates the returned target and applies the combat rules to the live battle.
Invalid AI output raises an explicit error rather than damaging a different target.
A custom selector can be passed to the encounter constructor for repeatable scenarios.

Attacking the witch uses her block before health. Attacking an ally causes mutual
damage, including retaliation from newly summoned or exhausted creatures; retaliation
does not consume the ally's player-turn attack. Dead creatures are removed before
the next decision. If retaliation kills the last enemy, victory occurs immediately.
Defeat takes priority if the witch is dead. Neither result starts another player turn.
Player commands are rejected during the synchronous enemy turn.

The UI shows only resolved attacks in the last enemy turn, never future intentions.
Creature numbers in that log match the numbers on their board cards. To verify in
Play Mode, summon a familiar, end the turn, and inspect its health, the enemy board
and the log. Selection is random, so an enemy may still attack the witch even when
allies are present.

## Mana progression (development stage 4)

Each battle starts with 3/3 mana. After surviving the enemy turn, the witch's maximum
mana increases by one, capped at 10, and current mana refills to that new maximum.
Turn 2 starts at 4/4; turn 8 and all later turns start at 10/10. Unspent mana does
not carry over. Cards spend current mana without changing its maximum; health-cost
cards and creature attacks do not spend mana. No refill or growth occurs after
victory or defeat. Starting another battle resets both values to 3.

The UI shows current/maximum mana and enables cards using the current amount.
To verify in Play Mode, spend mana on turn 1, end the turn, and confirm 4/4 on turn 2.

## Allied summoning and attacks (development stage 3)

The legacy standalone 10-card starter contains four Strikes, three Guards and
three SummonFamiliars; MainMenu compositions are configured per template. Each summon costs 2 mana and creates a separate AshFamiliar
(2 attack, 3 health). The played card goes to the discard pile as usual; the creature
stays on the board independently of the card being drawn again.

Allied creatures start exhausted. At the start of the next surviving player turn,
each living ally becomes ready. A ready ally may attack one living enemy once per
turn at no mana cost. Both creatures deal their attack damage before dead creatures
are removed, so a killed defender still retaliates. Damage persists between turns.
If the last enemy dies and the witch is alive, the battle is won, even when the
attacking ally also dies. A witch at zero health always loses.

There may be at most seven allies. Summoning onto a full field is rejected without
paying resources or discarding a card. Death frees the slot, but creature Ids are
never reused during the encounter. Each new battle starts with an empty allied board.

Controls: play SummonFamiliar directly from hand. Its creature initially displays
“Очікує наступного ходу”. End the turn, click a ready ally, then click an enemy.
“Скасувати вибір”, selecting a different card/ally or ending the turn cancels targeting
without consuming an attack. Enemy target selection follows the stage-5 rules above.
Mana progression follows the stage-4 rules above.

## Enemy board (development stage 2)

Encounters now come from the configured floor assets described above. The standalone
test battle starts with two Grave Thralls (1 attack, 8 health each), using floor 1's
first regular encounter. Creature definitions live beside AshFamiliar in
`Assets/Data/Resources/Prototype/Creatures/`. The explicit BattleModel constructor
accepts any formation containing one to seven valid creature definitions.

Each creature has its own CreatureState, health and stable encounter Id, even when
several creatures share the same definition. Damage cards require a living enemy
Id. Missing, invalid and dead targets are rejected before any payment or discard.
Dead creatures are removed, and victory requires an empty enemy board.

UI controls: click a damage card, then click an enemy. Use “Скасувати вибір” to
cancel without paying. Clicking a different card switches the selection; block
cards resolve immediately without a target. Ending the turn clears the selection.
The board displays seven enemy slots and seven allied slots.

Enemy intents are hidden. Each living enemy attacks once in board order after End
Turn, choosing a target using the stage-5 selector. Block absorbs attacks on the
witch. A dead enemy cannot attack; a completed battle prevents drawing a new hand.

## Data definitions (development stage 1)

The current battle now reads card names, descriptions, costs and effect amounts from
`CardDefinition` ScriptableObjects. The legacy standalone deck contains four Strikes,
three Guards and three SummonFamiliars; MainMenu uses the selectable templates above.

Assets are in `Assets/Data/Resources/Prototype/`:

- `Cards/Strike.asset`: physical action, common, 1 mana, 6 damage.
- `Cards/Guard.asset`: physical action, common, 1 mana, 5 block.
- `Cards/BloodSpark.asset`: spell, rare, 2 health, 8 damage (used in the magic test starter).
- `Cards/SummonFamiliar.asset`: summon, rare, 2 mana, references AshFamiliar.
- `Creatures/AshFamiliar.asset`: 2 attack, 3 maximum health.
- `Pacts/BloodCovenant.asset`: rare pact, +10 maximum health.

Create new assets with `Assets > Create > Card Game > Card / Creature / Pact`.
Set a unique Id, display name and the relevant cost/effect fields in the Inspector.
For a summon, Category must be Summon and Effects must contain a Summon entry with
Target = AlliedBoard, a positive Amount and a Creature reference. Rarity is explicit data: it does not automatically multiply
card strength. Tune costs, effects and stats separately.

Definitions are shared read-only configuration. RunDeck owns a separate list of
card references; BattleModel copies that list into private draw/hand/discard piles.
No current health, block, energy, attack readiness or pact ownership is stored in assets.

Health costs are supported for all card effects; paying the last health point causes
defeat before the effect resolves. The example spell is included in the magic test starter.
Random pact rewards are enabled through CardRewards; starting pacts can also be assigned.

To verify the integration in Unity: inspect Strike.asset, change Amount to 7 and
update its Description, start MainMenu, then play Strike in Battle. Enemy health
should decrease by 7. Restore both fields afterward. Existing scene references need
no manual assignment; PrototypeContent loads the starter assets through Resources.

## Goal

Play one complete encounter from the player's first turn through victory or defeat. Keep the rules deterministic and small so the battle model can be implemented and checked independently of Unity scene presentation.

## Initial rules

- A fresh run starts at 30 health before starting pacts; encounters inherit current and maximum health from the run. Enemies have individual attack and health from their creature definitions. Health cannot fall below zero.
- The player starts the battle with 3 mana capacity, gains one capacity each turn up to 10, and refills mana to capacity at the start of each turn. Unspent mana does not carry over.
- A card can be played only during the player's turn, while the player is alive, if its energy cost is affordable and any required target is alive.
- The run deck starts from the selected template's copy counts and pacts. The preserved standalone baseline has 4 Strike, 3 Guard and 3 SummonFamiliar; selectable examples are listed above.
- The deck is shuffled at battle start and the player draws 5 cards. Each card can only be played while it is in the player's hand.
- Played cards go to the discard pile. At the end of the player turn, all unplayed cards in hand are discarded.
- After the enemy attacks, a living player gains one mana capacity (up to 10), refills mana, and draws 5 cards. If the draw pile is empty, the discard pile is shuffled to form a new draw pile.
- Damage first removes block, then health. Block cannot fall below zero and is cleared at the start of the player's next turn.
- Each living enemy chooses the witch or a living ally and attacks for its attack value when the player ends the turn; intents are not displayed.
- The player wins when every enemy is dead. The player loses immediately upon reaching zero health.
- After victory, gold is credited once; the player chooses one of up to three card/pact options or skips. A card enters the run deck; a pact applies its passive bonus and is excluded from future offers. Skipping keeps the gold.
- The main menu starts a fresh run and configured route (10 rooms by default). Dungeon enters the current room; returning after a combat reward advances one room, preserving the updated deck. Completing the last configured floor's boss finishes the run.
- Losing a battle ends the run and returns to the main menu.
- After the enemy turn, if neither side has won, a new player turn begins with refilled mana and cleared block.
- Playing cards does not end the turn. The player may play any affordable sequence of cards, then choose to end the turn.
- Creature stat statuses and event abilities are supported; persistent saves are not. Deck shuffling and enemy target selection are randomized.

## Out of scope

Deck editing, more advanced enemy AI, specialized status mechanics, saved progress, and animations are later work.

## Completion checks

- The battle starts with 5 cards from the 10-card starter deck.
- An affordable card in hand spends its energy and applies its effect; playing a card not in hand changes no state.
- Played cards and the remaining hand are discarded at the expected times, and the discard pile is shuffled when the draw pile empties.
- An unaffordable card or a card played outside the player's turn changes no battle state.
- Guard block absorbs incoming damage before health and is cleared when the next player turn starts.
- Ending a turn discards the hand, resolves each surviving enemy's attack, and draws 5 new cards only if the witch survives.
- Defeating one enemy removes only that creature. Defeating the last enemy ends the encounter with victory and prevents further attacks.
- Victory generates one offer of up to three distinct eligible cards. Choosing one adds exactly one card; skipping changes no deck cards.
- Starting a new run opens the dungeon with a 10-card deck; starting an encounter loads the Battle scene with that run deck.
- Returning after a reward preserves the updated deck and advances the current room once. EncounterNumber counts combat starts, including bosses; shops and events do not increment it.
- Ending a run after defeat returns to the main menu; starting again resets the deck.
- Summoning pays the card cost, discards it and creates one exhausted ally with independent health.
- Summoning with seven living allies changes no battle state.
- A newly summoned ally cannot attack until the following player turn.
- Each ready ally can attack once per turn without paying mana; both combatants deal damage even if either dies.
- Invalid or dead attackers/targets change no state and do not consume readiness.
- A dead ally frees a slot; the next summon gets a fresh Id and is exhausted.
- Enemy target selection considers only current living allies and the witch; each surviving enemy acts once.
- An ally retaliates even when exhausted or killed by the attack. The witch's block does not protect allies.
- Ending the encounter during the enemy turn prevents remaining attacks, mana refill and drawing.
