# PunkGame Fixed-Map Arena Roadmap

**Updated:** December 7, 2026  
**Purpose:** Turn the current player/enemy prototype into a readable action game on a fixed, explorable map. The world has a safe hub, dangerous combat regions with local arena-like encounters/reinforcements, currency rewards, and initially locked minibosses and a final boss.

This plan supersedes the sequencing in `PunkGame — Project Improvement Roadmap (v4).md`. Keep v4 for history; this file is the current direction. Findings below distinguish script/prefab facts already checked from remaining Editor/playtest verification.

## Design direction

- **World structure:** The map is fixed and explorable, not procedurally generated. Enemies and rewards are placed around the world; entering certain dangerous regions starts local arena-like combat where reinforcements keep coming while that region's encounter is active.
- **Core loop:** Leave the safe area, explore and fight in dangerous regions, collect currency/rewards, return to recharge and buy upgrades, then unlock and challenge the minibosses and final boss. The arena is a local combat format, not the entire map or game mode.
- **Encounter shape:** Regions can have authored waves or reinforcements, but each should have a clear objective/stop condition. Do not assume one small fight or endless spawning everywhere.
- **Boss progression:** The two minibosses and final boss begin locked. Their unlock requirements may differ; keep the exact methods open for later design rather than hard-coding one global key/quest rule now.
- **Enemy roster:** Eight distinct enemy archetypes total: five standard enemies, two minibosses, and one final boss. This is a roster target, not a requirement to have all eight active at once.
- **Skills:** Keep each character's skill set authored and fixed. The player starts with the existing attack/dodge kit; add skills only when playtesting shows a meaningful gap. No random skill rolls or generic ability framework.
- **Tutorial:** Teach through play, not a document or a wall of dialogue. Begin in/near the safe area, then guide the player into a nearby low-risk combat region to move, attack, dodge a telegraphed attack, and defeat their first enemy.
- **Safe area:** Provide a place to recover/recharge and buy a small set of predefined upgrades. Proposed default: health recovery is free; currency is spent on authored stat upgrades. Confirm later.
- **Stats and size:** Keep the number of tuning variables small. Enemy archetypes may have different authored health, damage, movement, attack tuning, and size. The player can improve a few stats at the safe area; skills remain fixed. Avoid procedural stat variation.
- **Currency:** Enemies and destructible scenario objects can reward currency. The existing Kingdom-Like implementation is available in the sibling project, but has not been ported. Do not build a duplicate economy or shop before choosing what currency is used for.
- **Fairness target:** Prototype no more than two enemies attacking at the same time, then tune from playtests. This is a starting hypothesis because several enemies can currently damage the player together; it is not a permanent cap.
- **Initial feel targets:** Treat a regular encounter lasting roughly 45–90 seconds and a new player winning around 3 of 5 attempts as playtest hypotheses, not acceptance gates. Tune after seeing real players.

## Current project context

### Existing systems to reuse

- Player input, movement, dodge, melee combos, animation-event forwarding, hitboxes, team-aware health/damage, knockback, and death behavior.
- Enemy patrol/chase/attack behavior built around `EnemyBrain`, `EnemyStateMachine`, `EnemyAIMovement`, and `EnemyVisionSense`. Target sensing is distance-based; enemies can also be explicitly commanded with `EnemyBrain.Engage`.
- `EnemySpawnManager` already owns enemy registration and NavMesh spawning. It tracks alive enemies in a `HashSet<Health>`, exposes `AliveEnemies`, and raises register/unregister events. `EnemyHealthBarManager` already follows those events. Reuse these systems; each active combat region still needs encounter-scoped membership/progression.
- Enemy prefabs include `pfb_EnemyBase` and `pfb_Enemy_Robot_Chomp`. `Scene_Test_Environment` currently starts a random batch of **20** of one configured prefab within a **50-unit** radius. Keep it as a crowd-test scene unless its terrain/layout proves suitable for a world region; do not treat that test batch as the game map. It also contains a `HealthBarManager` and HUD/health-bar prefab instances whose exact presentation needs an Editor check.
- Five script assemblies exist under `Assets/_Punk/Scripts/`: Core, Gameplay, Audio, UI, and Utils. The verified dependency direction includes **Gameplay → UI**; UI does not reference Gameplay. The UI assembly's `GUID:63ed...` reference resolves to the third-party `INab.UI` assembly, not an unknown dependency. Do not add a UI → Gameplay reference without first changing the existing graph; that would create a cycle.
- Enemy audio has near-player filtering for idle, attack, extra/run, and footsteps; alerts are not distance-gated. The `EnemySounds` group has an eight-voice cap. The idle proximity check was corrected to use a player-distance value that does not require the AI to have acquired its target.
- `DamageNumbersManager` exists and subscribes to `Health.Damaged` when enabled. It displays incoming `DamageInfo.Amount` (including overkill) and spawns the number above the owning character rather than at `DamageInfo.HitPoint`. Verify prefab assignment before relying on it; do not create duplicate damage-number feedback.

### Important items to verify before relying on them

### Verified from scripts/prefabs

- `PlayerDeath.OnDeathRoutineCompleted` always calls `Revive()`. The player prefab uses `DeathCleanup.None` and a two-second cleanup delay. This may suit a world game if the player respawns at the safe area/checkpoint, but respawn position, encounter reset, currency loss/retention, and invulnerability after respawn need a deliberate policy. `CharacterDeath` uses scaled `WaitForSeconds`, so setting `Time.timeScale` to zero before its routine completes can stall cleanup.
- `Health.Died` fires once per life because damage/kill paths reject dead health. A training dummy or reused enemy can die again after reset/revive, so encounter membership/removal must be idempotent.
- `EnemySpawnManager` tracks every registered live enemy in its own set and removes enemies on `Died`. Its existing `AliveEnemies` may include scene-wide enemies, so use an encounter-owned roster only to filter membership; do not add a second global alive counter.
- `EnemyAIMovement` assigns avoidance priority with integer `Random.Range(30, 31)`, which always yields 30. The base enemy prefab also serializes priority 30. Its agent speed is 3.5 while `CharacterMovement` is configured to 4, so the agent/body speeds do not currently match.
- `EnemyAIMovement._home` is set in `Awake` and is not reset when a reused instance is repositioned. This matters if the project later reuses/moves enemies; the current spawn manager instantiates new enemies.
- `EnemyBrain.SetBehaviorPaused` only changes a boolean; it does not stop existing movement. `ChompAlert` also unpauses the brain when its alert ends, so an arena terminal pause must not rely on this flag alone.
- `ChompLeap` rejects a landing capsule containing any other enemy. This can block two nearby Chomps from choosing their leaps; reproduce with multiple enemies before changing the rule.
- `CharacterAnimations.HasParameter` reads `Animator.parameters` every time and is called from movement/combat handlers. `CameraShakeService.EmitImpulse` calls `FindObjectsByType` on every shake request, and player hit response requests a shake on hit. Profile with a real crowd before prioritizing optimizations.
- `WorldToScreenFollower.MoveOffScreen` currently has no effect because its body is commented out. `HealthBar.Start` refreshes before cloning its progress-bar material; verify whether this writes to a shared material before changing the order.
- `EnemyStateMachine.OnAttackEnded` and `TickAttack` can both request the same next state, but `SetState` returns immediately for an unchanged state. Do not spend a roadmap phase refactoring this as a duplicate-transition bug.

### Still requires Unity Editor/playtest verification

- Inspect the HUD and health-bar prefab instances in `Scene_Test_Environment`; verify what is already visible and whether bars disappear correctly on death, disable, and restart.
- Check the Animator transitions for whether hit flinch can interrupt an attack animation while leaving hitboxes/locks active.
- Test `ChompLeap` mutual blocking, the two-attacker fairness hypothesis, crowd avoidance, and the number of enemies that can be active without visual or performance problems.
- Confirm final-boss victory timing against the death animation/explosion. `EnemySpawnManager` unregisters on `Health.Died`, which occurs before delayed death cleanup finishes.
- Check additive-scene behavior and service lifetime before selecting a restart/respawn method; verify camera shake works after repeated transitions and respawns.

## Kingdom-Like architecture reference

The user asked to use the other project's architecture as inspiration. Its `Assets/_Project/Scripts/` folder structure is:

```text
Core/
  BuildingSystem/
  Components/
  Interfaces/
  Currency/
Currency/
  Currencies/
  Factory/
  Interfaces/
  ScriptableObjects/
Debugging/
Editor/
Interactable/
  Interfaces/
System/
  SceneLoader/
UI/
  Components/
  MainLevel/
  MainMenu/
Utils/
```

The code was inspected for architecture patterns in `C:\Users\Windows 10 Pro\Documents\Git\kingdom-like\Assets\_Project\Scripts`, but nothing has been ported. Useful ideas:

- Currency is split into a plain `ICurrency` model, a `Currency` implementation, `CurrencyDataSO` authoring data, and a `CurrencyComponent` pickup with `Available`/`Collecting`/`Collected` states and lifecycle events.
- `CurrencyDataSO` uses a factory for model construction; pickup spawning is abstracted behind `ICurrencyPoolManager`.
- Currency pickup lifecycle is event-driven and explicit, but the inspected UI counter reads a separate `IntVariable_SO`, not `ICurrency` directly. Identify the actual source of truth and bridge before adapting this architecture.
- Interactions separate range/focus (`InteractionTargetBase`/`InteractionAgentBase`) from action capabilities (`IInteractable`, `IUnlockable`) and typed conditions. Destructible props in PunkGame should still use the existing damage path; do not add interaction prompts unless the gameplay needs them.
- `UI_CurrencyCounter` subscribes to a value source on enable and unsubscribes on disable. The useful principle is explicit event lifecycle, not necessarily its global ScriptableObject variable.

Do **not** copy the Kingdom-Like currency stack wholesale. Its pool manager also depends on Addressables, UniTask, save infrastructure, a ScriptableObject service locator, and external HelloDev packages. Those may be appropriate in that project but are not justified for the first PunkGame arena. Before integration, inspect the complete currency APIs, prefab assets, and dependencies in the sibling project. Start with the smallest compatible wallet/reward/pickup path and add pooling or persistence only if the game needs them.

Use the Kingdom-Like folders as naming/ownership inspiration, not as a reason to duplicate the entire tree. Keep PunkGame's existing `Core`, `Gameplay`, `Audio`, `UI`, and `Utils` assemblies.

## Available enemy character assets

The project already contains eight character prefabs in `Assets/SRG Studios/Robot Sentries - 3D Character Mega Pack`. This matches the planned roster count. The pack also contains a `Scenes/ShowScene.unity` in each of its three sub-packs; inspect these in Unity to confirm the actual silhouettes, scale, materials, and animation presentation before locking enemy roles. The role and boss-tier assignments below are proposals based on prefab and animation names, not verified gameplay design.

| Candidate role/tier | Pack prefab | Available animation clues | Initial design hypothesis |
|---|---|---|---|
| Standard | `Robot Sentries Pack 01/Prefabs/P_ChompBot.prefab` | Hit, idle, run | Existing Chomp enemy; close-range pursuer |
| Standard | `Robot Sentries Pack 01/Prefabs/P_HumanoidBot.prefab` | Attack, idle, walk | Weapon-based melee |
| Standard | `Robot Sentries Pack 01/Prefabs/P_PeekABot.prefab` | Alert, idle, reveal, shoot | Pop-up or ranged ambusher |
| Standard | `Robot Sentries Pack 02/Prefabs/P_MortarBot.prefab` | Alert, attack start/loop/shoot, idle, run | Mobile ranged or area-pressure enemy |
| Standard | `Robot Sentries Pack 02/Prefabs/P_SpinBot.prefab` | Attack start/loop, left/right whip, dizzy, idle, run | Spinning melee with a recovery window |
| Miniboss candidate | `Robot Sentries Pack 02/Prefabs/P_TeslaBot.prefab` | Alert, idle, reveal, shoot | Ranged specialist; confirm appearance and attack role |
| Miniboss candidate | `Robot Sentries Pack 03/Prefabs/P_WallBot.prefab` | Attack start/end, hit, idle, run | Heavy/melee space-control enemy |
| Final-boss candidate | `Robot Sentries Pack 03/Prefabs/P_TrainerBot.prefab` | Gauntlet-bot anticipation, multiple punches, smash, defeat | Large close-range boss candidate |

Keep these assignments provisional until the ShowScenes and actual animation rigs are inspected. Reuse the supplied models, materials, and animations where suitable; validate colliders, hitboxes, NavMesh dimensions, scale, and animation event requirements before integrating a prefab into the encounter. Do not count the pack's weapon or model FBXs as additional enemy archetypes.

## Roadmap at a glance

| Phase | Goal | Done when |
|---|---|---|
| 0 | Lock the fixed-world loop and roster brief | Hub, dangerous regions, local encounter behavior, respawn, and roster are written down |
| 1 | Remove high-impact combat and AI blockers | A small group fight is fair, repeatable, and has no confirmed blocking bugs |
| 2 | Build one safe-hub-to-danger-region slice | The player can leave safety, enter a local encounter, fight, and return/respawn cleanly |
| 3 | Make world and encounter state readable | The HUD shows health, local danger/encounter status, currency, and boss locks when implemented |
| 4 | Create the in-game tutorial | Players learn movement, attack, dodge, and defeat their first enemy by playing in the world |
| 5 | Define the small stat and fixed-skill model | Player and enemy tuning is clear without a generic progression/ability framework |
| 6 | Integrate currency, destructibles, and safe-area upgrades | Rewards and upgrade spending work once and display correctly |
| 7 | Grow the eight-archetype roster | Five standard enemies, two minibosses, and one final boss each have a distinct combat role |
| 8 | Author fixed-world progression and boss unlocks | Dangerous regions lead to differently unlocked minibosses and the final boss |
| 9 | Balance and prepare a shareable build | The fixed map, hub loop, encounters, upgrades, and endgame work in a standalone build |

## Phase 0: Lock the arena rules and roster brief

**Goal:** Make the few game-design decisions that determine the implementation, without designing every enemy in detail.

- [ ] Confirm the first playable is a fixed, explorable map with one safe hub and one dangerous region. The region has a local encounter; it does not define the whole game's win/loss state.
- [ ] Define how entering a dangerous region activates its encounter and what ends it: a finite authored set of waves, an area objective, a leader kill, or another clear condition. Enemies may keep arriving while the local encounter is active, but avoid unbounded spawning by accident.
- [ ] Decide what happens if the player leaves an active region: stop/cancel its encounter, persist its state, or reset it on return.
- [ ] Treat `Scene_Test_Environment` as a combat harness. Inspect `Scene_Islands` as a possible fixed-map base, but select a production scene only after checking its layout and Build Settings.
- [ ] Define the safe hub's basic role: recovery/recharge, upgrade access, and return point. Proposed first pass: free health recharge; currency is used for a small authored upgrade set.
- [ ] Record the roster as eight archetypes total: five standard, two minibosses, and one final boss.
- [ ] Inspect each Robot Sentries `ShowScene` in Unity and confirm that the candidate enemy names, silhouettes, scale, materials, and animations fit their proposed roles.
- [ ] Make a one-line combat role for each of the eight supplied prefabs before implementation. Treat the tier/role assignments in the asset table as hypotheses; avoid starting with eight prefabs that only differ in health.
- [ ] List the player's current fixed skills and identify any genuinely missing skill. Keep the initial set small.
- [ ] Select a minimal set of tunable stats. Begin with existing serialized values where practical; do not create a stat system until the current configuration becomes hard to author.
- [ ] Define size variation as an authored per-archetype value, with corresponding collider, hitbox, and NavMeshAgent dimensions checked together.
- [ ] Decide what happens on player death: proposed first pass is respawn at the safe hub or a discovered checkpoint, then reset or resume the active region according to its rule. Decide separately whether currency is lost.
- [ ] Keep the design hypotheses visible: no more than two simultaneous attackers initially; a typical region takes roughly 45–90 seconds; a new player wins about 3 of 5 attempts. Revise these after playtests.

**Done when:** one short design brief explains the fixed map loop, safe hub, dangerous-region encounter rules, respawn policy, roster, fixed skills, minimal stats, and size variation.

## Phase 1: Remove high-impact combat and AI blockers

**Goal:** Make the existing one-player/one-enemy and small-group combat stable before adding encounter flow.

- [ ] Open `Scene_Test_Environment` and verify player/enemy prefab references, attack animation events, NavMesh bounds, baked data, damage, death cleanup, and re-enable behavior.
- [ ] Correct the confirmed base-prefab movement mismatch: NavMeshAgent speed is 3.5 while `CharacterMovement` speed is 4. Set agent/body speed from one intended value or otherwise verify the difference is deliberate.
- [ ] Replace the confirmed `Random.Range(30, 31)` priority assignment; the integer overload always returns 30, and the base prefab also serializes priority 30. Choose a deterministic range/policy and test crossings and attack formations.
- [ ] Verify `EnemyAIMovement` resynchronizes the agent if an enemy is moved/reused; use `NavMeshAgent.Warp` when appropriate. Refresh `_home` only if a real reuse/teleport path needs it; the current manager instantiates enemies rather than pooling them.
- [ ] Confirm command targets survive spawn and re-enable. At encounter start, the encounter flow will call `EnemyBrain.Engage(player)` rather than relying on sight-range acquisition.
- [ ] Test simultaneous attacks, hit interruption, dodge cancellation, and enemy landing-space checks. Prototype a two-attacker limit if playtesting confirms dogpiling; release attack slots on attack end, cancellation, death, disable, and interruption.
- [ ] Verify pause behavior with an enemy already moving. `SetBehaviorPaused` does not stop existing movement; terminal-state handling must stop/lock movement as well as AI decisions, and resuming must not leave stale locks or attack reservations.
- [ ] Profile a steady small-group chase before optimizing. Cache Animator parameters and camera listeners if profiling confirms their repeated work is material; `CharacterAnimations` currently enumerates parameters per check, and `CameraShakeService` searches cameras on every impulse request.
- [ ] Check `ChompLeap` landing clearance with two or more Chomps. Its current overlap check rejects landing near any other enemy; adjust only if playtesting confirms mutual blocking harms attacks.
- [ ] Verify the recent audio range behavior: alert is not gated; idle/attack/run/footsteps use player proximity, including while the enemy is in Patrol.

**Done when:** several enemies can pursue and fight without permanent movement, attack-slot, hitbox, or audio state; any fixes are reproduced and covered by a repeatable playtest.

## Phase 2: Build one complete arena encounter loop

**Goal:** Finish one end-to-end playable loop before building the full roster.

- [ ] Prototype in `Scene_Test_Environment`; it currently auto-spawns 20 of one prefab over a 50-unit radius. Disable that random batch for the arena prototype and author a small, intentional group instead.
- [ ] Use the existing manager's public `SpawnEnemy(prefab, position, rotation)` for different roster prefabs and its registration events/`AliveEnemies` collection. Do not add a replacement spawner.
- [ ] Add one scene-scoped `ArenaEncounterController` only if no existing component owns encounter start/outcome. A scene-scoped controller is allowed; do not add another spawner, health-bar manager, static registry, or global event bus.
- [ ] Give the controller an explicit encounter roster of `Health` references (use a `HashSet<Health>` for membership/idempotence). The spawn manager already owns the scene-wide alive set; do not create a second global counter. Exclude unrelated placed test objects such as a training dummy from the encounter roster.
- [ ] At encounter start, register the intended enemies and call `EnemyBrain.Engage(player)` for each. Do not require the player to walk within their patrol/sight range to start the fight.
- [ ] Collect player-death and enemy-death notifications, then resolve the terminal state once in `LateUpdate`. If both happen in one frame, player loss takes priority. Do not show the win/loss panel directly inside physics-trigger death handlers.
- [ ] If the death animation/explosion should complete before victory appears, use the existing death presentation event or cleanup completion rather than an arbitrary delay.
- [ ] On arena loss, prevent the confirmed automatic player revive from resuming combat under the loss UI. Prefer a narrowly scoped arena-death policy/hook over changing all character death behavior.
- [ ] Do not pause time before the scaled death routine completes unless that routine is deliberately changed to use unscaled time; otherwise `WaitForSeconds` can stall death cleanup/revive policy.
- [ ] Add a restart that returns to a clean encounter. Inspect whether scenes are additive before choosing scene reload behavior; restore time scale/input state and clear subscriptions and encounter membership.
- [ ] Verify scene services such as `CameraShakeService` still work after at least five consecutive restarts.

**Acceptance criteria:**

- Encounter starts with every intended enemy registered and engaging the player.
- Win occurs once after all and only encounter enemies are defeated; repeated death events cannot produce a false win.
- Loss occurs once on player death; the player cannot revive and continue fighting beneath the loss state.
- If player and final enemy die in the same frame, loss wins deterministically.
- Restart starts a fresh encounter with correct enemy transforms, NavMesh state, UI, camera feedback, and event subscriptions.

## Phase 3: Make combat and encounter state readable

**Goal:** Use the existing UI and feedback paths to communicate the fight.

- [ ] Inspect the HUD-named prefab instance and Canvas wiring already in `Scene_Test_Environment`; extend the existing UI rather than assuming a `MainCanvas` or replacing it.
- [ ] Verify the existing `EnemyHealthBarManager` registration path and reuse it for enemy bars. Test that hidden, dead, deactivated, and re-enabled targets do not leave frozen bars.
- [ ] Verify player health display updates through `Health.HealthChanged`; confirm healing, death, and restart states.
- [ ] Verify which player/enemy prefabs have `DamageNumbersManager` assigned. Reuse it where present; it displays incoming `DamageInfo.Amount` (including overkill) above the target, not actual health removed at the impact point.
- [ ] Show the minimum arena UI: player health, encounter status or remaining-enemy count, and a clear win/loss state. Add a boss bar only for miniboss/final-boss encounters.
- [ ] Respect the actual assembly graph: Gameplay currently references UI, while UI cannot reference Gameplay. Do not add a UI → Gameplay reference on top of that. Keep the first encounter presentation compatible with this direction, or plan a deliberate dependency inversion/refactor before changing assembly references.
- [ ] Fix `WorldToScreenFollower.MoveOffScreen` before using its current behavior as an acceptance criterion; it is currently a no-op. Verify the HealthBar material-cloning order in play mode before changing it.
- [ ] Add currency display when the currency integration exists, not as a disconnected placeholder.

**Done when:** the player can read health, encounter progress, boss state when relevant, and terminal outcome without duplicate managers or stale UI.

## Phase 4: Create the in-game tutorial

**Goal:** Teach the core controls through a short, playable first encounter rather than asking players to read instructions.

- [ ] Start with a brief playable space before the full arena sequence. Use the existing player and ChompBot assets; tune the first enemy for a safe learning encounter.
- [ ] Teach movement and orientation with a contextual prompt and a simple destination or positioning goal.
- [ ] Let the player attack a safe target or the first ChompBot so they learn the existing attack input through action.
- [ ] Telegraph one ChompBot attack clearly, prompt the player to dodge, and advance after a successful dodge. Use the existing attack/telegraph behavior where possible rather than creating a tutorial-only enemy attack.
- [ ] If the player misses the dodge, allow recovery and another attempt; do not make one missed prompt cause an unrecoverable loss.
- [ ] Complete the tutorial when the player defeats the first enemy. Transition into the first real arena encounter only after its death presentation and encounter state are clean.
- [ ] Make prompts short, contextual, and tied to the current action. Check the project's Input System setup before displaying button glyphs; do not hard-code keyboard prompts for every device.
- [ ] Keep tutorial progression local to the tutorial sequence and reset it cleanly. Avoid adding a global tutorial framework or long dialogue system for these first controls.
- [ ] Decide whether returning players can skip or replay the tutorial and how completion is remembered. Keep this decision separate from the core win/loss loop.

**Acceptance criteria:**

- A new player can complete the tutorial without reading a manual or a long text panel.
- The player must move, attack, successfully dodge a telegraphed attack, and defeat the first enemy to complete it.
- Missing a dodge gives clear feedback and another opportunity; the tutorial cannot softlock.
- Tutorial completion starts the real encounter cleanly, with no leftover enemy, event subscription, HUD, or attack state.
- The tutorial works with the configured Input System controls and remains understandable from its visual/audio cues.

**Done when:** an unfamiliar player can learn the movement, attack, and dodge loop by completing this short encounter.

## Phase 5: Define the small stat and fixed-skill model

**Goal:** Support authored enemy differences without building a general RPG system.

- [ ] Inventory current serialized health, attack, cooldown, speed, and size values before adding new data types.
- [ ] No general player/enemy stats or skills framework was found in the initial script scan. Start from the existing serialized component fields and avoid adding an attribute system unless authoring the eight enemies proves it necessary.
- [ ] Define a concise stat list for the player and enemy archetypes. Candidate enemy values are health, damage, movement speed, size, and only the attack range/cooldown values required by existing behavior.
- [ ] Keep player skills fixed for the initial arena. Treat the current attack and dodge as the baseline; add a skill only when a specific encounter design needs it.
- [ ] Give each enemy archetype a fixed authored skill/attack set. Avoid random abilities, randomized stats, upgrade trees, or a generic ability framework.
- [ ] Start with prefab/component tuning values. Introduce a config asset only if repeated values across several archetypes make tuning error-prone.
- [ ] Test scale, collider, hitbox, health bar, and NavMeshAgent dimensions together for small and large enemies.
- [ ] Verify damage and health values against the encounter-fairness target rather than tuning each enemy in isolation.

**Done when:** the player and enemies use a small documented set of stable values, with meaningful per-archetype differences and no accidental size/collision mismatch.

## Phase 6: Integrate currency and destructible rewards

**Goal:** Add the requested reward sources using only the useful, dependency-compatible parts of the Kingdom-Like currency implementation.

- [ ] Before adapting the sibling project's currency code, inspect the complete APIs, prefab/assets, and dependency graph. Its current design separates a currency model/interface, ScriptableObject data/factory, pickup lifecycle, and pool interface; its implementation also relies on save/addressables/UniTask/service-locator packages. Reuse only the seams PunkGame needs and preserve PunkGame's assembly boundaries.
- [ ] Decide the minimum first use for currency. Start with collecting and displaying it; defer shops, upgrades, and a larger economy until a spending loop is chosen.
- [ ] Add enemy currency rewards through the existing death/reward path. Ensure a death, deactivation, or repeated event grants currency only once.
- [ ] Add destructible scenario objects that use the existing damage contracts where appropriate, and grant their configured reward once on destruction.
- [ ] Keep reward values authored per enemy/object initially. Avoid random drop tables and global currency managers unless the supplied implementation already provides a justified pattern.
- [ ] Route world pickups and HUD updates through the supplied currency API; do not edit BroAudio library assets or couple Gameplay directly to UI.

**Acceptance criteria:**

- Currency is awarded once per intended enemy/object destruction.
- Unrelated health deaths, reactivation, repeated events, and failed destruction do not duplicate rewards.
- The displayed balance matches the currency source of truth after collection and restart.

## Phase 7: Grow the eight-archetype roster

**Goal:** Build enemy variety in a deliberate order, with a working arena loop underneath it.

- [ ] Keep the existing Chomp enemy as the baseline and add standard archetypes one at a time.
- [ ] For each of the five standard enemies, define a distinct combat role and one readable threat before adding more stats or skills.
- [ ] Validate each new type against the baseline encounter, attack-slot rule, NavMesh crowd behavior, audio range, hit feedback, death, and reward flow.
- [ ] Add the two minibosses after standard-enemy roles are distinct. Give each a memorable fixed skill/attack and clear telegraphs; avoid reusing the final boss's entire complexity.
- [ ] Add the final boss last. Design its phases/attacks from observed player capabilities, not as a generic boss framework.
- [ ] Keep the eight archetypes as a content target. Do not require all eight to appear simultaneously; compose each encounter for readability and performance.
- [ ] Use prefabs/variants and existing combat APIs. Add a new attack boundary only when a real second attack lifecycle requires it.

**Done when:** all eight archetypes are distinguishable by player decisions, obey shared health/damage/death rules, and can be authored without duplicated core systems.

## Phase 8: Author endgame arena progression

**Goal:** Turn the single encounter prototype into a complete, authored run.

- [ ] Design a short encounter sequence that introduces standard enemy roles before the two minibosses and final boss.
- [ ] Keep encounters fixed and intentional for the first version; do not add endless waves or procedural scaling.
- [ ] Decide how players progress between arenas/encounters and what happens to health and currency between them.
- [ ] Use the encounter controller for one encounter at a time; keep scene-level orchestration small and explicit.
- [ ] Tune encounter duration, simultaneous attackers, enemy spacing, boss telegraphs, and reward pacing with playtests.
- [ ] Add a clear full-run completion state after the final boss and a clean restart/replay route.

**Done when:** a player can start the run, understand each encounter, defeat both minibosses and the final boss, or lose, then replay from a clean state.

## Phase 9: Balance and prepare a shareable build

- [ ] Playtest with fresh players and record where they take damage, miss telegraphs, get stuck, or stop understanding the objective.
- [ ] Use the early targets as hypotheses: regular encounters roughly 45–90 seconds; around 3 wins out of 5 attempts for a new player. Adjust based on evidence, not as absolute rules.
- [ ] Test the largest intended simultaneous enemy group, not just one enemy and not automatically all eight archetypes.
- [ ] Profile steady combat and fix measured hot spots, including Animator parameter queries and camera listener discovery. Avoid preemptive pooling or complex crowd systems.
- [ ] Confirm the intended entry scene and Build Settings. Test standalone input, NavMesh, audio, HUD, currency, win/loss, and restart.
- [ ] Decide whether to stay on the Unity `6000.7.0b10` beta or pin/upgrade to a supported stable editor before a shareable release.

**Done when:** the intended arena run launches in a standalone build, has a clear beginning and ending, and can be completed or lost and restarted reliably.

## Deferred until the core run proves it needs them

- Endless survival waves, procedural encounters, or dynamic difficulty.
- Exploration-first perception such as view cones, line of sight, last-seen search, and stealth systems.
- Shops, upgrade trees, randomized loot, or variable skill rolls.
- A generic ability framework, state-class rewrite, global registry, broad pooling system, or new steering framework.
- Additional managers that duplicate existing spawn, registration, health-bar, or currency ownership.
- Refactoring `EnemyStateMachine` to inject interfaces/clocks solely to make its current three states unit-testable. Add seams only when a real behavior change or test need justifies them.

## Open decisions to resolve during the roadmap

1. What is the player's small fixed stat list, and can any player stat change during a run?
2. Is currency only collected in the first version, or should there be a spending point between encounters?
3. What should the two minibosses gate or teach before the final boss?
4. What is the intended maximum number of simultaneous enemies and simultaneous attackers?
5. Does losing always restart the full run, or can the player retain currency/progress?
6. Should first-time players be able to skip the tutorial, and can it be replayed later?
7. Which scene becomes the eventual release entry point?
