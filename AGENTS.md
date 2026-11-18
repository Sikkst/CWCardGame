
# AGENTS.md

# 1. Project Overview

Project name: CardGamePrototype

Genre: Turn-based collectible card game with roguelike elements.

Engine: Unity 6
Language: C#

The project is a small but complete playable prototype.

The player progresses through a procedurally generated dungeon,
fights enemies using collectible cards, and receives rewards
after successful encounters.

# 2. Development Philosophy

- Prioritize simplicity and maintainability.
- Build the game incrementally.
- Avoid premature optimization.
- Avoid unnecessary abstractions and dependencies.
- Prefer readable code over clever code.
- Implement only features required by the current task.

# 3. Architecture

- Separate game logic from presentation and UI.
- Use ScriptableObjects for static game data.
- Use MonoBehaviour for Unity scene components.
- Prefer composition over inheritance.
- Keep classes focused on a single responsibility.
- Avoid unnecessary global state and singletons.
- Avoid tightly coupled systems.
- Keep AI decision-making separate from battle rules.

# 4. C# Coding Standards

- Use PascalCase for classes, methods and public properties.
- Use camelCase for local variables and parameters.
- Use _camelCase for private fields.
- Use meaningful names.
- Keep methods reasonably small.
- Avoid duplicated logic.
- Use namespaces to organize project code.
- Handle null references appropriately.
- Use XML documentation for important public APIs.

# 5. Unity Development Rules

- Do not modify Unity-generated folders.
- Do not delete or regenerate .meta files unnecessarily.
- Preserve existing scene and prefab references.
- Avoid modifying ProjectSettings without a clear reason.
- Do not introduce packages without approval.
- Avoid unnecessary Update() methods.
- Use SerializeField for Inspector references.
- Keep static data separate from runtime game state.

# 6. Project Structure

All custom game resources must be placed under:

Assets/_Project/

Organize scripts into:
- Core
- Cards
- Decks
- Battle
- AI
- Dungeon
- Rewards
- UI

Organize data, prefabs, scenes and assets
into their corresponding directories.

# 7. AI Development

The initial prototype will use a simple rule-based AI.

The architecture should allow replacing the decision-making
algorithm with Monte Carlo Tree Search (MCTS) later.

AI must not directly modify battle state.
It should select actions through the game's
established action and rule systems.

# 8. Testing and Quality

- Check for compilation errors after changes.
- Test important game logic.
- Prefer automated tests for independent game rules.
- Do not claim that Unity Editor tests were executed
  unless they were actually executed.
- Report untested functionality.
- Do not hide or suppress errors to make the project compile.

# 9. Working with the Developer

- Inspect existing code before implementing changes.
- Explain the implementation plan for non-trivial tasks.
- Do not modify unrelated files.
- Do not rewrite working systems without justification.
- Ask before introducing major architectural changes.
- Provide exact Unity Editor setup instructions
  when manual scene or Inspector changes are required.
- Report all created, modified and deleted files.
- Explain how to verify the result.

# 10. Important Restrictions

Do not implement multiple unrelated systems in one task.

Do not introduce complex frameworks without approval.

Do not implement MCTS before the basic battle system
is functional and testable.

Do not assume that scene, prefab or Inspector
configuration has been completed automatically.
