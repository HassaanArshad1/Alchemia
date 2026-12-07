# Alchemia

Casual Merge-2 mobile game (iOS/Android) in the Merge Mansion / Travel Town mould. Potion-shop theme: merge ingredients, serve customers, upgrade the shop.
Unity 6 (6000.0.23f1), URP. Portfolio project aimed at Homa/Lion-style studios.

## Working style (important)

- One system at a time. Finish, test, commit, then move on.
- Explain new concepts briefly (the dev is a senior Unity developer but new to editor scripting).
- Conventional commits (`feat:`, `chore:`, `polish:`, `fix:`, `docs:`). Flag natural commit points.
- Ask before assuming. If a file's real shape isn't known, read it first. Do not guess member names.
- Keep dependency direction clean: features depend on Board/Meta; Board/Meta never depend on features.
- Prefer editor tooling over hand-authoring repetitive data/scene setup.
- Unity MCP (MCP for Unity, local HTTP server) is installed. When the editor is open and the server is running, apply scene/component changes through it and verify in Play mode (screenshots go to `Temp/MCPScreenshots/`, git-ignored). Do not hand-edit `.unity`/`.prefab` YAML while the editor has them open.

## Portfolio goal (drives scope)

A highly polished 15-20 minute vertical slice, not content volume. What it must demonstrate:
1. A tight, juicy core loop with a clear first session (FTUE).
2. A meta layer that obviously drives retention (shop upgrades).
3. Economy and monetization literacy: sources/sinks, energy, rewarded-ad placements designed in (stubbed behind interfaces, no real SDKs).
4. Production thinking: balance in config ScriptableObjects, analytics events, clean architecture, mobile performance.

Polish the core loop first (Phase 1) before building the meta (Phase 2).

## Core loop

```
 Generator (costs energy) --> items on board --> merge up chains
        ^                                              |
  energy regen                                         v
  + upgrades        Customers at the counter want 1-3 items
        |                                              |
        +---- Shop upgrades <-- coins (+XP) <-- deliver order
```

## Locked design decisions

**Board and items**
- Grid: 7x9. Items are identified by `(chainId, tier)`. **Tiers are 1-indexed.**
- **Persistent board**: one ongoing board saved between sessions (no levels / win screens).
- Generators are **off-board** (a dock at the bottom of the screen), never on the grid, never mergeable.
- **No generator cooldown**: every tap spends energy and spawns immediately; energy is the only limit (`cooldownSeconds = 0`). The cooldown code is kept for possible special generators. A charges model (Merge Mansion style) may come with shop upgrades in Step 16 if pacing needs it.
- Generate checks space **before** rolling: the tap fails (`BoardFull`) only if fewer than `minSpawnCount` cells are free (1 = completely full). Otherwise the rolled count (min..max) is capped to the free cells, so a tap with any room always spawns. No queueing. (Replaced the old all-or-nothing rule on 2026-12-03.)
- Dropping an item on a non-mergeable item **swaps** them (Merge Mansion style).
- Board clog relief: **sell items for coins** (select item -> info bar -> sell; higher tiers sell for more). No free trash.
- No automatic cash-in at max tier. Max-tier items are used by big orders or sold. `BoardManager.OnMaxTierCreated` is a hook for celebration feedback only.

**Economy**
- Currencies: **coins** (soft currency, spent on shop upgrades) and **energy** (capped, regenerating, spent on generator taps). Plus **XP / player level** (level-ups grant rewards such as energy refills and unlocks).
- Energy regenerates in real time, **including offline** (timestamp-based catch-up). The **regen cap (50)** only limits timed regen; rewards (level-ups, later ads/upgrades) may push energy above it and the excess is kept. Starting values (`EconomyConfig`, tunable): cap 50, +1 every 120 s, start 50, generator tap costs 1 (`GeneratorData.energyCost`).
- Player level: XP to next level = 20 * L^1.5 (20, 57, 104, 160, ...). Level-up refills energy to the regen cap (never lowers it) and pays 5 * newLevel coins.
- All economy numbers live in config ScriptableObjects, never hard-coded.

**Customers and orders**
- Orders are **customers** at a counter: small queue (3 visible), procedural, **tap-to-deliver** (NOT drag).
- A customer asks for **1-3 items** (most ask for 1). Delivering removes the matching items from the board.
- Delivering pays **coins + XP**, scaled by the tiers requested. Orders scale with player level.
- No customer patience timers (casual, no stress).

**Meta (Phase 2)**
- Coins buy **shop upgrades**: generator upgrades, more customer slots, energy cap, new chains, shop decorations.
- Stretch: a cauldron station that combines items from different chains into recipes.

## Roadmap

Done: 1 setup, 2 GameManager, 3 BoardManager grid, 4 MergeItem + ItemRegistry, 5 ItemView, 6 drag/drop input, 7 merge detection, 8 generator system, 9 OrderManager, **10 economy foundation**. Also: 4 chains, authoring tools, procedural placeholder icons (per-chain silhouette + tier numeral), board background, camera fit, HUD with safe area, Unity MCP.

**Phase 1: core loop**
- ~~10 Economy foundation~~ DONE: `EnergySystem`, `CurrencyWallet`, `PlayerLevel`, `EconomyConfig`, `GameClock`, HUD top bar. Nothing awards coins/XP yet; Step 11 wires orders to them.
- **11 Customer orders**: 1-3 item orders, customer portrait/name, coin + XP payout, per-item "on board" checkmarks, deliver button, level-scaled generation.
- **12 Item selection + selling**: tap an item -> info bar (name, tier, chain preview) -> sell for coins.
- **13 Save system**: JSON; board, customers/orders, energy timestamp, coins, XP/level, generator cooldowns (as remaining seconds).
- **14 Feel and juice**: merge animations, valid-target highlight while dragging, coin fly-to-counter, customer reactions, fail feedback (no energy / board full / cooldown), haptics, audio.
- **15 FTUE**: guided first two minutes (generate, merge, serve the first customer).

**Phase 2: meta and production**
- **16 Shop upgrades** (coin sink, see Meta above).
- **17 Monetization + analytics stubs**: `IAdService` (rewarded: energy refill, cooldown skip, double reward), `IAnalytics` events (`merge`, `order_delivered`, `energy_depleted`, ...).
- **18 Balance pass**: difficulty/economy curves in config; cauldron stretch goal.

## Project structure and namespaces

```
Assets/
  Editor/       Alchemia.Data.Editor   MergeChainGeneratorWIndow (sic), ItemRegistryEditor, PlaceholderSpriteGenerator, HudTopBarBuilder
  Plugins/Demigiant/DOTween/   DOTween 1.3.045 (free, Asset Store). Modules compile as asmdef "DOTween.Modules" (made by Utility Panel > Create ASMDEF; redo that after a DOTween update). Settings in Resources/DOTweenSettings.asset
  Scripts/      (Alchemia.asmdef -> assembly "Alchemia"; refs Unity.InputSystem, UnityEngine.UI, DOTween.Modules)
    Board/      Alchemia.Board      BoardManager, BoardView, Cell (+ItemData), ItemView, ItemViewPool, CameraBoardFitter
    Core/       Alchemia.Core       GameManager, GameClock
    Data/       Alchemia.Data       ItemRegistry, MergeItem, GeneratorData, OrderGenerationConfig, EconomyConfig, FeelConfig
    Generator/  Alchemia.Generator  GeneratorManager, GeneratorSlot, GeneratorSpawnFx
    Meta/       Alchemia.Meta       EnergySystem, CurrencyWallet (+CurrencyType), PlayerLevel
    Order/      Alchemia.Order      Order, OrderManager, OrderSlotView, OrderDockController
    Systems/    Alchemia.Systems    BoardInputHandler, InputReader, EnergyDisplayView, CoinDisplayView, XpBarView, SafeAreaFitter
  ScriptableObjects/   GeneratorData, ItemRegistry, OrderGenerationConfig, EconomyConfig, FeelConfig, plus Potions/ Herbs/ Bottles/ Crystals/ (MergeItem assets)
  Sprites/             Board/, UI/, and one folder per chain (mirrors the ScriptableObjects chain folder name)
  Tests/EditMode/      Alchemia.Tests  AlchemiaTestBase, BoardManagerTests, GeneratorManagerTests, EnergySystemTests
```

## Tests

EditMode NUnit tests in `Assets/Tests/EditMode` (assembly `Alchemia.Tests.EditMode`, editor-only, references `Alchemia`). Run them from Window > General > Test Runner, or via MCP `run_tests` (mode EditMode, assembly `Alchemia.Tests.EditMode`). They take about 2 s.
- `AlchemiaTestBase` builds real components and ScriptableObjects in memory (no scene, no assets on disk), wires private `[SerializeField]` fields through `SerializedObject`, and calls `Awake` by reflection (EditMode does not call it on `AddComponent`). Test registry chains: `a` (3 tiers), `b` (2), `c` (1). `FillBoard(board, leaveFree)` fills with max-tier `b` items. Everything is destroyed and `GameClock` is reset in TearDown.
- Expected `Debug.LogError`s must be declared with `LogAssert.Expect`, otherwise the test fails.
- Energy regen is tested with `GameClock.DebugAdvance`. Generator tests seed `Random.InitState`.
- Run the tests before every commit that touches Board, Generator or Meta. Add a test with every bug fix.
- Input (`BoardInputHandler`) is not unit tested yet; it was verified in Play mode via MCP. PlayMode tests are a possible later addition.

Asset naming: `<Prefix>_Tier<N>.asset` (e.g. `Herb_Tier2`), icons `<Prefix>_Tier<N>_icon.png`.
`chainId` is lowercase (`"potion"`), the name prefix is capitalized (`"Potion"`). They are different strings and both matter.
Chains so far: potion (5 tiers), herb (4), bottle (4), crystal (3).

## Architecture summary

**Board** (`BoardManager`): owns `Cell[,]`. Pure grid logic, knows nothing about generators or orders.
- Data: `Width`, `Height`, `InBounds`, `GridToWorld`, `WorldToGrid`, `GetCell`, `IsEmpty`
- Mutation: `PlaceItem` (empty cells only; rejects out-of-bounds, occupied cells and items missing from the registry, returns false), `RemoveItem` (false and no event on an empty cell), `MoveItem` (swaps if target occupied), `TryMerge` (false for unknown items)
- Queries: `IsKnownItem(item)`, `CountEmptyCells`, `TryGetFirstEmptyCell`, `TryGetEmptyCells(count, out list)`, `TryFindItemOfType(chainId, tier, out x, out y)`
- Events: `OnItemPlaced`, `OnItemRemoved`, `OnItemMoved`, `OnItemsMerged`, `OnMaxTierCreated` (raised after `OnItemsMerged` when the result is the top tier of its chain; celebration hook)
- `TryMerge` resolves the next tier via `ItemRegistry.GetItem` + `GetNextTier`. Two max-tier items simply refuse to merge (returns false).
- `ItemRegistry`: `GetItem` logs a warning when missing (use it when the item must exist); `TryGetItem` / `GetNextTier` / `IsMaxTier` are silent (a missing next tier just means max tier).
- `cellSize` and `origin` are private. Derive spacing with `Vector3.Distance(GridToWorld(0,0), GridToWorld(1,0))` rather than adding getters.

**Views**: `BoardView` listens to board events and spawns/despawns `ItemView` via `ItemViewPool`. Item scale is derived from cell size at spawn (`itemFillFactor`, default 0.85), never baked into the prefab. `ItemView` prefab `SpriteRenderer` uses sorting order 1 so items draw above the board background (order 0); only the `Default` sorting layer exists.

**Feel (tweens)**: the board logic is always instant; views catch up with DOTween and **input is never locked** by an animation. Timings/eases live in `FeelConfig` (assigned on `BoardView`; if unassigned, views snap instantly).
- `ItemView.TweenTo(pos, duration, ease)` eases from wherever the view is now (restarts if already tweening). `MoveTo` is instant and kills any running move tween, as do `SetDragging(true)`, `Setup` and `ReturnToPool`, so a grabbed, despawned or reused view never fights a stale tween.
- `BoardView.HandleItemMoved`: the moved (dropped) view settles into its cell (`settle*`), a displaced view slides across (`swap*`). `ResyncView` (snap-back / cancelled drag) uses `snapBack*` (OutBack, slight overshoot).
- Merge pop: `BoardView` listens to `OnItemsMerged` (normal pop) and `OnMaxTierCreated` (bigger pop, replaces the normal one) and calls `ItemView.Punch`. The punch is a separate tween from movement (grabbing does not cut it short) and always returns to `baseScale` (set in `Setup` from the cell size); a killed punch snaps back to `baseScale`.
- Spawn fly-out: `GeneratorSpawnFx` (on the `GeneratorSlot` button, generator side so Board stays generator-agnostic) handles `OnItemGenerated` (the view already exists at its cell, spawned by `OnItemPlaced`) by calling `ItemView.FlyIn`: the view jumps from the button (projected from the overlay canvas onto the board plane) into its cell while growing from `spawnStartScale`, staggered by `spawnStagger` per item in a tap (index reset on `OnGenerationComplete`). In flight it draws at +50 sorting (below a dragged item's +100). On `OnGenerationComplete` the button gets a press punch that always resets to its base scale.
- `ItemView` has two tween slots: `moveTween` (TweenTo, FlyIn jump) and `scaleTween` (Punch, FlyIn grow). Killing the scale slot resets to `baseScale`.
- DOTween gotcha: `SetDelay` on a Sequence (e.g. `DOJump`) is stored as a leading interval, so `Delay()` reads 0 and `Duration()` grows instead. `Goto` pauses a tween; use it only in tests.
- Hit-testing always uses the logical cell, never the view's animated position.

**Input**: `BoardInputHandler` handles drag/drop only, as a state machine `Idle -> Pressed -> Dragging`:
- Pointer down on an item = `Pressed`. It becomes `Dragging` only after moving `dragThresholdPixels` (10); the dragged `ItemView` gets `SetDragging(true)` (+100 sorting order, reset on drop and whenever a view returns to the pool).
- Release while `Pressed` = tap (no-op, reserved for Step 12 item selection; NOT a rejected merge).
- Drop: empty cell -> `MoveItem`; occupied -> `TryMerge`, and if that fails (different item, or both max tier) -> `MoveItem`, which swaps the two. Off-board or same-cell drops snap back via `ResyncView`.
- Cancel (snap back): if the board removes/moves the pressed cell mid-gesture (e.g. an order consumes it) or the app loses focus / pauses.
- Raycasts onto a plane through `GridToWorld(0,0)`. It has no knowledge of generators or orders.

**Generator** (`GeneratorManager.TryGenerate(GeneratorData)`), gate order is cheapest-fail-first and nothing is spent until all pass:
0. config: `GeneratorData.Validate` + every chain's tier 1 (and tier 2 if `secondTierChance > 0`) exists in the registry (`BoardManager.IsKnownItem`), else `InvalidConfig` + error log
1. cooldown (`Dictionary<generatorId, readyAtTime>` against `Time.time`; skipped in practice since `cooldownSeconds` is 0)
2. energy availability (`MetaManager.HasEnergy`, not yet spent)
3. space: `CountEmptyCells() >= minSpawnCount`, then roll `[minSpawnCount, maxSpawnCount]` and cap to free cells
4. commit: spend energy, place each tile (random chain from `possibleChainIds`, tier 2 with `secondTierChance` else tier 1), start cooldown
- Events: `OnItemGenerated(x, y, ItemData)` per tile, `OnGenerationComplete(generatorId, count)`, `OnGenerateFailed(GenerateFailReason)`.
- `GenerateFailReason { OnCooldown, NoEnergy, BoardFull, InvalidConfig }` lives in `Alchemia.Generator`.
- Cost is flat per activation, not per tile. `generatorId` is kept deliberately (save-friendly key, future multiple generators).

**Orders** (`OrderManager`): `Order` is a plain runtime object, not an asset. `OrderGenerationConfig` (chain pool, tier range, `rewardPerTier`) drives procedural generation. `TryFulfillOrder(orderId)` finds a matching board item, removes it, adds energy, replaces the order. Events: `OnOrderCreated`, `OnOrderFulfilled`, `OnFulfillFailed`. `OrderDockController` binds orders to `OrderSlotView`s and resolves sprites through `ItemRegistry`. (Step 11 reworks this into multi-item customer orders paying coins + XP.)

**Meta** (`Alchemia.Meta`, all on the `Economy` object under `Managers`, configured by `EconomyConfig`):
- `EnergySystem`: `Current`, `RegenCap`, `IsRegenFull`, `HasEnergy`, `TrySpend`, `Add` (rewards, may exceed cap), `RefillToCap`, `SecondsUntilNextPoint`, `OnEnergyChanged`. Regen is timestamp-based (`regenAnchor` in UTC unix seconds via `GameClock`), catches up in `Update` and on app resume; a backwards device clock restarts the interval and grants nothing.
- `CurrencyWallet`: `Get/Add/TrySpend/CanAfford(CurrencyType, amount)`, `OnBalanceChanged`. Only `CurrencyType.Coins` exists.
- `PlayerLevel`: `Level`, `Xp`, `XpToNextLevel`, `Progress01`, `AddXp` (handles multi-level grants), `OnXpChanged`, `OnLevelUp`; grants level-up rewards through `EnergySystem` and `CurrencyWallet`.
- All three expose `CaptureState()` / `RestoreState()` (serializable structs) for the Step 13 save system.
- All three use `[DefaultExecutionOrder(-100)]` so they initialize before anything reads them. HUD views also re-read their value in `Start()` as a safety net. Follow the same pattern for any new system/view pair.
- The energy HUD shows the plain current value (e.g. `49`), not `current/cap`.
- `GameClock` (`Alchemia.Core`): `UtcNow`, `UnixSecondsNow`; editor/dev-only `DebugAdvance(seconds)` to test regen. Resets each play session.

**GameManager** (`Alchemia.Core`): singleton with `GameState { Menu, Playing }`, starting in `Playing` (the game boots straight into the board; `Menu` is reserved for a future splash/loading screen). Nothing subscribes to `OnStateChanged` yet. Detaches itself to the scene root in `Awake` before `DontDestroyOnLoad`, so it can stay grouped under `Managers` in the scene.

## Editor tooling

- **Alchemia > Merge Chain Generator**: bulk-creates `MergeItem` assets from chainId + name prefix + tier names. Uses `SerializedObject` because fields are private `[SerializeField]`.
- **ItemRegistry inspector buttons**: Auto-Populate From Project (rebuilds the items list from all `MergeItem` assets), Generate Missing Placeholder Sprites (non-destructive: skips items that already have a sprite), Regenerate Placeholder Sprites (overwrites only sprites whose importer `userData` is `alchemia-placeholder`; writes into the same PNG so GUIDs/references survive). Placeholder style: one silhouette + color per chain (potion purple flask, herb green leaf, bottle blue bottle, crystal amber gem; unknown chains get a hashed color + circle) with the tier as a large numeral.
- **Alchemia > HUD > Build Top Bar** (`HudTopBarBuilder`): rebuilds `TopBar` under `HUD Canvas/SafeArea/TopPanel` (level badge + XP bar left, energy + regen timer center, coins right) and wires it to the `Economy` components. Re-runnable (deletes the previous `TopBar` first), single undo step. Every group is built with the same pattern: `CreateRow` (a `HorizontalLayoutGroup` + horizontal `ContentSizeFitter` whose anchor and pivot are the same point, so it stays centered in its pill or pinned left) plus `SetPreferredSize` (`LayoutElement`) for fixed-size children. Use it for new HUD groups instead of hand-placed offsets. Generates `Sprites/UI/CoinIcon.png` via `PlaceholderSpriteGenerator.CreateCoinIcon` if missing.
- The board background sprite and the rest of the HUD (order dock, generator slot) were built by tools that are **not in the repo**. Treat them as hand-maintained until a tool is rebuilt.

Editor scripts must stay inside `Editor` folders. Paths passed to `AssetDatabase` need forward slashes (`.Replace('\\', '/')`).

## Camera

`CameraBoardFitter` (runtime, `[ExecuteAlways]`) bisects camera distance along its existing forward vector so the board fits with uniform `viewportPadding` (0.08, intentionally kept uniform). Camera tilt is intentionally left as-is for now; the row-to-row horizontal shift is perspective parallax, decision deferred.
Post-processing is OFF on Main Camera: the URP template `Global Volume` (Neutral tonemapping, bloom, vignette) desaturated sprites while the overlay HUD stayed vivid. The volume is kept for Step 14 polish.

## HUD

`HUD Canvas` (Screen Space Overlay, 1080x1920 reference, match 0.5) -> `SafeArea` (`SafeAreaFitter` anchors it to `Screen.safeArea`) -> `TopPanel` (`TopBar` from the builder tool + `OrderDockRow`) and `GeneratorSlot`. New HUD panels go under `SafeArea`, not directly under the canvas.

## Known TODOs and gotchas

- Orders still pay energy and ask for single items (old design). Step 11 reworks them to pay coins + XP; don't patch piecemeal before then.
- Nothing awards coins or XP yet, so the coin counter and XP bar stay at their starting values in normal play.
- `OrderManager.maxActiveOrders` (private, default 3) must match the number of `OrderSlotView`s under the order dock.
- `GeneratorManager` cooldown is `Time.time` based. Save/load should store remaining seconds, not absolute time.
- Fail feedback (merge rejected / cooldown / no energy / board full / order mismatch) is silent or console-only. Real feedback belongs to Step 14.
- The editor-only debug helpers were removed; there is currently no in-editor way to spawn test items or grant coins/XP except via MCP `execute_code` in Play mode.
- MCP Play-mode testing: Unity stalls entering Play mode while it is in the background (macOS App Nap). Bring the editor to the front (`open -a` the Unity.app) right before entering Play mode.
- MCP `manage_camera screenshot` in Play mode drives `EditorApplication.Step()` up to 5 times to capture the composited frame. When the command is dispatched from inside the player loop this logs 5x "PlayerLoop internal function has been called recursively" and falls back to a camera-only capture **without the overlay HUD**. It is an MCP package quirk, not a game bug: retake the screenshot, or verify HUD text by reading the `Text` components.
- Real art is not decided yet (placeholders are procedural). Sprites are swappable via `MergeItem.sprite` with no code changes.
