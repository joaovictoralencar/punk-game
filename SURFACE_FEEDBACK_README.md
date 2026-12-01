# Surface Feedback System — AI Coding Prompt

Implement a small, data-driven surface feedback system for this Unity project. Plan the work first, then implement it. Keep the design YAGNI: support footsteps and weapon-hit feedback using shared surface definitions, without introducing a general-purpose audio/VFX framework.

## Inspect before editing

Read these files and their relevant call sites/prefab references:

- `Assets/_Punk/Scripts/Core/Combat/DamageInfo.cs`
- `Assets/_Punk/Scripts/Core/Combat/IDamageable.cs`
- `Assets/_Punk/Scripts/Core/Combat/Health.cs`
- `Assets/_Punk/Scripts/Combat/WeaponHitbox.cs`
- `Assets/_Punk/Scripts/Combat/CharacterAttack.cs`
- `Assets/_Punk/Scripts/Characters/CharacterMovement.cs`
- `Assets/_Punk/Scripts/Characters/CharacterAnimations.cs`
- `Assets/_Punk/Scripts/Characters/AnimationEventRelay.cs`
- `Assets/_Punk/Scripts/VFX/AttackHitVFX.cs`
- `Assets/_Punk/Scripts/VFX/HitVFXSurface.cs`
- `Assets/_Punk/Scripts/VFX/DamageHitVFX.cs`
- `Assets/_Punk/Prefabs/pfb_Sword_Base.prefab`
- `Assets/_Punk/Prefabs/pfb_Sword_Basic.prefab`
- `Assets/_Punk/Prefabs/pfb_EnemyBase.prefab`
- `Assets/_Punk/Prefabs/pfb_Enemy_Robot_Chomp.prefab`
- `Assets/_Punk/Prefabs/pfb_Player.prefab`

Search the project for existing audio playback conventions, footstep animation events, surface/material components, ScriptableObject examples, tests, and asmdefs. Don’t assume there is already a footstep system. Preserve the current worktree, including prefab overrides and unrelated changes.

## Plan

Before editing, give a short, ordered plan based on what you found. Then implement it unless you encounter a scope or design issue that requires a decision.

## Design

1. Add a `SurfaceDefinition` ScriptableObject representing reusable surface data (for example metal, flesh, wood, or stone). Keep its fields limited to what this feature needs:
   - footstep sound variations and an optional footstep VFX;
   - hit sound variations and an optional impact VFX.

2. Add a small `SurfaceIdentifier` component that references a `SurfaceDefinition`. Resolve it from the collider involved in a hit. For footsteps, resolve it from the ground collider under the character. Prefer this direct component lookup; only add a PhysicMaterial lookup if the project already has a suitable pattern.

3. Keep weapon identity separate from surface identity. If the current per-weapon hit settings need to become reusable data, use a small optional `HitFeedbackProfile` ScriptableObject for a weapon’s default hit text/effects and only the surface-specific overrides needed to support different weapons hitting different materials. Avoid copying all surface data into each weapon profile.

4. Make the response precedence explicit and deterministic. Prefer a weapon-and-surface override when configured; otherwise use the surface’s normal hit response; use the weapon’s default text/effect as the final fallback. Missing optional data should safely result in no effect or sound.

5. Add an optional footstep emitter to the character. Use existing animation-event routing if it fits; otherwise add the smallest reliable footstep event hook to the current animation setup. Detect the ground surface at each footstep event, not every frame. Don’t add a timer-based locomotion system if the animations can provide footstep events.

6. Keep hit feedback driven by the existing `WeaponHitbox.Hit` event. It already carries the target, struck `Collider`, `DamageInfo`, and result. Do not add a target reference to `DamageInfo`; it already carries hit position/direction, and the event provides the target and collider needed for surface lookup.

7. Keep `DamageHitVFX`’s death/body effect separate from contact-hit feedback. Avoid reintroducing duplicate impact spawning from both the weapon and damaged target.

## Constraints

- Keep new components optional; unconfigured assets should preserve existing behavior and not throw.
- Reuse the project’s serialization, naming, and audio conventions.
- Preserve the current sword text variants and their configured scale (`0.5`) while migrating settings.
- Don’t edit third-party CFXR prefabs or create a global manager, event bus, pooling layer, enum for every surface, or broad PhysicMaterial registry unless existing project patterns make one necessary.
- Don’t mass-edit scenes or prefabs to assign surfaces. Add only the minimal example asset/component configuration needed to demonstrate the system.
- Add focused tests only if the existing test setup supports them.

## Verify

Run the smallest relevant build/test available. Check prefab references and serialized fields after migrating them, and report which surfaces/components still need to be assigned in Unity for footsteps or surface-specific effects to appear.
