# Copilot Instructions

## Project

- Unity `6000.7.0b10` (beta) 3D action-game project using C#, URP, the new Input System, Cinemachine, NavMesh, Odin Inspector, PrimeTween, BroAudio, and Damage Numbers Pro.
- The source of truth is the Unity asset database under `Assets/`; preserve `.meta` files for every added, moved, or deleted asset.
- Project assembly definitions are under `Assets/_Punk/Scripts/`. Keep dependencies inside assembly boundaries: Core, Gameplay, UI, Audio, and Utils are separate assemblies.
- Generated IDE/build artifacts are ignored, including `Library/`, `Temp/`, `Obj/`, `Build/`, `Builds/`, `Logs/`, `UserSettings/`, `*.sln`, `*.csproj`, and `.vs/`.

## Build, test, and lint

### Normal workflow

Open the repository in Unity Hub with Unity `6000.7.0b10`. The main gameplay scenes are:

- `Assets/_Punk/Scenes/Scene_Player.unity`
- `Assets/_Punk/Scenes/Scene_Islands.unity`
- `Assets/_Punk/Scenes/Scene_Test_Environment.unity`

Use `File > Build Profiles` or the active platform build profile for player builds. There is no checked-in custom build script or `executeMethod` entry point.

The generated `punk-game.sln` can be compiled with an IDE after Unity has generated or refreshed project files:

```powershell
dotnet build .\punk-game.sln
```

This is a C# solution check, not a substitute for opening/building the Unity project.

### Tests

No repository test classes or test assembly were found. Unity Test Framework packages are present, but no `EditMode` or `PlayMode` tests currently exist.

Once tests are added, use the Unity batch mode runner with the exact filter for a single test:

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.7.0b10\Editor\Unity.exe" `
  -batchmode -nographics -quit `
  -projectPath "C:\Users\Windows 10 Pro\Documents\Git\punk-game" `
  -runTests -testPlatform EditMode `
  -testFilter "FullyQualifiedName~Namespace.Class.TestMethod" `
  -logFile -
```

Replace `EditMode` with `PlayMode` for play-mode tests. To run one entire suite, omit `-testFilter`.

There is no configured lint command or lint configuration in the repository.

## Architecture

### Combat and health

`PunkGame.Core.Combat` owns framework-neutral combat contracts: `Health`, `IDamageable`, `DamageInfo`, `DamageResult`, `HitStrength`, and `Team`.

Damage flows through `WeaponHitbox.TryHit` -> `DamageInfo` -> `IDamageable.TakeDamage(...)`. `Health` is the concrete implementation and emits `Damaged`, `HealthChanged`, and `Died`. Friendly fire and damage eligibility are determined by `Team` and `CanTakeDamage`.

`CharacterAttack` owns combo state, combo input buffering, animation/weapon-hitbox activation, movement locks, and cancellation. It relies on animation event methods such as `OnHitboxOn`, `OnHitboxOff`, `OnRootMotionOn`, `OnRootMotionOff`, and `OnAttackEnd`; changes to attack timing or state must preserve those event contracts.

### Movement and action coordination

`CharacterMovement` is the shared runtime movement implementation. It owns:

- `CharacterController` motion and gravity
- move/rotate/jump lock counters
- horizontal velocity overrides
- vertical motion overrides
- animation root motion
- ground checks

Multiple systems share `CharacterMovement` with counted locks. Every `AddMoveLock`, `AddRotateLock`, or `AddJumpLock` must be paired with the corresponding remove by the same system. `Dodge`, `Attack`, `Knockback`, and death behavior coordinate through this API rather than by directly replacing one another's velocity.

The classes under `Assets/_Punk/Scripts/Characters/` and `Assets/_Punk/Scripts/Combat/` provide reusable character/action behavior. `PlayerController` translates camera-relative input and asks those components to act.

### Player and enemies

`PlayerInputHandler` adapts Unity Input System callbacks into movement and action events. `PlayerController` subscribes to those events and converts movement into camera-relative world directions.

Enemy behavior is split intentionally:

- `EnemyBrain` is the Unity-facing composition root and command API.
- `EnemyStateMachine` is plain C# patrol/chase/attack decision logic.
- `EnemyAIMovement`, `CharacterAttack`, and `EnemyVisionSense` provide movement, combat, and sensing dependencies.
- `IEnemyCommandReceiver` exposes `Engage`, `ClearTarget`, and `ReturnToPatrol`.

Keep Unity lifecycle and scene access in `EnemyBrain`; keep replaceable targeting and state decisions outside MonoBehaviour lifecycle where practical.

### Scene integration and UI

`GameplayContext` and `UIContext` are scene-level context objects that provide the Cinemachine output camera and UI screen-space root.

`EnemySpawnManager` owns enemy registration and NavMesh spawning. `EnemyHealthBarManager` observes spawn registration events and binds/destroys world-space health bars. Enemy health bars should follow the existing manager/event path rather than creating independent lookups or managers.

### Feedback data

The surface-feedback system is data-driven:

- `SurfaceDefinition` is a ScriptableObject for reusable surface footstep/hit VFX.
- `SurfaceIdentifier` resolves the surface from a struck collider or fallback component hierarchy.
- `HitFeedbackProfile` separates weapon identity from surface identity.
- `WeaponHitbox.Hit` carries the target, `Collider`, `DamageInfo`, and `DamageResult`; use that event for surface-specific hit feedback.
- Do not add target data to `DamageInfo`, duplicate impact spawning, or create a global event bus/pooling system.

## Key conventions

- Follow the existing namespaces and file organization: `PunkGame.Core.Combat`, `PunkGame.Combat`, `PunkGame.Characters`, `PunkGame.Player`, `PunkGame.Enemies`, `PunkGame.UI`, `PunkGame.VFX`, `PunkGame.Integrations`, and `PunkGame.Audio`.
- The project uses Odin attributes (`FoldoutGroup`, `SerializeField`, `Required`, `MinValue`, `Button`, `ShowInInspector`) extensively. Keep serialized/private fields and grouped Inspector configuration consistent with neighboring classes.
- Cache serialized component references in `Reset()` and `Awake()`, and use `[DisallowMultipleComponent]` for components that must have only one instance.
- Respect `[DefaultExecutionOrder]` dependencies. Player/controllers are order `0`, action drivers such as Dodge/Attack/Knockback are order `5`, and `CharacterMovement` is order `10`.
- Subscribe to C# events in `OnEnable` and unsubscribe in `OnDisable` (or dispose state machines before teardown). Reset runtime overrides and lock state on disable when the component may be reused.
- Prefer `Try...`/safe public APIs for optional configuration. Unassigned surfaces, hit profiles, clips, and context references should preserve existing behavior instead of throwing.
- Use flat, Y-zeroed vectors for gameplay facing, direction, and distance calculations unless vertical movement is explicitly required.
- Keep animation state names and state-machine behavior synchronized with `AttackStep.Clip.name` or `AttackStep.StateNameOverride`.
- Preserve prefab and scene serialized state when changing components. Unity will also require matching `.meta` files for asset additions/removals.

## BroAudio

BroAudio gameplay code must use `Ami.BroAudio`. Author and assign sound entities in **Tools > BroAudio > Library Manager** with serialized `SoundID` fields; do not hard-code clip references or edit BroAudio `.asset` library YAML directly.

Use `BroAudio.Play(id)`, spatial overloads such as `BroAudio.Play(id, worldPosition)`, or `id.Play()` for playback. Use the BroAudio stop/pause/volume APIs instead of direct `AudioSource` control. An unset `SoundID` is a silent no-op; guard optional state with `id.IsValid()` where appropriate.

The configured `Assets/_Punk/Audio/Library.asset` entities include `BeachWaves`, `BeachBirds`, `BeachWind`, `UIConfirm`, and `UIBack`. They are currently library entries and are not yet assigned to gameplay triggers. Add gameplay wiring with serialized `SoundID` fields, not raw audio sources.
