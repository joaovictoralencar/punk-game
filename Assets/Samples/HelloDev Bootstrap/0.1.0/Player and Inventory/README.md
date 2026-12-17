# Player and inventory sample

This sample includes a ready-to-open scene and the capsule player prefab adapted from the project's `Test_Scene`. Its serialized scene components use the package sample scripts and `BootstrapScope`.

## Run it

1. In Package Manager, select **HelloDev Bootstrap** and import **Player and Inventory** from its Samples section.
2. Add both `Scenes/Test_Scene.unity` and `Scenes/Inventory_UI.unity` to Build Settings or the active Build Profile.
3. Open `Scenes/Test_Scene.unity` and enter Play Mode. Its spawner creates the player at runtime; after the player is ready, the sample loads `Inventory_UI` additively and passes it the session context.
4. Watch the Console: the player finishes its simulated profile load and registers, then the separate inventory scene binds to that same player instance.
5. While playing, use the component context menu on `Inventory` in the additive UI scene to add a potion, deal 10 damage, or trigger game over directly. The player and UI emit verbose logs through `HelloDev.Logging.Logger`.

The session scope order is `SamplePlayerSpawner`, then `SampleAdditiveUiSystem`. The spawner creates the player at runtime and passes the scope context to it. `RegisteredServiceBehaviour<T>` owns the player's async setup and registration; the inventory itself is plain C#. The loader explicitly resolves `IExamplePlayer` before loading the additive UI scene, making that dependency visible and failing early if the scope order is wrong. The UI scene has its own scope with automatic startup disabled; the loader initializes it using the session context, and the panel resolves the same player from that context.

Lifecycle and sample gameplay traces use the `Bootstrap` logger system and verbose level. Toggle `Logger.IsVerboseEnabled` to show or hide them. The separate scene retains the sample UI layout from the project, but the panel reports state in the Console. On session shutdown, the loader disables the UI scope first so it unsubscribes before the player is shut down.

The package declares Unity UI as a dependency for the scene's TextMeshPro layout and includes the font resources used by the scene under `Dependencies/TextMeshPro`.
