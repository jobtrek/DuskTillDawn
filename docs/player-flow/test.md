# Task: Wire ChallengeLadder into Godot

## Context

`game-core/ChallengeLadder.cs` is a demo state machine that chains **3 challenges**:

| # | Challenge      | Difficulty |
|---|----------------|------------|
| 1 | Fire           | Easy       |
| 2 | SecurityAttack | Medium     |
| 3 | Phishing email | Hard       |

**States:** `Ready → Playing → StepWon (4 s pause) → Playing … → Completed`
If a challenge's time runs out, the state becomes `Lost`.

> **Constraint:** Do not modify `game-core`. Only wire it up in Godot.

---

## 1. `dusk-till-dawn/main/Main.cs`

- [ ] Add a field and a property:
  ```csharp
  private ChallengeLadder _ladder = null!;
  public ChallengeLadder Ladder => _ladder;
  ```
- [ ] In the constructor, create `PhishingIncidents` with `0` instead of `plan.FakeEmails`, so the planner sends no phishing incidents.
- [ ] After `Phishing`, create the ladder:
  ```csharp
  _ladder = ChallengeLadder.Demo(_game, Phishing);
  ```
- [ ] At the end of `_Ready()`, call `_ladder.Start();`.
- [ ] In `_Process`:
  - Remove `_spawner.Tick(seconds);` (no random challenges during the demo).
  - Right after `_game.Tick(seconds);`, add `_ladder.Tick(seconds);`.
- [ ] Subscribe to `_ladder.StageChanged`. On `LadderStage.Lost`:
  1. Wait 3 real seconds, even if the tree is paused:
     ```csharp
     GetTree().CreateTimer(3, processAlways: true)
     ```
  2. Call `GetTree().ReloadCurrentScene()`.
  
  This restarts at challenge 1 with the SLA and points reset.

## 2. `dusk-till-dawn/main/hud_ui/Hud.cs`

> Don't modify the `.tscn` if possible. Otherwise, add a minimal `Label`.

- [ ] **Step display**, for example `1/3 · Easy · Fire in the server room · 42 s`, built from:
  - `Ladder.StepIndex + 1`
  - `Ladder.StepCount`
  - `Ladder.Step.Difficulty`
  - `Ladder.Step.Name`
  - `Ladder.Current.TimeRemaining`
- [ ] **Banner** based on `Ladder.Stage`:

  | Stage      | Message                                  | Style            |
  |------------|------------------------------------------|------------------|
  | `StepWon`  | Challenge passed! Next one…              | Default          |
  | `Lost`     | Too late! Back to the first challenge    | Red (`LossTint`) |
  | `Completed`| You fixed all 3 challenges!              | Default          |

- [ ] Reuse `ShowBanner` / `EndMessage`. Existing failure messages (SLA, 3 failures) keep priority.

## 3. Documentation

- [ ] Update `agent_context/architecture/godot-project.md`:
  - `Main` ticks `ChallengeLadder`.
  - `Hud` displays the current step.

---

## Repo rules

- C# only
- Braces everywhere
- No tests

## Verification

### Build and checks

```bash
dotnet build      dusk-till-dawn/DuskTillDawn.sln
dotnet test       dusk-till-dawn/DuskTillDawn.sln
dotnet format --verify-no-changes dusk-till-dawn/DuskTillDawn.sln
```

### Manual playtest (`scripts/run-fast.sh`)

- [ ] The fire appears at the start.
- [ ] The fire extinguisher switches to traffic.
- [ ] The Firewall in the Admin app makes the phishing email arrive.
- [ ] Reporting that email shows the victory.
- [ ] Letting a challenge expire reloads the scene to challenge 1.