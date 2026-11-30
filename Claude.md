# Alchemia

Hybrid casual Merge-2 mobile game (iOS/Android). Potion/craft workshop theme.
Unity 6 (6000.0.23f1), URP. Portfolio project aimed at Homa/Lion-style studios.

## Working style (important)

- One system at a time. Finish, test, commit, then move on.
- Explain new concepts briefly (the dev is a senior Unity developer but new to editor scripting).
- Conventional commits (`feat:`, `chore:`, `polish:`, `fix:`). Flag natural commit points.
- Ask before assuming. If a file's real shape isn't known, read it first. Do not guess member names.
- Keep dependency direction clean: features depend on Board/Meta; Board/Meta never depend on features.
- Prefer editor tooling over hand-authoring repetitive data/scene setup.

## Locked design decisions

- Grid: 7x9. Items are identified by `(chainId, tier)`. **Tiers are 1-indexed.**
- Hybrid generator economy. Two-resource economy planned: coins + capped regenerating energy (only energy exists so far, as a stub).
- Generators are **off-board** (a dock at the bottom of the screen), never on the grid, never mergeable.
- Orders: small queue (3), procedural, tap-to-fulfill (NOT drag). Fulfilling removes a matching item from the board and rewards energy.
- Board-full on generate = fail the whole generation (all-or-nothing). No queueing.

## Project structure and namespaces

```
Assets/
  Scripts/
    Board/      Alchemia.Board      BoardManager, BoardView, Cell (+ItemData), ItemView, ItemViewPool, CameraBoardFitter
      Editor/   Alchemia.Board.Editor   BoardBackgroundGeneratorWindow
    Core/       GameManager, MetaManager (file lives in Core/ but is referenced via `using Alchemia.Systems`; verify namespace in file)
    Data/       Alchemia.Data       ItemRegistry, MergeItem, GeneratorData, OrderGenerationConfig
      Editor/   Alchemia.Data.Editor    MergeChainGeneratorWindow, ItemRegistryEditor, PlaceholderSpriteGenerator, IconGenerator
    Generator/  Alchemia.Generator  GeneratorManager, GeneratorSlot
    Order/      Alchemia.Order      Order, OrderManager, OrderSlotView, OrderDockController
    Systems/    Alchemia.Systems    BoardInputHandler, InputReader, EnergyDisplayView, SafeAreaFitter
      Editor/   Alchemia.Systems.Editor   HudGeneratorWindow
  ScriptableObjects/   GeneratorData, ItemRegistry, OrderGenerationConfig, plus Potions/ Herbs/ Bottles/ Crystals/ (MergeItem assets)
  Sprites/             Board/, UI/, and one folder per chain (mirrors the ScriptableObjects chain folder name)
```

Asset naming: `<Prefix>_Tier<N>.asset` (e.g. `Herb_Tier2`), icons `<Prefix>_Tier<N>_icon.png`.
`chainId` is lowercase (`"potion"`), the name prefix is capitalized (`"Potion"`). They are different strings and both matter.
Chains so far: potion (5 tiers), herb (4), bottle (4), crystal (3).

## Architecture summary

**Board** (`BoardManager`): owns `Cell[,]`. Pure grid logic, knows nothing about generators or orders.
- Data: `Width`, `Height`, `InBounds`, `GridToWorld`, `WorldToGrid`, `GetCell`, `IsEmpty`
- Mutation: `PlaceItem`, `RemoveItem`, `MoveItem` (swaps if target occupied), `TryMerge`
- Queries: `TryGetFirstEmptyCell`, `TryGetEmptyCells(count, out list)`, `TryFindItemOfType(chainId, tier, out x, out y)`
- Events: `OnItemPlaced`, `OnItemRemoved`, `OnItemMoved`, `OnItemsMerged`
- `TryMerge` resolves the next tier via `ItemRegistry.GetItem` + `GetNextTier`. A `null` next tier calls `OnMaxTierReached` (currently an empty stub reserved for order-sink / cash-in logic).
- `cellSize` and `origin` are private. Derive spacing with `Vector3.Distance(GridToWorld(0,0), GridToWorld(1,0))` rather than adding getters.

**Views**: `BoardView` listens to board events and spawns/despawns `ItemView` via `ItemViewPool`. Item scale is derived from cell size at spawn (`itemFillFactor`, default 0.85), never baked into the prefab.

**Input**: `BoardInputHandler` handles drag/drop only. Empty cell -> `MoveItem`; occupied -> `TryMerge`; else snap back via `ResyncView`. It has no knowledge of generators or orders.

**Generator** (`GeneratorManager.TryGenerate(GeneratorData)`), gate order is cheapest-fail-first:
1. cooldown (`Dictionary<generatorId, readyAtTime>` against `Time.time`)
2. energy availability (`MetaManager.HasEnergy`, not yet spent)
3. roll count in `[minSpawnCount, maxSpawnCount]` and require that many empty cells (all-or-nothing)
4. commit: spend energy, place each tile (random chain from `possibleChainIds`, tier 2 with `secondTierChance` else tier 1), start cooldown
- Events: `OnItemGenerated(x, y, ItemData)` per tile, `OnGenerationComplete(generatorId, count)`, `OnGenerateFailed(GenerateFailReason)`.
- `GenerateFailReason { OnCooldown, NoEnergy, BoardFull }` lives in `Alchemia.Generator`.
- Cost is flat per activation, not per tile. `generatorId` is kept deliberately (save-friendly key, future multiple generators).

**Orders** (`OrderManager`): `Order` is a plain runtime object, not an asset. `OrderGenerationConfig` (chain pool, tier range, `rewardPerTier`) drives procedural generation. `TryFulfillOrder(orderId)` finds a matching board item, removes it, adds energy, replaces the order. Events: `OnOrderCreated`, `OnOrderFulfilled`, `OnFulfillFailed`. `OrderDockController` binds orders to `OrderSlotView`s and resolves sprites through `ItemRegistry`.

**Meta** (`MetaManager`): STUB. Energy only: `Energy`, `HasEnergy`, `TrySpendEnergy`, `AddEnergy`, `OnEnergyChanged`.

## Editor tooling (Alchemia menu)

- **Merge Chain Generator**: bulk-creates `MergeItem` assets from chainId + name prefix + tier names. Uses `SerializedObject` because fields are private `[SerializeField]`.
- **ItemRegistry inspector buttons**: Auto-Populate From Project (rebuilds the items list from all `MergeItem` assets), Generate Missing Placeholder Sprites (non-destructive: skips items that already have a sprite), Regenerate Placeholder Sprites (overwrites only sprites whose importer `userData` is `alchemia-placeholder`; writes into the same PNG so GUIDs/references survive). Placeholder style: one silhouette + color per chain (potion purple flask, herb green leaf, bottle blue bottle, crystal amber gem; unknown chains get a hashed color + circle) with the tier as a large numeral.
- **Generate Board Background**: checkerboard sprite sized from `GridToWorld`. Needs a `Background` Sorting Layer (above Default) created manually once.
- **Generate HUD Scaffold**: builds the whole Canvas (energy top, order dock top row, generator bottom). It creates fresh objects each run, so delete EnergyDisplay / OrderDockRow / GeneratorSlot under `HUD Canvas` before rerunning.

Editor scripts must stay inside `Editor` folders. Paths passed to `AssetDatabase` need forward slashes (`.Replace('\\', '/')`).

## Camera

`CameraBoardFitter` (runtime, `[ExecuteAlways]`) bisects camera distance along its existing forward vector so the board fits with uniform `viewportPadding` (0.08, intentionally kept uniform). Camera tilt is intentionally left as-is for now; the row-to-row horizontal shift is perspective parallax, decision deferred.
Post-processing is OFF on Main Camera: the URP template `Global Volume` (Neutral tonemapping, bloom, vignette) desaturated sprites while the overlay HUD stayed vivid. The volume is kept for Step 15 polish.

## HUD

`HUD Canvas` (Screen Space Overlay, 1080x1920 reference, match 0.5) -> `SafeArea` (`SafeAreaFitter` anchors it to `Screen.safeArea`) -> `TopPanel` (energy + order dock) and `GeneratorSlot`. New HUD panels go under `SafeArea`, not directly under the canvas.

## Build order and status

1 setup, 2 GameManager, 3 BoardManager grid, 4 MergeItem + ItemRegistry, 5 ItemView, 6 drag/drop input, 7 merge detection, 8 Generator system, 9 OrderManager: **DONE**
Also done: more chains (herb, bottle, crystal), authoring tools, placeholder sprites, board background, camera fit, HUD (energy, orders with item sprites and energy-icon rewards, generator showing its output sprite).

**Next: 10 coins + energy system**, then 11 MetaManager + RoomConfig (3-4 rooms), 12 SaveManager (JSON; board, orders, cooldowns, currency, room progress), 13 UI screens (MenuScreen, HUD, RoomView), 14 DifficultyConfig curves, 15 Audio/FX/polish.

## Known TODOs and gotchas

- `MetaManager` is a stub. Step 10 expands it (coins, regen, cap, persistence). Watch for it accreting responsibilities across steps 10 and 11.
- `OnMaxTierReached` in `BoardManager` is empty. Natural consumer: coin cash-in at max tier (Step 10).
- `BoardManager` has an unused `using Alchemia.Generator;`. Remove it to keep Board independent of Generator.
- `OrderManager.maxActiveOrders` (private, default 3) must match the order slot count in the HUD scaffold.
- `GeneratorManager` cooldown is `Time.time` based. Save/load should store remaining seconds, not absolute time.
- `OnMergeRejected` and fail feedback (cooldown / no energy / board full / order mismatch) are console logs only. Real feedback belongs to Step 15.
- Item sprites sort via Sorting Layers. If sprites render behind the board background, check the `SpriteRenderer` sorting layer / order.
- Remaining `#if UNITY_EDITOR` debug code: event-logging `OnEnable` hooks in GeneratorManager/OrderManager and `DebugSpawnItemForFirstOrder`. Keep until real failure feedback exists. Other debug spawners/context menus are safe to remove.
- Real art is not decided yet (placeholders are procedural). Sprites are swappable via `MergeItem.sprite` with no code changes.
