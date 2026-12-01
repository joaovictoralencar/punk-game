# Audio Cue Inventory

This is the working checklist for game audio. Audio assets and BroAudio `SoundID` assignments are still to be selected unless noted otherwise. Create production audio entries in BroAudio's Library Manager; the included BroAudio demo library is reference material, not a confirmed choice of game assets.

Status: `[ ]` not sourced/configured, `[x]` selected and integrated.

## Player

| Status | Cue | Trigger and notes | Pack / BroAudio `SoundID` |
|---|---|---|---|
| [ ] | Footsteps | Animation-timed steps, resolved by the existing `SurfaceIdentifier` / `SurfaceDefinition` system. Map sounds to the surfaces actually used in levels; include variations and avoid rapid repeats. | TBD |
| [ ] | Jump takeoff | Short launch sound; keep separate from the airborne loop, if one is later needed. | TBD |
| [ ] | Landing | Soft and hard landing variants, selected or scaled by `Landed(impactSpeed)`. | TBD |
| [ ] | Dodge | Dash start / quick movement whoosh. | TBD |
| [ ] | Hit reaction | Player grunt or pain response; consider light/heavy variations. | TBD |
| [ ] | Attack voice | Short exertion vocal, with variation to avoid repetition. | TBD |
| [ ] | Sword swing | Separate whoosh for attack wind-up/swing. | TBD |
| [ ] | Sword impact | Contact sound; vary for enemy armor versus world surfaces where appropriate. | TBD |
| [ ] | Death | Player death / defeat cue. | TBD |
| [ ] | Respawn | Add if player respawn is part of the final gameplay loop. | TBD |

## Enemy: Chomp

| Status | Cue | Trigger and notes | Pack / BroAudio `SoundID` |
|---|---|---|---|
| [ ] | Idle chew | Occasional jaw/servo chewing sounds; use a sparse one-shot pattern rather than a constant loop unless the animation needs it. | TBD |
| [ ] | Alert | Recognition or target-acquired cue, if the enemy has a clear alert state. | TBD |
| [ ] | Movement | Mechanical footfalls or servo movement, surface-aware only if useful. | TBD |
| [ ] | Attack wind-up | Brief anticipation sound before the leap/bite. | TBD |
| [ ] | Leap / attack launch | Mechanical launch and/or movement whoosh, synced to the attack animation. | TBD |
| [ ] | Bite impact | Distinguish a successful hit from a miss; impact can vary by target surface. | TBD |
| [ ] | Hit reaction | Metallic/electrical damage response, with light/heavy variation if needed. | TBD |
| [ ] | Death | Electrical shutdown/spark discharge followed by an explosion; keep the sequence aligned with the death VFX. | TBD |

## Environment: Beach

| Status | Cue | Trigger and notes | Pack / BroAudio `SoundID` |
|---|---|---|---|
| [ ] | Beach ambience | Main looping surf bed; use a seamless, appropriately long loop. | TBD |
| [ ] | Wind | Optional low-level layer in the beach ambience, with gusts only if the scene supports them. | TBD |
| [ ] | Animals | Intermittent seabird calls (for example gulls); keep spatial placement and density subtle. | TBD |
| [ ] | Shoreline water | Separate close wave wash/lapping cues if the player can approach the water. | TBD |
| [ ] | Water movement | Splash cues for entering, moving through, or leaving shallow water, if supported by level surfaces. | TBD |

## Shared gameplay and world feedback

| Status | Cue | Trigger and notes | Pack / BroAudio `SoundID` |
|---|---|---|---|
| [ ] | Surface impacts | Reuse the surface mapping for sword hits or other impacts where it improves feedback. | TBD |
| [ ] | Pickups / interactables | Add cues for collectible or interactable objects as those mechanics are finalized. | TBD |
| [ ] | Destruction | Prop breakage or environmental destruction, if present in the level. | TBD |
| [ ] | Checkpoint / objective | Confirmation cue for checkpoints or objective completion, if used. | TBD |

## UI, game states, and music

| Status | Cue | Trigger and notes | Pack / BroAudio `SoundID` |
|---|---|---|---|
| [ ] | UI navigation | Focus/selection, confirm, back/cancel, and disabled/error feedback. | TBD |
| [ ] | Pause | Pause and resume feedback; music/ambience should pause or duck consistently. | TBD |
| [ ] | Game start / end | Level start, victory, defeat, or results cues as applicable. | TBD |
| [ ] | Music | Menu and gameplay themes; consider a combat transition only if gameplay pacing needs it. | TBD |

## Production notes

- BroAudio is already included. Author production entries in the BroAudio Library Manager and assign `SoundID`s from gameplay components rather than hard-coding clip references.
- The project has an existing surface identification system and animation-timed footstep VFX. Keep footstep audio keyed to those same surface definitions so audio and VFX agree.
- The BroAudio demo folder includes example footsteps, beach ambience, wind, UI, and other sounds. Treat those as examples until a specific asset is chosen and cleared for use.
- When choosing sounds from purchased packs, record the pack name and source clip alongside the final `SoundID`.
