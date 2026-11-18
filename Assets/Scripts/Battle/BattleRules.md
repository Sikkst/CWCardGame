# Minimal Battle Loop

## Goal

Play one complete encounter from the player's first turn through victory or defeat. Keep the rules deterministic and small so the battle model can be implemented and checked independently of Unity scene presentation.

## Initial rules

- The player and one enemy each start with 30 health. Health cannot exceed its starting maximum or fall below zero.
- The player starts each turn with 3 energy. Unspent energy does not carry over.
- A card can be played only during the player's turn, while the player is alive, if its energy cost is affordable and any required target is alive.
- The starter deck contains 6 `Strike` cards (cost 1, deal 6 damage to the enemy) and 4 `Guard` cards (cost 1, gain 5 block).
- The deck is shuffled at battle start and the player draws 5 cards. Each card can only be played while it is in the player's hand.
- Played cards go to the discard pile. At the end of the player turn, all unplayed cards in hand are discarded.
- After the enemy attack, a living player starts the next turn with 3 energy and draws 5 cards. If the draw pile is empty, the discard pile is shuffled to form a new draw pile.
- Damage first removes block, then health. Block cannot fall below zero and is cleared at the start of the player's next turn.
- The enemy has one fixed intent: deal 5 damage. It performs that intent when the player ends their turn.
- If the enemy reaches zero health before its intent resolves, the player wins immediately. If the player reaches zero health from the intent, the player loses.
- After victory, the player chooses one reward card (`Strike` or `Guard`). The selected card is added to the run deck and will be included when the next battle model is created from that deck.
- The main menu starts a new run with a fresh deck. The dungeon scene starts each encounter; after claiming a reward, the player returns to the dungeon and can start the next battle with the updated deck.
- Losing a battle ends the run and returns to the main menu.
- After the enemy intent, if neither side has won, a new player turn begins with 3 energy and cleared block.
- Playing cards does not end the turn. The player may play any affordable sequence of cards, then choose to end the turn.
- There are no status effects or persistent saves in this first slice. Deck order is shuffled, but all other battle decisions are deterministic.

## Out of scope

Deck editing, multiple enemies, enemy AI choices, status effects, saved progress, and animations are later work.

## Completion checks

- The battle starts with 5 cards from the 10-card starter deck.
- An affordable card in hand spends its energy and applies its effect; playing a card not in hand changes no state.
- Played cards and the remaining hand are discarded at the expected times, and the discard pile is shuffled when the draw pile empties.
- An unaffordable card or a card played outside the player's turn changes no battle state.
- Guard block absorbs incoming damage before health and is cleared when the next player turn starts.
- Ending a turn discards the hand, resolves the enemy's 5 damage intent, and draws 5 new cards only if both sides remain alive.
- Defeating the enemy prevents its intent from resolving; player defeat ends the encounter.
- Victory offers one Strike and one Guard; choosing either adds exactly one card to the run deck.
- Starting a new run opens the dungeon with a 10-card deck; starting an encounter loads the Battle scene with that run deck.
- Returning after a reward preserves the updated deck and increments the next encounter number.
- Ending a run after defeat returns to the main menu; starting again resets the deck.
