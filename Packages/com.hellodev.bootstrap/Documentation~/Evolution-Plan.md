# Package evolution plan

## Goal

Keep the package easy to understand and portable. Add lifecycle features only when a concrete
game flow needs them, and prove each addition with a small sample and tests before expanding it.

## Design rules

- Keep service state in an explicit `BootstrapContext` instance; no global singleton or locator.
- Keep initialization order explicit; no scene discovery or numeric priority system.
- Let a composition root own a session context and pass it to objects that need it.
- Fail clearly when a required dependency is absent. Add asynchronous waiting only when a real
  flow demonstrates that it is needed.
- Keep Unity scene loading outside the portable core.

## Completed baseline — package 0.1.0

- The portable core provides `BootstrapContext`, `IBootstrapSystem`, and `BootstrapRunner`.
- Unity adapters provide `BootstrapScope`, `BootstrapSystemBehaviour`, and
  `RegisteredBootstrapServiceBehaviour<T>` and `RegisteredServiceBehaviour<T>` for scope-owned
  and dynamically created services.
- The player/inventory sample includes a scene, prefab, scripts, and UI font dependency.
- Unity 6.7 verification: Edit Mode 6/6 and Play Mode 6/6 passed. The sample was exercised
  through player spawn, service registration, and one damage event.

## Incremental roadmap

### 1. Finish validating the current sample

- Verify the sample through Package Manager's sample import flow, not only its checked-in
  `Assets/Samples` copy.
- Run the existing suites and sample in Unity 6.0, the declared minimum version.

**Done when:** the scene imports cleanly, the player registers after initialization, damage updates
the consumer, the additive UI resolves that same player, and both test suites pass in the minimum
Unity version.

### 2. Prove dependencies for runtime-spawned services

- Keep `ConfigureAsync(context, token)` as the explicit handoff for spawned services.
- Cover a spawned service reading an already-registered dependency from its context during
  initialization in Play Mode tests.
- Test that a missing required dependency fails initialization, cleans up partial work, and never
  publishes the service.
- Document that callers should initialize a service only after its required services are ready.

Do not add a dependency graph or late-service waiting API in this step.

**Done when:** the sample or a focused Play Mode test proves both successful and failed dependency
resolution without adding global state or automatic discovery.

**Implementation started:** Play Mode coverage exists for successful and failed runtime dependency
resolution. The sample deliberately omits fake audio/save services: they added unrelated gameplay
concepts to an example focused on player registration and cross-scene context sharing. These checks
still need to run in Unity before this step is complete.

### 3. Share the session context with an additive scene

- Keep one session owner and one session `BootstrapContext`.
- An additive `BootstrapScope` can opt out of automatic startup and accept the session context
  through `InitializeAsync(context, token)`.
- Each scope owns only its explicit ordered systems and shuts those systems down in reverse order;
  a scene scope does not clear the shared context.
- The sample has a separate inventory UI scene; its loader passes the session context and disables
  the UI scope before requesting scene unload so listeners unsubscribe before the player shuts down.
- Ensure scene initialization failure and unload cancellation clean up only that scene's systems.

Today, each `BootstrapScope` creates its own context. A second scope therefore cannot see the first
scope's services by default. Use the explicit shared-context entry point for shared-session scene
systems; keep scene ownership explicit and do not introduce a global service locator.

**Implementation started:** the Play Mode suite now creates separate runtime scenes and verifies
that the UI scope resolves the same service instance, preserves the session service on UI unload,
and cancels initialization when that scene unloads. The cases still need to run in Unity.

**Done when:** the additive UI sees the same player instance as the game scene, and unloading the
UI removes its subscriptions and scene-owned registrations without shutting down the session.

### 4. Decide whether late dependencies need an API

Use the additive-scene sample to learn whether dependencies always exist before a scene starts. If
a real flow needs a service that may register later, compare an explicit readiness task/event with
a `WaitFor<T>(CancellationToken)` API. Add one only after defining cancellation, timeout, duplicate
registration, and shutdown behavior. Otherwise, keep fail-fast lookup as the contract.

### 5. Prepare a release

- Run tests and sample in Unity 6.0 and a current supported Unity release.
- Add CI for package compilation and Edit Mode/Play Mode suites.
- Add a changelog and migration notes from the older Bootstrap repository.
- Review package metadata, bundled sample asset attribution, documentation, and Asset Store layout.
- Publish/tag only after the release checks pass.

## Current verification notes

- Unity 6.7: Edit Mode 6/6 passed; Play Mode 6/6 passed.
- The sample's initial registration and damage path were checked manually. The actual Package
  Manager import flow remains for step 1.
- Removed the unused pre-placed player prefab from the package scene; the ordered spawner is now the
  only player creation path, avoiding an unregistered duplicate beside the runtime player.
- The imported `Assets/Samples/HelloDev Bootstrap/0.1.0/Player and Inventory` copy differs from
  `Samples~`: it has a local player material and serialized scene edits. Preserve it; verify a clean
  Package Manager import without overwriting the current imported copy.
- Only Unity 6.7 is installed in this environment; Unity 2022.3 verification needs another install
  or a CI runner.
- The Unity project reported an unrelated warning that `PunkGame.Utils.asmdef` has no scripts.
