# Punk Game Scene Bootstrap Migration Plan

## Goal

Start the game from a small `GameStart` scene, use the HelloDev Loaders package for Addressables scene loading, and use HelloDev Bootstrap to control initialization order and share services across scenes.

The main menu is intentionally out of scope for the first migration. The startup structure should leave room to add it between `GameStart` and `Essential` later.

## Decisions

- Add a new `Scene_GameStart` (or similarly named) scene as the first regular build scene.
- Mark one `GameStart` app-root GameObject `DontDestroyOnLoad`. It owns the long-lived Bootstrap scope, context, and scene loader service. Keep persistence at this app-root level rather than marking gameplay scene scopes or individual systems persistent.
- Load `Scene_Essential`, `Scene_Islands`, and `Scene_UI_Game` as Addressable scenes, additively. The Addressables group has already been created; this plan only verifies its entries and references.
- Do not add Kingdom's `SceneLoaderLocatorSO`. Register the loader as an `ISceneLoader` service in Bootstrap's `BootstrapContext` and resolve it from the context.
- Adapt Kingdom's loading screen visuals into a Punk-owned Addressable prefab. The loader package instantiates and hides the configured prefab. Its `SceneLoader` does not invoke the `ILoadingScreen` callbacks, so progress display needs an explicit implementation if desired.
- Await each load and each loaded scene's `BootstrapScope.InitializeAsync` before proceeding. Do not use `LoadSceneAsyncForget` for the startup chain.
- Prefer additive loads for Essential, Island, and UI so scene replacement is explicit. Reserve `Single` loads for deliberate whole-scene transitions; the persistent app root survives them.

## Target startup flow

```text
Scene_GameStart (regular build startup scene)
  Persistent app-root GameObject (DontDestroyOnLoad)
    BootstrapScope
      1. Register the HelloDev SceneLoader as ISceneLoader
      2. Load Scene_Essential additively
      3. Initialize Essential's scope with the shared BootstrapContext

Scene_Essential (gameplay/session scene)
  BootstrapScope
    1. Initialize camera and gameplay services
    2. Load Scene_Islands additively; initialize its scope; confirm world/NavMesh readiness
    3. Load Scene_UI_Game additively; initialize its scope; register UIContext
    4. Initialize gameplay consumers that need the world and UI
```

`GameStart` owns the loader's lifetime and remains available for later transitions. Its persistent root needs a clear duplicate-root policy so reloading `GameStart` cannot create a second loader/context. Essential owns gameplay-session systems. Island and UI scopes receive the same context explicitly and remain scene-bound and unloadable. The main menu can later be loaded by `GameStart` without changing scene-loader ownership.

## Migration steps

### 1. Establish the startup scene

- Create `Scene_GameStart` with a small composition root: a persistent app-root GameObject containing `BootstrapScope`, HelloDev `SceneLoader`, a loader-service binding, and the startup system.
- Add app-level root behavior that calls `DontDestroyOnLoad` on that GameObject and handles duplicate roots. Do not add automatic persistence to `BootstrapScope` or every `IBootstrapSystem` component.
- Configure the scope to start automatically and list systems in dependency order.
- Add a clearly named Bootstrap service binding, `SceneLoaderServiceBinding : BootstrapServiceBehaviour<ISceneLoader>`, which validates and publishes the referenced `SceneLoader` component.
- Add an awaited startup system after that adapter. It resolves `ISceneLoader` from `Context`, loads Essential, finds its `BootstrapScope`, and awaits initialization with the same context.
- `AppStartSystem` loads Essential additively, makes it active, and initializes its scope with the shared context. Essential's scope must have automatic startup disabled.
- Keep only this app root persistent across scene transitions. It should not contain gameplay cameras or duplicate Essential content.

**Checkpoint:** Running `Scene_GameStart` creates one persistent app root, loads Essential once, and Essential can read the loader service from the shared context.

### 2. Wire and validate Addressables

- Confirm `Scene_Essential`, `Scene_Islands`, and `Scene_UI_Game` are entries in the Addressables group already created.
- Create serialized `AssetReference` fields for those scenes and assign the correct entries in the Inspector.
- Keep `Scene_GameStart` as the regular startup scene. Remove stale build-list entries for the missing `Scene_Player.unity` and sample `Inventory_UI` where appropriate.
- Verify the project has Addressables settings and can build/load the group's content for the intended development workflow.

**Checkpoint:** Each scene reference resolves and loads through `ISceneLoader` in Play Mode.

### 3. Add explicit scopes to the gameplay scenes

- Add a `BootstrapScope` to Essential and make it wait for an explicit context.
- Add explicit-context scopes to Island and UI.
- Give Island a real readiness system only for work that must be awaited, such as validating required scene references or NavMesh readiness. Avoid a no-op system just to produce a ready message.
- Initialize scopes only after the loader reports their scenes loaded. Resolve the corresponding `Scene` and scope, then await initialization with the shared context.

**Checkpoint:** Essential can load and initialize Island and UI in order; each scope reports the named systems it completed.

### 4. Move UI services to the UI scene

- Move `UIContext` into `Scene_UI_Game` and assign its camera and screen-space root.
- Register `UIContext` in the shared context when the UI scope initializes.
- Keep `EnemyHealthBarManager` dependent on both the enemy-spawn service and `UIContext`; initialize it only after both are registered.
- Confirm the health bar prefab and screen-space root references are valid. Essential currently has a `UIContext` whose `_screenSpaceRoot` is unset.

**Checkpoint:** HUD elements render with Essential's camera, and enemy health bars are parented under the UI scene's screen-space root.

### 5. Move gameplay startup out of Unity `Start`/`OnEnable`

- Convert `EnemySpawnManager` initialization from `Start` into an ordered Bootstrap system or a Bootstrap system adapter. It must not query/spawn against Island before Island is ready.
- Convert `EnemyHealthBarManager` event subscription and initial synchronization from `OnEnable`/`Start` into Bootstrap initialization.
- Pair event subscriptions and spawned objects with shutdown cleanup so scopes can unload safely.
- Keep `Awake` limited to local component setup; use Bootstrap for cross-scene dependencies and readiness.

**Checkpoint:** Enemy and health-bar behavior begins only after Island and UI initialization has completed.

### 6. Add ordered loading and rollback to Essential

- Order Essential systems so the camera/gameplay context is ready before consumers need it.
- Load Island first if gameplay systems require its NavMesh; await its scope before continuing.
- Load UI and await its scope before initializing UI consumers.
- On cancellation or failure, shut down initialized child scopes and unload any scenes already loaded.
- On normal Essential shutdown, disable child scopes first, then unload UI and Island through the loader, then release Essential's gameplay systems.

**Checkpoint:** A failed or canceled UI load does not leave Island loaded or leave listeners subscribed.

### 7. Adapt the loading screen

- Use Kingdom's loading screen as a visual reference, not as a direct prefab dependency. Its prefab uses Kingdom UI style components and a fallback camera.
- Create a Punk-owned Addressable loading-screen prefab and assign it to the loader's `_loadingScreenReference`.
- Prefer a screen-space overlay that works with the game's existing camera setup.
- Decide whether a static transition screen is enough. If progress is needed, add a Punk component that explicitly reads the loader's `GlobalProgress`; the package's `SceneLoader` does not call `ILoadingScreen.OnProgress`.

**Checkpoint:** The loading screen appears during scene loads and releases cleanly after completion/cancellation.

### 8. Update startup/build configuration and verify

- Set `Scene_GameStart` as the first regular build scene.
- Keep gameplay scenes Addressable and use their `AssetReference`s for loading.
- Verify the stale `Scene_Player.unity` build entry is removed; that file is currently absent. The existing build list also includes the sample `Inventory_UI` and omits Island/UI_Game.
- In Play Mode, confirm: GameStart remains loaded; Essential, Island, and UI load exactly once; camera/context are shared; NavMesh-dependent enemy behavior works; health bars appear and follow; shutdown/reload leaves no duplicate services or listeners.

**Completion criterion:** A fresh run from `Scene_GameStart` reaches a working Essential + Island + UI gameplay session with ordered initialization and clean teardown.

## Current scene findings

- `Scene_Essential` contains the main camera, `GameplayContext`, `CameraShakeService`, `EnemySpawnManager`, `EnemyHealthBarManager`, and a `UIContext` whose screen-space root is null.
- `Scene_Islands` contains environment content and baked NavMesh data, with little game-specific startup logic.
- `Scene_UI_Game` contains the HUD/canvas and health bar UI but does not currently own a `UIContext` or Bootstrap scope.
- `EnemySpawnManager` currently performs startup work in `Start`; `EnemyHealthBarManager` subscribes/synchronizes in `OnEnable` and `Start`. Those callbacks are not ordered by Bootstrap.
- The current `EditorBuildSettings` lists Essential, a missing `Scene_Player.unity`, and the sample `Inventory_UI`; the desired gameplay scenes are not currently listed there.

## Kingdom-like reference pattern

- `Assets/_Project/Scripts/System/AppStart.cs`: serialized scene references and startup load request.
- `Assets/_Project/Scripts/System/SceneLoader/SceneLoaderManager.cs`: HelloDev loader component wrapper and lifetime hooks.
- `Assets/_Project/Scripts/System/SceneLoader/SceneLoaderLocatorSO.cs`: Kingdom's global lookup, intentionally replaced here by Bootstrap context registration.
- `Assets/_Project/Prefabs/UI/pfb_UI_LoadingScreen.prefab` and `Assets/_Project/Scripts/UI/UI_LoadingScreen.cs`: visual/loading-screen reference.
