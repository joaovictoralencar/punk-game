# HelloDev Bootstrap

A small Unity package for explicit, ordered asynchronous startup. Add a `BootstrapScope`
to a composition-root GameObject and place `IBootstrapSystem` components in its list in
the order they should initialize. By default, each scope creates its own `BootstrapContext`.
An additive scene can instead be initialized with a context explicitly supplied by its session
owner. There is no singleton, static readiness flag, automatic scene discovery, or priority scale,
and the package does not depend on a third-party DI framework.

The portable `HelloDev.Bootstrap.Core` assembly contains `BootstrapContext`, `IBootstrapSystem`,
and `BootstrapRunner`; it has no UnityEngine reference. `HelloDev.Bootstrap` contains the Unity
components and adapters.

## System implementation

Use `RegisteredBootstrapServiceBehaviour<T>` for a service in a scope's ordered list,
`RegisteredServiceBehaviour<T>` for a service created later, or `BootstrapSystemBehaviour` for a
system that publishes no service. The registered bases own contract registration and cleanup:

```csharp
using System.Threading;
using System.Threading.Tasks;
using HelloDev.Bootstrap;

public sealed class SaveSystem : RegisteredBootstrapServiceBehaviour<ISaveService>, ISaveService
{
    protected override ISaveService Service => this;

    protected override Task InitializeServiceAsync(CancellationToken token)
    {
        // Initialize before the base publishes this service to the context.
        return Task.CompletedTask;
    }

    protected override void ShutdownService()
    {
        // Release resources owned by this system.
    }
}
```

This class registers its contract without `Context.Register` or `Context.Unregister` calls in the
implementation. The scope's Inspector list still defines startup order; it is not a per-dependency
registration list. Systems can implement `IBootstrapSystem` directly when they need full control.
The scope reports start/completion/failure, supports cancellation and per-system timeouts, and shuts
down completed systems in reverse order.

## Choosing the lifecycle

- Use `BootstrapSystemBehaviour` for a scene component in the scope's ordered startup list. The
  base stores the injected context and pairs initialization with shutdown; implement only the
  system-specific work.
- Use `RegisteredBootstrapServiceBehaviour<T>` for a session or scene service in that list. The
  base publishes its contract after successful initialization and unregisters it on shutdown.
- Use `RegisteredServiceBehaviour<T>` for an object created later, such as a spawned player.
  Its owner supplies the scope context, and the base publishes the contract after initialization
  and removes it when the component is disabled.
- Implement `IBootstrapSystem` directly for a plain C# system, a non-Unity host, or when the system
  needs full control of registration and partial-failure cleanup. The direct implementation owns
  its own cleanup.

The Unity `BootstrapScope` takes `MonoBehaviour` components in its Inspector list. The portable
`BootstrapRunner` accepts any `IBootstrapSystem`, including plain C# objects.

## Direct implementation

This example shows the ownership a base class would otherwise handle. `ISaveService` and
`SaveService` are application types, not package types.

```csharp
using System;
using System.Threading;
using System.Threading.Tasks;
using HelloDev.Bootstrap;

public sealed class SaveBootstrapSystem : IBootstrapSystem
{
    private BootstrapContext _context;
    private ISaveService _service;

    public async Task InitializeAsync(BootstrapContext context, CancellationToken token)
    {
        var service = new SaveService();
        try
        {
            await service.InitializeAsync(token);
            token.ThrowIfCancellationRequested();
            context.Register<ISaveService>(service);
            _context = context;
            _service = service;
        }
        catch
        {
            service.Dispose();
            throw;
        }
    }

    public void Shutdown()
    {
        _context?.Unregister<ISaveService>(_service);
        _service?.Dispose();
        _service = null;
        _context = null;
    }
}
```

For a non-Unity host, pass plain C# systems to the portable runner:

```csharp
using System.Threading;
using HelloDev.Bootstrap;

var runner = new BootstrapRunner(new IBootstrapSystem[] { new SaveBootstrapSystem() });
await runner.InitializeAsync(cancellationToken);
// Use runner.Context while the session is active.
runner.Shutdown();
```

In Unity, the main `BootstrapScope` is the composition root. After its `Ready` event, pass
`scope.Context` explicitly to dynamically created services. The scope's `LifetimeToken` lets those
services cancel work when the owning scene is disabled. A spawned service can call
`player.ConfigureAsync(scope.Context, scope.LifetimeToken)`.

### Additive scenes in the same session

Keep one main scope as the session owner. In an additive scene, add another `BootstrapScope` to the
scene entry object and disable **Start Automatically**. After loading the scene, the session owner
passes its existing context to that scene's entry point:

```csharp
await uiSceneScope.InitializeAsync(sessionScope.Context, sessionScope.LifetimeToken);
```

The UI scene's ordered systems can now resolve the same player and session services. When the UI
scene unloads, disabling its scope cancels its lifetime and shuts down only the systems listed in
that scope, in reverse order. It does not clear or shut down the shared session context. The scene
loader and the game decide how to obtain the UI scope component; the package does not load scenes
or search for entry points. Unload additive scenes before disabling the session owner so their
consumers unsubscribe while the session services are still available.

## Minimal setup

1. Add `BootstrapScope` to the scene's composition-root GameObject.
2. Add system components to the same scene or another referenced scene object.
3. Drag those components into `_systems` in dependency order.
4. Consumers read `BootstrapScope.Context` through an explicit reference supplied by the project.

Lifecycle traces use `HelloDev.Logging.Logger` at verbose level under the `Bootstrap` system ID.
Enable `Logger.IsVerboseEnabled` to see them and disable it to hide them; you can also disable the
`Bootstrap` system in the logger settings. Startup follows the `_systems` list from top to bottom;
shutdown runs in reverse. The Player and Inventory sample emits these traces from both scopes so
the shared session and UI scene order is visible in the Console.

The package does not decide which scenes persist, create a global root, search the scene for
systems, or define game-specific service contracts. Those choices remain with the application.

## Package layout

- `Runtime/Core`: Unity-independent context, system contract, and runner.
- `Runtime/Unity`: MonoBehaviour adapters and lifecycle base classes.
- `Tests/EditMode` and `Tests/PlayMode`: core and Unity integration tests.
- `Samples~/PlayerInventory`: importable player/inventory example with scripts, scene, prefab,
  and the scene's UI font dependency.
- `Documentation~`: development roadmap and package notes.

## API

- `IBootstrapSystem`: async initialization and shutdown contract.
- `BootstrapSystemBehaviour`: optional template base for initialization and shutdown.
- `RegisteredBootstrapServiceBehaviour<T>`: ordered scope service with automatic registration.
- `RegisteredServiceBehaviour<T>`: template base that registers a contract only after setup succeeds.
- `BootstrapContext`: instance-scoped typed service registration and lookup.
- `BootstrapScope`: ordered startup orchestration, timeout, progress events, cancellation,
  reverse shutdown, and explicit initialization with a shared context.
- `BootstrapScope.LifetimeToken`: cancellation signal for work owned by that scope's scene lifetime.

## Tests and next steps

Package tests live under `Tests/EditMode` and `Tests/PlayMode`. They cover context behavior,
ordered startup, rollback, timeout cancellation, dynamic service registration, disable/re-enable,
scope re-enable with a fresh context, automatic registration by an ordered service, shared-context
additive scopes, additive unload cancellation, failure cleanup, and cancellation when a component
is disabled during initialization. In a consuming project, enable the package in the project's
`testables` list to run them from Unity Test Runner. See
[`Documentation~/Evolution-Plan.md`](Documentation~/Evolution-Plan.md) for the release roadmap.

MIT License. See `LICENSE`.
