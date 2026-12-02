# Audio Cue Inventory

This is the working checklist for game audio. Create production audio entries in BroAudio's Library Manager; the included BroAudio demo library is reference material, not a confirmed choice of game assets.

Status: `[ ]` no source selected, `[~]` source candidate imported but not yet authored in BroAudio, `[x]` entity authored and configured in a BroAudio library; gameplay wiring is tracked separately.

The five entries in the initial batch now exist as BroAudio entities under `Assets/_Punk/Audio/Library/` and reference `Assets/_Punk/Audio/Library.asset`. They are configured but not yet wired to gameplay.

## Player

| Status | Cue | Trigger and notes | Pack / BroAudio `SoundID` |
|---|---|---|---|
| [ ] | Footsteps | Animation-timed steps, resolved by the existing `SurfaceIdentifier` / `SurfaceDefinition` system. Map sounds to the surfaces actually used in levels; include variations and avoid rapid repeats. | TBD |
| [x] | Jump takeoff | `CharacterMovement.Jumped`; transform-following one-shot. | `PlayerJump` |
| [x] | Landing | `CharacterMovement.Landed(fallHeight)`; sound and VFX only play above the shared fall-height threshold. | `PlayerLand` |
| [x] | Dodge | `CharacterDodge.Dodged`; transform-following one-shot. | `PlayerDodge` |
| [x] | Hit reaction | `Health.Damaged`; impact one-shot at `DamageInfo.HitPoint` (no suitable player vocal clip was found). | `PlayerHit` |
| [x] | Attack voice | `AnimationEventRelay.AttackVoice`, placed 80 ms before the sword whoosh; randomized transform-following one-shot. | `PlayerAttackVoice` |
| [x] | Sword swing | `AnimationEventRelay.SwordWhoosh` raises `CharacterAttack.SwordWhooshRequested`; transform-following one-shot and shared hook for sword-trail activation. | `PlayerSwordSwing` |
| [ ] | Sword impact | `WeaponHitbox.Hit` is available, but no suitable sword-contact clip was identified. | TBD |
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
| [x] | Hit reaction | `Health.Damaged`; randomized electric one-shot at `DamageInfo.HitPoint`; skipped on lethal hits to avoid overlapping death audio. | `ChompHit` |
| [x] | Death | Explosion one-shot at the position of the existing death VFX; no separate short spark clip was suitable. | `ChompDeathExplosion` |

## Environment: Beach

| Status | Cue | Trigger and notes | Pack / BroAudio `SoundID` |
|---|---|---|---|
| [x] | Beach ambience | Main looping surf bed; use a seamless, appropriately long loop. | `BeachWaves` in `Assets/_Punk/Audio/Library.asset`; not wired to gameplay. |
| [x] | Wind | Optional low-level layer in the beach ambience, with gusts only if the scene supports them. | `BeachWind` in `Assets/_Punk/Audio/Library.asset`; not wired to gameplay. |
| [x] | Animals | Intermittent seabird calls (for example gulls); keep spatial placement and density subtle. | `BeachBirds` in `Assets/_Punk/Audio/Library.asset`; not wired to gameplay. |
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
| [x] | UI navigation | Focus/selection, confirm, back/cancel, and disabled/error feedback. | `UIConfirm` / `UIBack` in `Assets/_Punk/Audio/Library.asset`; not wired to gameplay. |
| [ ] | Pause | Pause and resume feedback; music/ambience should pause or duck consistently. | TBD |
| [ ] | Game start / end | Level start, victory, defeat, or results cues as applicable. | TBD |
| [ ] | Music | Menu and gameplay themes; consider a combat transition only if gameplay pacing needs it. | TBD |

## Production notes

- BroAudio is already included. Author production entries in the BroAudio Library Manager and assign `SoundID`s from gameplay components rather than hard-coding clip references.
- The project has an existing surface identification system and animation-timed footstep VFX. Keep footstep audio keyed to those same surface definitions so audio and VFX agree.
- The BroAudio demo folder includes example footsteps, beach ambience, wind, UI, and other sounds. Treat those as examples until a specific asset is chosen and cleared for use.
- When choosing sounds from purchased packs, record the pack name and source clip alongside the final `SoundID`.

## Initial production batch: configured entities

These five entities are configured in the existing BroAudio library. The UI click-in/click-out mapping remains provisional until auditioned.

| Status | Entity | BroAudio type / settings | Source clip |
|---|---|---|---|
| [x] | `BeachWaves` | `BroAudioType.Ambience`; loop enabled | `Assets/Environment Sounds/Ambient Loops/Waves Loop 1.wav` |
| [x] | `BeachBirds` | `BroAudioType.Ambience`; loop enabled | `Assets/Environment Sounds/Ambient Loops/Birds Loop 01.wav` |
| [x] | `BeachWind` | `BroAudioType.Ambience`; loop enabled | `Assets/Environment Sounds/Ambient Loops/Wind Loop 1.wav` |
| [x] | `UIConfirm` | `BroAudioType.UI`; one-shot, loop disabled | `Assets/CelerisLab/CompleteUISFX/basic_interactions_and_navigation/buttons/sci_fi_button/sci_fi_button_click_in_01.wav` |
| [x] | `UIBack` | `BroAudioType.UI`; one-shot, loop disabled | `Assets/CelerisLab/CompleteUISFX/basic_interactions_and_navigation/buttons/sci_fi_button/sci_fi_button_click_out_01.wav` |

These library entries are not yet assigned to gameplay `SoundID` fields or wired to triggers.

## First-pass gameplay batch

The following entities were authored in `Assets/_Punk/Audio/Library.asset`, assigned spatial settings under `Assets/_Punk/Audio/Spatial/`, and wired on `pfb_Player` or `pfb_Enemy_Robot_Chomp`. Each entity is an SFX one-shot with randomized clip selection.

| Entity | Source clips | Trigger / placement |
|---|---|---|
| `PlayerHit` | `Assets/Environment Sounds/Rock/Rock Impact 01.wav`–`Rock Impact 05.wav` | `Health.Damaged`; `DamageInfo.HitPoint` |
| `PlayerJump` | `Assets/Environment Sounds/Miscellaneous/Fire Whoosh 1-1.wav`–`Fire Whoosh 1-5.wav` | `CharacterMovement.Jumped`; follows player transform |
| `PlayerLand` | `Assets/Environment Sounds/Miscellaneous/Soil Impact 1-1.wav`–`Soil Impact 1-5.wav` | `CharacterMovement.Landed(fallHeight)` above the shared threshold; character position |
| `PlayerDodge` | `Assets/Sci-Fi Weapons-Bullet Hell Sound Effects Pack/AUDIO/Skill/SFX_SCIFI_SKILL_Laser_Electric_Whoosh_1.wav`–`_5.wav` | `CharacterDodge.Dodged`; follows player transform |
| `PlayerSwordSwing` | `Assets/Sci-Fi Weapons-Bullet Hell Sound Effects Pack/AUDIO/Skill/SFX_SCIFI_ENERGY_Skill_Whoosh_Electrified_1.wav`–`_5.wav` | `AnimationEventRelay.SwordWhoosh`; follows player transform |
| `PlayerAttackVoice` | `Assets/Voices - Essentials/Voice_Male/Voice_Male_Attack/Voice_Male_V2_Attack_Short_Mono_01.wav`–`_10.wav` | `AnimationEventRelay.AttackVoice`; follows player transform; `VoiceOver` |
| `ChompHit` | `Assets/Sci-Fi Weapons-Bullet Hell Sound Effects Pack/AUDIO/Shoot/Electric/SFX_SCIFI_WEAPON_Electric_Shoot_Medium_Gun_1.wav`–`_5.wav` | `Health.Damaged`; `DamageInfo.HitPoint`; lethal hits use death audio instead |
| `ChompDeathExplosion` | `Assets/Sci-Fi Weapons-Bullet Hell Sound Effects Pack/AUDIO/Shoot/Arcade/SFX_ARCADE_Retro_Explosion_Big_1.wav`–`_5.wav` | `EnemyDeath.DeathExplosionSpawned`; position of the existing explosion VFX |

The attack voice uses the imported male V2 short-attack set. `SwordWhoosh` is shared by the whoosh audio and a future sword-trail listener; the sword prefab currently has no trail renderer assigned. A dedicated Chomp spark and sword impact remain unassigned until suitable contact/spark clips are selected. All gameplay cues use direct `BroAudio.Play` calls; no `SoundSource` or `pfb_Audio_Player` is used.
