# PunkGame — Fixed-World Development Roadmap

**Updated:** December 7, 2026  
**Validated against:** GitHub `main`, gameplay scripts, prefabs, scene serialization, assembly definitions, and the embedded DeepStats 1.1.2 package.

This document replaces the arena-run interpretation of the previous roadmap. PunkGame is a fixed, explorable island world with a safe hub and repeatable local combat regions. An arena is a temporary encounter format inside the world, not the entire game mode.

---

## 1. Game direction

### World structure

- The environment is a fixed island map built on a nominal 1000 × 1000 Unity Terrain.
- Approximately 50% of the Terrain footprint is land. This is an initial design estimate, not a measured NavMesh-area calculation.
- The island has two major landmasses and several smaller islands.
- Water is impassable. The player cannot swim or walk through water.
- Disconnected land areas are reached through designated teleporters or other authored transport points. Do not create water navigation or imply that the player can cross channels on foot.
- The world remains loaded as the main gameplay environment. Combat regions activate locally as the player explores.

### Main gameplay loop

1. Prepare at the safe hub: recover health for free, manage the banked/carried currency split, and choose run-based upgrades.
2. Leave the hub and explore the fixed island.
3. Enter a dangerous region to activate its local holographic containment encounter.
4. Fight enemies and reinforcements, collect rewards, and decide whether to finish or withdraw.
5. Return to the hub to recover, deposit currency, and prepare for another expedition.
6. Complete mission objectives to unlock the two minibosses and final boss. Their actual unlock conditions are deliberately deferred to the mission design.

The player is not forced through a fixed sequence of small arenas. Regions are optional, explorable, repeatable activities distributed across the island.

### World and combat limits

- **Global living-enemy limit:** 30 registered enemies across the world. This is a hard safety cap, not the recommended number to place in every encounter.
- **Initial local encounter target:** Start testing with approximately 6–10 active enemies in one region. Adjust based on navigation, readability, and performance.
- **Simultaneous attackers:** Start by testing a maximum of two enemies actively attacking the player at once. This is a fairness hypothesis, not a permanent design rule.
- **Active encounters:** Initially allow one region encounter to be active at a time. Ambient placed enemies can exist elsewhere, but should not cause a second arena encounter to spawn while the first is unresolved.
- Do not require all eight enemy archetypes to be active together.

### Enemy roster

The content target is eight distinct archetypes: five standard enemies, two minibosses, and one final boss.

The proposed Robot Sentries role assignments are starting hypotheses, not confirmed final designs. The original model prefabs are visual assets, not ready-to-spawn PunkGame enemies. Each selected model must be composed into a gameplay prefab with the required health, movement, AI, attack, hitbox, animation-event, and death components.

### Safe hub

The hub is the player's safe preparation and recovery location.

- Health recovery is free.
- The player can deposit carried currency into a protected bank and withdraw an amount to take on the next expedition.
- The player can select a small set of run-based upgrades before leaving.
- The hub is also the normal respawn destination.
- Keep it physically safe: no ambient enemies, regional encounter triggers, or hostile reinforcements inside the hub boundary.

---

## 2. Proposed island layout

The annotated map supplied with this revision is a placement proposal, not a source of Unity world coordinates. Its coordinates are measured relative to the supplied screenshot, with the origin at its top-left. All locations must be checked against the actual Terrain, walkable surface, obstacles, and baked NavMesh in the Editor.

| Point | Screenshot position (approx.) | Proposed purpose |
|---|---:|---|
| H — Safe Hub | 39%, 35% | Central northern mainland clearing; recovery, bank, vendors, expedition preparation, respawn |
| T — Tutorial | 51%, 35% | Low-risk introduction close to the hub |
| A — North Forest | 23%, 26% | First repeatable dangerous region; standard enemies and lower initial pressure |
| B — South Wilderness | 38%, 60% | More demanding region on the southwest landmass |
| C — Eastern Frontier | 68%, 52% | Narrow eastern land strip; stronger enemy compositions and better rewards |
| D — South Island | 71%, 73% | High-risk isolated region; reached by a paired teleporter |
| Teleport Pair 1 | Approx. 59%, 42% to 72%, 32% | Connect the northern mainland to the small northeastern island |
| Teleport Pair 2 | Approx. 54%, 75% to 74%, 76% | Connect the southwest/southern mainland to the southeast island |

### Placement guidance

- **Hub:** Prefer a broad, reasonably flat inland clearing near the central route between the northern and southern portions of the main island. Do not place the hub on a narrow choke point, beach edge, or the only route through the area.
- **Tutorial:** Keep the first encounter close enough that the player can return to the hub quickly. Use a small, visually readable space with enough room to move, attack, and dodge.
- **Region A:** Introduce the first ordinary enemy roles. Avoid ranged crossfire and multiple simultaneous attack patterns at the start.
- **Region B:** Use the southwest woodland and rocky passages for more complex enemy combinations and controlled sight lines.
- **Region C:** Use the eastern land strip for a compact encounter footprint. The holographic boundary should follow the actual land corridor rather than extend into water.
- **Region D:** Treat the southeast island as a later, higher-risk destination. Confirm that both the teleport landing and the arena footprint are fully on walkable ground.
- **Northeastern islets:** Use them for later exploration, optional rewards, or mission locations. They do not need their own full combat region in the first playable slice.
- **Boss locations:** Do not assign exact miniboss or final-boss positions yet. Reserve these for the mission design.

### Spawn-point authoring

The annotated map shows provisional spawn anchors only. For each region:

- Place multiple authored spawn transforms on confirmed walkable ground.
- Keep spawn transforms outside the player's entry/exit point and away from cliff edges, water, narrow obstacles, and non-walkable props.
- Prefer spawn positions behind cover or outside the player's immediate view when the encounter calls for reinforcements.
- Validate every spawn position against the NavMesh before creating an enemy.
- For a spawn that fails validation, skip it with a useful warning; do not silently instantiate an enemy off the NavMesh.
- Author spawn points as region data or child transforms. Do not scatter hard-coded world coordinates through the controller.

### Map scale and navigation

Use the Terrain dimensions as the world footprint, but measure the actual game experience using land routes and player travel time.

- Verify the Terrain's real size and transform in the Editor.
- Inspect the NavMesh coverage over all intended land routes.
- Confirm the water mesh and underwater volumes are not included in the walkable NavMesh.
- Check shorelines, narrow land bridges, ramps, steep slopes, and teleport landing areas.
- Do not assume every visible patch of sand or vegetation is walkable.
- A teleport link should have an authored source, destination, activation rule, and clear destination feedback. Teleportation is the explicit solution for inaccessible islands, not an excuse to let enemies or the player path over water.

---

## 3. Dangerous-region encounter rules

Each region behaves as a local arena created temporarily inside the persistent world.

### Encounter lifecycle

Recommended states:

1. **Dormant:** Region is inactive. Enemies are absent, idle, or in their authored non-encounter state.
2. **Triggered:** The player enters the region trigger. Give a short warning cue and activate the holographic containment system.
3. **Active:** Physical barrier colliders close the intended boundary. Spawn the authored initial group, then schedule reinforcements according to the region's wave/objective data.
4. **Completed:** The region's objective is fulfilled. Stop spawning, resolve remaining enemies, retract the holographic barriers, and mark the region as cleared.
5. **Aborted / Reset:** The player deliberately withdraws before completion. Cancel future spawns, despawn or reset the region-owned enemies, clear encounter state, and return the region to Dormant.

### Holographic barriers

- Use a futuristic energy-wall or holographic-barrier presentation to make the encounter boundary legible.
- A barrier needs both a visual and a physical collision implementation. Visual walls alone must not be treated as containment.
- Close the entry boundary after the player commits to the encounter.
- Give the player a deliberate withdrawal method, such as an emergency exit console, retreat gate, or recall pad. This reconciles the containment fantasy with the requirement that the player can leave an unfinished region.
- Withdrawing aborts and resets the encounter. It does not mark the region as cleared.
- Avoid putting the retreat control in the middle of enemy pressure where it cannot be used at all; it should require a deliberate decision and a short interaction, not an unavoidable softlock.

### Reinforcements and completion

- Reinforcements arrive while the region's encounter is active, but spawning is bounded by authored wave/objective rules and active-enemy limits.
- Do not create accidental endless spawning. A region needs an objective or completion condition.
- Suitable first implementations include a finite wave list, a named enemy leader, or a short sequence of reinforcement groups.
- Each region owns its local roster and completion state. The global spawn manager continues to own world-wide enemy registration.
- When the player leaves before completion, the region resets. Enemies killed and currency already collected remain part of the current expedition; the player can intentionally withdraw and replay the region to farm.
- A completed region can be activated and completed again. Normal repeatable combat rewards can be farmed on replays. First-clear mission flags, tutorials, and unique unlock rewards must only be awarded once.
- The exact amount and frequency of repeatable rewards is a balance decision, not a reason to make the region permanently one-time-only.

### Death during an encounter

- Player death sends the player back to the safe hub.
- The currently active region resets using the same abort/reset path.
- Do not leave a live encounter running after the player has respawned at the hub.
- Do not freeze time before the existing scaled death coroutine has completed. Its current cleanup sequence uses scaled WaitForSeconds calls.
- The player should not automatically revive at the original test position under a win/loss panel. Replace or extend the existing respawn policy deliberately.

---

## 4. Currency, stash, and expedition economy

Use two balances so the player can choose how much to risk.

### Banked currency

- Currency in the hub bank is protected from death.
- The player can deposit carried currency when returning safely.
- The player can withdraw a chosen amount before leaving on an expedition.
- Banked currency requires persistence. PunkGame does not currently have a project-owned save/progression implementation, so add a small save path for the bank balance rather than assuming a scene object will preserve it.

### Carried expedition currency

- This is the amount currently exposed to risk.
- It can come from the player's withdrawal at the hub and rewards collected during the expedition.
- Field vendors and mid-run terminals spend from this balance.
- If the player dies, the carried balance is lost.
- If the player returns to the hub alive, allow the player to deposit some or all of the remainder.

### Run-based upgrades

- Hub upgrades and purchases during the expedition are run-based, not permanent character progression.
- Death removes the current run's temporary upgrades.
- A safe return to the hub does not need to erase upgrades automatically; preserve them until the player dies or explicitly starts a fresh run.
- The hub can offer free health recovery. Do not charge the player simply to restore basic health there.
- Keep permanent mission unlocks separate from temporary stat upgrades.

### First economy slice

Start with:

1. Banked balance.
2. Carried balance.
3. A single pickup type.
4. One enemy reward.
5. One field purchase terminal.
6. A hub deposit/withdraw interaction.
7. Death-loss and safe-return banking rules.

Add destructible scenario objects as reward sources after the basic pickup/reward path is reliable. Rewards should be granted once per destruction, not once per collider, animation event, or repeated death notification.

---

## 5. Stats, upgrades, and combat meter

### DeepStats integration status

The repository now contains the embedded DeepStats 1.1.2 package, but it has not been integrated into PunkGame gameplay code.

Confirmed current state:

- The package source and its DeepStats assembly are present.
- PunkGame Gameplay has no DeepStats assembly reference.
- No PunkGame script currently uses DeepStatsInstance.
- The existing package DemoConfiguration is a demo configuration, not the game's production stat setup.
- DeepStatsManager owns static package data and persists itself across scene loads. Create exactly one configured instance in the initialization/bootstrap scene.

### Recommended integration

- Add a reference to the DeepStats assembly from PunkGame Gameplay only. Do not make PunkGame Core or UI depend on DeepStats.
- Create a production DeepStatsConfigurationSO and the game-specific StatType, ModifierScaler, and ModifierTag assets.
- The package's editor tooling generates C# enums and storage constants from those assets. Keep the configuration arrays and generated enums synchronized when adding/removing types.
- Avoid letting demo assets silently become the production stat configuration. The current editor tooling scans ScriptableEnum assets across the project, so review the Demo assets and configuration selection when regenerating code.
- Initialize DeepStatsManager once in Init, before any character creates a DeepStatsInstance.
- Add a small Gameplay-side CharacterStats adapter. It owns one DeepStatsInstance per character, configures base modifiers, and exposes final stat values to the character components.
- Dispose every DeepStatsInstance when its character is destroyed. Do not use the package demo MonoBehaviours as production gameplay components.
- Recalculate final values after modifier/tag changes and before reading stale values. Use deterministic final ranges for the initial game; do not use the package's random-value indexer for ordinary movement speed, health, or attack damage.

### Initial player upgrade pool

Start with four straightforward upgrades:

| Stat | Effect |
|---|---|
| Damage | Multiplies the existing authored attack damage |
| Maximum Health | Increases the player's health capacity |
| Movement Speed | Changes the player's normal movement speed |
| Dodge Distance | Changes the distance/strength of the existing dodge |

Add these only after skills and the first upgrade loop are working:

| Later stat | Effect |
|---|---|
| Skill Damage | Multiplies damage from authored active skills |
| Skill Range | Changes the range/radius of an authored skill |
| Life Steal | Restores a percentage of actual health removed from valid enemies |
| Knockback | Multiplies the existing authored knockback force |

Do not add attack-speed upgrades yet. The current attacks are driven by animation clips and animation events; changing attack speed is not a safe generic percentage change without redesigning the attack timing model.

Keep player skills authored and fixed. DeepStats is for calculating character values and modifiers, not a reason to create a random ability system or a generic RPG framework.

### Required gameplay adapter points

- **Health:** Current maximum health is private. Add a runtime-safe maximum-health update path and define whether increasing maximum health also heals the difference.
- **Movement:** Current movement speed is private. Add a runtime-safe setter or stat application method.
- **Attack:** Damage is authored per AttackStep and passed to WeaponHitbox.Begin. Apply the character damage multiplier at the point where attack damage is sent to the hitbox, without mutating the prefab's base AttackStep data.
- **Dodge:** Add a focused way to apply dodge-distance scaling to the existing dodge movement. Do not rewrite dodge or change its cooldown as a side effect.
- **Knockback:** Apply a multiplier to the existing per-attack knockback value.
- **Life steal:** Calculate healing from actual health removed, not requested damage. Overkill, ignored hits, self-damage, and invalid targets must not generate extra healing.

### Secondary combat bar: recommended design

Recommended name: **Overdrive**.

Overdrive is a 0–100 combat resource that builds from successful combat and can be spent to empower a special attack or active skill.

Suggested starting behavior:

- Gain charge from actual damage dealt.
- Gain a smaller amount from actual damage received, so taking a risk can help recover resource without being more profitable than attacking.
- Optionally grant a small bonus for killing an enemy or performing a well-timed dodge.
- Spend charge to activate or empower authored skills.
- Let the bar decay slowly after the player has been out of combat for a while, in addition to spending it on abilities.
- Reset it on death with the rest of the run state.
- Do not award charge for ignored hits, overkill beyond actual health removed, self-damage, or repeated events for the same hit.

Starting tuning hypothesis (adjust after playtests): 100 maximum charge; successful damage dealt produces more charge than damage received; a normal empowered skill costs 25–40; a major burst costs most or all of the bar. Avoid locking exact conversion rates before observing normal damage values.

### Other meter concepts

| Name | How it builds | How it is spent / reduced | Gameplay identity |
|---|---|---|---|
| Overdrive (recommended) | Damage dealt and a smaller amount from damage taken | Empower skills; slow out-of-combat decay | Direct, readable combat fuel |
| Momentum | Consecutive hits and well-timed dodges | Spent on combo finishers; falls after taking a hit or waiting too long | Rewards aggressive clean play |
| Heat | Attacks and sustained weapon use | Vent to prevent overheat; powerful attacks consume heat | Strong futuristic/robotic identity, but introduces a risk-management loop |
| Adrenaline | Damage taken, low health, close calls | Spend on defensive bursts, emergency dodge, or temporary damage | Comeback mechanic; less focused on offensive mastery |

Start with Overdrive. It matches the requested "build from dealing or taking damage, then reduce/spend it" behavior without introducing another complicated system.

---

## 6. Enemy roster and prefab integration

Eight visual archetype candidates already exist in the Robot Sentries pack. Their proposed roles remain provisional until the supplied ShowScenes and animation rigs are inspected in Unity.

| Tier | Pack prefab | Proposed combat role                                                    |
|---|---|-------------------------------------------------------------------------|
| Standard | P_ChompBot | Existing baseline close-range pursuer                                   |
| Standard | P_HumanoidBot | Weapon-based melee. Holds an axe. More powerful than chomp, but slower  |
| Standard | P_PeekABot | Pop-up and ranged ambusher.                                             |
| Standard | P_MortarBot | Mobile ranged, chibby like chomp.                                       |
| Standard | P_TeslaBot | Ranged specialist; Stays idle, shoots powerful tesla thunders to player |
| Miniboss candidate | P_SpinBot | Spinning melee with a recovery window                                   |
| Miniboss candidate | P_WallBot | Heavy melee / space-control enemy                                       |
| Final-boss candidate | P_TrainerBot | Large close-range boss with multi-hit and smash patterns                |

Important asset facts:

- The package has eight gameplay-model candidates plus P_ChompBot_NoColliders, a colliderless variant. It is not a ninth archetype.
- The original Robot Sentries model prefabs do not contain PunkGame's root Health, EnemyBrain, CharacterMovement, and CharacterAttack composition.
- Compose each chosen model into a PunkGame gameplay prefab. Do not pass the raw model prefab to EnemySpawnManager.SpawnEnemy; it requires a root enemy Health component.
- Validate Animator hierarchy, animation-event forwarding, hitbox placement, colliders, CharacterController scale, NavMeshAgent dimensions, death behavior, and health-bar attachment for every composed prefab.
- Add archetypes one at a time, beginning with the existing Chomp. Do not create all eight before the first hub-to-region loop works.

---

## 7. Validated codebase context and implementation constraints

### Existing systems to reuse

- Player input, movement, dodge, melee combos, animation-event forwarding, hitboxes, team-aware health/damage, knockback, and death behavior already exist.
- Enemy AI is split between EnemyBrain, EnemyStateMachine, EnemyAIMovement, and EnemyVisionSense.
- EnemySpawnManager owns global registration and NavMesh spawning. EnemyHealthBarManager listens to its registration events.
- DamageNumbersManager already listens to Health.Damaged. Reuse it where correctly assigned; do not add a duplicate damage-number system.
- Keep the existing PunkGame Core, Gameplay, UI, Audio, and Utils assembly boundaries.

### EnemySpawnManager limitations

- It explicitly registers enemies listed in its placed-enemy list or created/registered through its API. It does not automatically discover every Health component in the world.
- Its AliveEnemies collection contains registered living enemies only.
- SpawnEnemy(prefab, position, rotation) instantiates at the supplied position and does not validate/sample a NavMesh location.
- RegisterEnemy rejects enemies belonging to a different scene. Keep the first island-world implementation in one gameplay scene; do not assume additive-scene enemy registration works.
- Keep this manager as the world-wide registry/spawn owner. Region controllers maintain their own local membership sets for encounter completion and cleanup.
- Add the global 30-enemy safety cap at the global spawn/registration boundary. Region controllers also need their own smaller active-enemy limits.

### Current scene facts

- **Scene_Islands** is the existing island environment. Static scene inspection found a Terrain, water/underwater environment objects, vegetation/props, a Ground object with a NavMeshSurface, and a reference to Assets/_Punk/Scenes/Scene_Islands/NavMesh-Ground.asset. The Ground surface collects its child Terrain. Verify the baked coverage and shoreline/obstacle behavior in the Editor.
- **Scene_Test_Environment** is a separate, much smaller development scene. It contains HUD/context setup and an EnemySpawnManager configured to start a batch of 20 enemies within a 50-unit radius.
- **Scene_Test_Environment** and **Scene_Player** are currently enabled in Build Settings. Scene_Islands is not enabled there.
- Recommendation: use Scene_Islands as the production gameplay environment. Rename it to Gameplay_Island later if that improves naming consistency. Keep Scene_Test_Environment as a test/crowd harness instead of renaming the 20-enemy test scene into the production world.

### Confirmed technical issues worth retaining in the work plan

- Enemy base prefab NavMeshAgent speed is 3.5 while its CharacterMovement speed is 4. Synchronize these from one intended value or document why the difference is deliberate.
- Player prefab movement speed is 7; do not accidentally reuse the enemy's value for the player.
- EnemyAIMovement assigns integer Random.Range(30, 31), which always returns 30. The base prefab also serializes avoidance priority 30. Choose an intentional priority policy and test real crowd crossings.
- EnemyBrain.SetBehaviorPaused only pauses AI decisions; it does not stop existing body movement. Terminal encounter state must stop/lock movement as well as pause decisions.
- ChompAlert can unpause EnemyBrain when its alert ends. Do not rely on SetBehaviorPaused as the sole barrier/terminal-state lock.
- ChompLeap rejects landing positions containing another EnemyBrain. Test multiple Chomps before changing the collision rule.
- CharacterAnimations.HasParameter enumerates Animator.parameters during checks. CameraShakeService searches for Cinemachine cameras for every impulse. Profile under a representative fight before optimizing.
- WorldToScreenFollower.MoveOffScreen currently has an empty/commented implementation. Fix it before relying on off-screen hiding behavior.
- HealthBar.Start refreshes before cloning its progress-bar material. Verify actual material sharing in Play Mode before changing the order.
- EnemyStateMachine.OnAttackEnded and TickAttack can request the same next state, but SetState ignores an unchanged state. Do not allocate a refactor phase to this alone.
- EnemySounds currently has a maximum playable count of 10, not 8.
- DamageNumbersManager displays incoming DamageInfo.Amount, which can include overkill, and spawns the number above the target rather than at DamageInfo.HitPoint. Keep those semantics in mind when using damage values for Overdrive or life steal.
- PlayerDeath currently calls Revive() after its death routine. The player prefab has no assigned respawn transform, so it falls back to its initial position. Assign a hub respawn target or add a dedicated respawn-point provider.
- CharacterDeath uses scaled WaitForSeconds calls. Do not set Time.timeScale to zero before its death sequence finishes unless that sequence is deliberately changed to use unscaled time.
- PunkGame currently has no project-owned bank/save/checkpoint implementation or test classes. The banked wallet, tutorial skip/replay, and mission progression require a deliberate persistence path.

---

## 8. Scene architecture

Use a scene-based structure similar to the sibling Kingdom-Like project, but keep PunkGame's own assemblies and runtime components.

Proposed scene responsibilities:

| Scene | Responsibility |
|---|---|
| Init | Bootstrap and persistent systems: DeepStatsManager, save/profile service, and any truly persistent services |
| MainMenu | Front-end navigation and start/continue flow |
| UI | Shared UI root, loaded additively where needed; avoid making Gameplay depend on a UI-to-Gameplay reference |
| Gameplay_Island | The fixed island environment, player/world composition, hub, region controllers, teleporters, and gameplay UI context |
| Scene_Test_Environment | Development harness for player/enemy combat, crowd testing, and HUD checks |

- Init should load once and persist the configured systems it owns.
- DeepStatsManager should exist exactly once, be configured before character stats initialize, and survive transitions.
- Keep the island as the production environment scene. Scene_Islands already exists and contains the Terrain/NavMeshSurface.
- Keep the test environment separate. It currently contains the 20-enemy radius batch and should remain useful for repeatable combat testing.
- Add Gameplay_Island/Scene_Islands to Build Settings when it becomes a playable release scene. Do not leave Scene_Test_Environment as the accidental release entry point.
- Preserve the verified assembly direction: Gameplay references UI; UI must not acquire a Gameplay reference without a deliberate dependency-inversion change.

---

## 9. Roadmap phases

### Phase 0 — Lock the world and expedition rules

**Goal:** Establish the island layout and the rules that affect every future system.

- [ ] Use Scene_Islands as the production world candidate and inspect its Terrain, NavMeshSurface, baked NavMesh, and actual walkable coverage.
- [ ] Check the proposed hub and A–D region footprints from the annotated map against the actual Terrain in the Editor.
- [ ] Confirm the map has no intended swimming or water traversal. Add paired teleport points for disconnected areas that matter to the first playable.
- [ ] Create a hub blockout with free health recovery, a bank/stash interaction, and expedition preparation space.
- [ ] Define the first four region identities: A North Forest, B South Wilderness, C Eastern Frontier, and D South Island. The tutorial is a separate low-risk introduction near the hub.
- [ ] Define the holographic containment boundary and the deliberate withdrawal interaction.
- [ ] Confirm region reset on withdrawal/death, repeatability after completion, and repeatable farming rewards.
- [ ] Set the global living-enemy cap to 30 and choose a smaller first-region active cap for playtesting.
- [ ] Keep miniboss/final-boss mission unlock requirements on hold. Reserve boss locations and mission hooks without inventing their unlock conditions.
- [ ] Decide the first run-based upgrade pool and Overdrive's initial tuning range.

**Done when:** the island, hub, four region footprints, teleport links, encounter lifecycle, economy rules, and enemy limits are documented and inspectable in the actual scene.

### Phase 1 — Stabilize existing combat and AI

**Goal:** Make small-group combat stable before adding region orchestration.

- [ ] Open Scene_Test_Environment and verify player/enemy references, animation events, NavMesh bounds, baked data, damage, death cleanup, and re-enable behavior.
- [ ] Correct or deliberately document the enemy agent/body speed mismatch (3.5 vs 4).
- [ ] Replace the fixed integer avoidance priority assignment and test crossing/attack formations.
- [ ] Test simultaneous attacks, hit interruption, dodge cancellation, and movement locks.
- [ ] Reproduce ChompLeap landing conflicts with two or more Chomps.
- [ ] Verify enemy pause/stop behavior with an enemy already moving or attacking.
- [ ] Test the 30-enemy global cap with registered placed enemies and spawned enemies.
- [ ] Profile a steady small-group chase before optimizing repeated Animator queries or camera listener discovery.
- [ ] Verify the enemy audio proximity behavior and current 10-voice playback-group cap.

**Done when:** a small group can pursue and fight without stuck movement, stale locks, duplicate attacks, or uncontrolled enemy registration.

### Phase 2 — Build the safe-hub-to-region vertical slice

**Goal:** Implement one complete trip through the world before building all four regions.

- [ ] Build the hub blockout in Scene_Islands.
- [ ] Add the free health-recovery interaction.
- [ ] Add one low-risk tutorial space and one repeatable dangerous region (start with Region A).
- [ ] Add a region trigger, holographic wall presentation/colliders, spawn transforms, initial enemy group, and a finite reinforcement/objective configuration.
- [ ] Add a withdrawal console/retreat gate that aborts and resets the region.
- [ ] Use the existing EnemySpawnManager for global spawn/registration. Validate NavMesh placement before calling SpawnEnemy.
- [ ] Track only the enemies belonging to this region in its local membership set. Do not add a second global enemy registry.
- [ ] Call EnemyBrain.Engage(player) for the encounter enemies. Do not rely on autonomous sight-range acquisition to start an authored encounter.
- [ ] On completion, retract barriers and mark the region repeatable.
- [ ] On withdrawal or player death, cancel future spawns, clean up region enemies, and reset the region.
- [ ] Assign player respawn to the hub. Preserve the existing death animation/cleanup sequence and do not freeze scaled time early.
- [ ] Verify region rewards remain collected when the player withdraws, and that a repeat activation resets enemy state without duplicating first-clear progression.

**Acceptance criteria:**

- Player can leave the hub, enter Region A, and see the containment encounter begin.
- Every intended enemy is registered and engages the player.
- The encounter completes once when its objective is satisfied.
- The player can deliberately withdraw; the region resets without leaving enemies or barriers behind.
- The player can die and return to the hub; the active region resets.
- The player can safely replay a completed region for repeatable rewards.

### Phase 3 — Make world and combat state readable

**Goal:** Communicate enough information for the player to make risk/reward decisions.

- [ ] Inspect and extend the existing HUD rather than assuming a new MainCanvas is required.
- [ ] Display player health and the Overdrive bar placeholder.
- [ ] Display carried currency and banked currency when the hub/bank UI is open.
- [ ] Display local region state (inactive, active, objective/wave progress, completed, or retreating).
- [ ] Show clear holographic barrier activation/deactivation feedback.
- [ ] Reuse EnemyHealthBarManager for world-space enemy bars.
- [ ] Verify DamageNumbersManager prefab assignments and its actual overkill/position behavior.
- [ ] Add boss health presentation only when miniboss/final-boss encounters exist.
- [ ] Fix WorldToScreenFollower off-screen behavior before treating it as a finished HUD feature.
- [ ] Respect the current assembly direction. Do not add a UI → Gameplay reference to solve HUD access.

**Done when:** the player can understand health, carried risk, encounter progress, and whether a region is safe to revisit.

### Phase 4 — Implement the playable tutorial

**Goal:** Teach the baseline controls through play.

- [ ] Start at or near the hub and guide the player into the low-risk tutorial area.
- [ ] Teach movement and orientation with a contextual prompt/destination.
- [ ] Teach the existing melee attack against a safe target or the first Chomp enemy.
- [ ] Telegraph one attack and require a successful dodge to progress.
- [ ] If the player misses the dodge, permit another attempt; do not softlock the tutorial.
- [ ] Complete the tutorial after the first enemy is defeated.
- [ ] Allow first-time players to skip the tutorial.
- [ ] Allow the tutorial to be replayed from a menu/hub option.
- [ ] Persist tutorial completion in the player profile so the skip/replay state survives application restart.
- [ ] Use Input System-aware prompts rather than hard-coded keyboard-only glyphs.

**Done when:** a new player can learn movement, attack, and dodge by playing; returning players can skip it and deliberately replay it later.

### Phase 5 — Integrate DeepStats and Overdrive

**Goal:** Connect the installed stat package to the existing character components without rewriting the combat architecture.

- [ ] Create the production DeepStats configuration and game-specific stat assets.
- [ ] Review Demo assets and enum generation before regenerating DeepStats code.
- [ ] Add DeepStats assembly reference to Gameplay only.
- [ ] Add exactly one configured DeepStatsManager to Init.
- [ ] Implement CharacterStats as a Gameplay-side adapter with one DeepStatsInstance per character.
- [ ] Apply base values to Health, CharacterMovement, and CharacterAttack.
- [ ] Add the first four upgrades: Damage, Maximum Health, Movement Speed, and Dodge Distance.
- [ ] Add the runtime-safe component APIs needed to apply stat results.
- [ ] Add Overdrive as a separate combat resource, not as a DeepStats stat unless a specific modifier mechanic requires it.
- [ ] Award meter from actual applied damage dealt/received, not requested DamageInfo.Amount.
- [ ] Spend meter on one simple empowered attack/skill. Add decay only after testing a no-decay/spend-only prototype.
- [ ] Dispose character stat instances on destruction and verify scene transitions do not dispose the persistent manager.

**Done when:** player and enemy base values remain authored and deterministic, the first upgrades change real gameplay, and Overdrive builds, spends, and resets correctly.

### Phase 6 — Build the currency, banking, and upgrade loop

**Goal:** Let the player decide how much currency to protect and how much to risk.

- [ ] Implement banked and carried currency as distinct values with one clear source of truth.
- [ ] Add save/load for banked currency. Save tutorial completion and permanent mission flags through the same small profile path.
- [ ] Implement deposit/withdraw at the hub.
- [ ] Implement enemy rewards and a single world pickup.
- [ ] Implement a mid-run purchase terminal that spends carried currency.
- [ ] Add a small set of run-based upgrades using the approved stat adapter.
- [ ] On death, lose carried currency and temporary run upgrades; preserve banked currency.
- [ ] On safe hub return, allow the player to deposit carried currency and recover health for free.
- [ ] Add destructible scenario objects after the enemy reward path is reliable.
- [ ] Guarantee each enemy/object destruction reward is issued once.

**Done when:** deposit, withdrawal, field spending, safe return, death loss, and upgrade reset rules work consistently across restart and scene transitions.

### Phase 7 — Build the eight-archetype roster

**Goal:** Add distinct enemy decisions, not eight differently tuned copies.

- [ ] Keep Chomp as the baseline.
- [ ] Compose each Robot Sentries model into a proper gameplay prefab.
- [ ] Add the four additional standard enemy archetypes one at a time.
- [ ] Give each standard enemy one distinct readable threat.
- [ ] Add the two minibosses only after standard enemy roles are distinct.
- [ ] Add the final boss last.
- [ ] Validate attack telegraphs, animation-event timing, hitboxes, colliders, movement, NavMesh size, audio, health bars, death, and rewards.
- [ ] Keep all archetypes within the shared global 30-enemy safety cap.

**Done when:** all eight archetypes have distinct combat roles and use the shared health/damage/death/reward path without duplicated core systems.

### Phase 8 — Add mission-driven endgame progression

**Goal:** Connect the explorable island to the miniboss and final-boss content.

- [ ] Build the mission framework needed to track objectives and unlock flags.
- [ ] Keep the exact requirements for the two minibosses and final boss open until their missions are designed.
- [ ] Place mission gates and boss locations only after the mission flow is agreed.
- [ ] Ensure a completed mission unlock is permanent/profile data, separate from run-based upgrades and carried currency.
- [ ] Make boss encounters use the same local encounter lifecycle, with boss-specific objectives and presentation.
- [ ] Add a global victory state after the final boss is defeated.

**Done when:** mission completion and boss unlocks are persistent, understandable, and independent from losing run currency/upgrades.

### Phase 9 — Balance and prepare a shareable build

- [ ] Playtest the hub-to-region-to-hub loop with fresh players.
- [ ] Check actual walking time across the Terrain's land routes and tune region spacing accordingly.
- [ ] Tune region rewards so voluntary withdrawal and repeated clears are viable farming choices without making progression trivial.
- [ ] Tune the global 30-enemy cap, per-region active limit, and simultaneous-attacker limit separately.
- [ ] Test teleporter arrival, region entry/exit, hub respawn, repeated deaths, safe deposits, and save/load.
- [ ] Profile measured crowd and UI hot spots.
- [ ] Confirm Init → MainMenu → Gameplay_Island / UI scene loading and unloading.
- [ ] Add Scene_Islands (or its renamed Gameplay_Island equivalent) to Build Settings and ensure the test harness is not the release entry point.
- [ ] Test a standalone build through tutorial, region completion, withdrawal, farming, death, banking, upgrades, and endgame.

**Done when:** the fixed island world launches reliably, all core progression/economy systems behave as designed, and the game can be completed and replayed outside the Editor.

---

## 10. Decisions intentionally deferred

These are not blockers for the first hub-to-Region-A slice:

1. Exact mission objectives and unlock conditions for the two minibosses and final boss.
2. Final enemy composition and reinforcement timing for Regions B–D.
3. Exact Overdrive gain, spend, and decay rates after early combat playtests.
4. Final upgrade costs and the number of upgrade tiers.
5. Whether any field purchases are consumable, temporary, or persistent mission rewards.
6. Whether the northeastern islets become optional exploration, mission areas, or future combat regions.
7. Final names and visual identity for the four dangerous regions.

Do not block the first playable slice on these decisions. Keep the relevant data/configuration authored so they can be filled in later.
