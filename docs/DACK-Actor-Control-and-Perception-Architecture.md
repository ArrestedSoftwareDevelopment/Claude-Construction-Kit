# DACK Actor Control and Perception Architecture

> Status: **Planned architecture; first RAD behavior exists in the platformer and enemies**  
> Scope: player/enemy control parity, reusable movement, gameplay vocabulary, visibility, stealth, field of view, and document-native affordances

## Core rule

Input must never be the movement system. A keyboard, an AI rule, a recorded demo, a spawn script, or a future network controller should all emit the same small **Intent** vocabulary. The selected character's **Motor** resolves that intent against the current environment. Presentation reacts to the result.

```text
Keyboard / Mouse ----\
AI Rules -------------+--> Intent --> Motor --> Physics Result --> Animation / Sound / Effects
Replay / Script ------/
                              ^
                              |
                    Perception + Environment Map
```

This is the practical meaning of “keep input separate from movement so the same rules can drive enemies.” It is also the boundary that lets a Player Card become an Enemy Card without rewriting locomotion.

## Actor Card composition

An actor is a composed Card, not a monolithic character class:

```text
Actor Card
  Sprite / Animation Card
  Controller Card          keyboard, chase, patrol, defend, escort, flock, script
  Movement Motor Card      platform, climb, fly, thrust, roll, swim, grid-step
  Capability Cards         jump, shoot, punch, dig, climb, carry, interact
  Perception Card          radius, field of view, memory, hearing, invisibility rules
  Weapon / Projectile Card
  Damage Model Card
  Sound / Effect Cards
```

The Inspector may override an individual placed actor without round-tripping through Sprite Studio. Forking creates a new project definition; changing a placed override does not silently alter every actor that shares the source Card.

## State machines: composed, concurrent, and card-driven

The useful lesson from Shaggy Dev's advanced Godot state-machine treatment is
not a particular node layout. It is the separation of dependencies, decisions,
and state-dependent execution. DACK should inject an actor body, animation
adapter, Intent provider, Motor, capabilities, perception, and runtime data into
small state graphs rather than letting a state discover hardcoded scene paths or
poll Godot input directly. This preserves the same state logic for a keyboard
player, patrol enemy, Desk Cat, replay, or scripted demonstration.

DACK should also avoid one enormous state enumeration. Actors often do several
largely independent things at once, so the runtime uses a few coordinated lanes:

```text
Locomotion:  Idle / Move / Jump / Fall / Climb / Slide / Fly / Disabled
Action:      Ready / Fire / Melee / Dig / Interact / Cooldown
Condition:   Normal / Hurt / Invulnerable / Stunned / Dying / Dead
Ambient:     Observe / Wander / Watch / Chase / Pounce / Nap
```

These are concurrent state machines, not every possible Cartesian combination.
`Run + Shoot` therefore means Locomotion is `Move` while Action is `Fire`; it
does not require a bespoke `RunShoot` behavior class. An authored Run-Shoot
animation can still be selected by the presentation resolver when that
combination exists. Cross-lane restrictions use explicit capability/condition
queries: a heavy attack may prohibit jumping, death disables Action, and a
ladder can constrain horizontal locomotion without erasing the actor's aim.

Common lifecycle and transition behavior may be hierarchical—grounded movement
can share acceleration/support logic, while Dash or Conveyor Ride overrides
only the necessary policy. Keep that inheritance shallow. Reusable differences
such as player versus AI decision-making remain injected Controller Cards, not
subclasses of every movement state.

Persistent facts such as health, stamina, cooldown deadlines, remembered target,
facing, and inventory belong to the actor's typed runtime data/components, not
to whichever state happens to be active. State transitions may emit structured
events carrying a reason and payload; they must not use an unbounded mystery
dictionary as the saved level format.

This maps naturally to the Card interface:

- dragging a Controller Card replaces the Intent provider;
- dragging a Motor Card replaces the physical interpretation of those intents;
- Capability Cards add legal transitions/actions;
- Behavior Cards configure a graph and its thresholds rather than adding ad-hoc
  per-frame branches;
- Animation/Effect/Sound Cards resolve the visible response to active-state
  combinations;
- placed-instance Inspector edits update the composed runtime immediately, while
  Save promotes the tested composition into a reusable Actor Card.

Reference: [Advanced state machine techniques in Godot 4](https://shaggydev.com/2023/11/28/godot-4-advanced-state-machines/).

## Intent vocabulary

The first stable intents are `move`, `aim`, `jump`, `climb`, `crawl`, `dig`, `fire`, `melee`, `interact`, `guard`, and `use`. An intent carries direction, strength, target point/entity when applicable, and a timestamp or fixed-tick identity. It does not move anything itself.

AI differences therefore remain legible:

- patrol chooses alternating move intents;
- chase chooses a move intent toward the last known player position;
- defend rejects destinations outside an assigned region;
- a flying controller emits the same direction intent into a flight motor;
- a player and enemy can share the same platform motor while using different controllers;
- a replay or attract-mode controller can feed a recorded intent stream into any compatible actor.

## Input profiles and rebinding

Keyboard commands are mappings into Intent and application Commands, never
hardcoded properties of a character or playset. DACK needs a first-class Input
Profiles page with searchable actions, a `Press a key…` capture control, primary
and alternate bindings, conflict warnings, clear/reset controls, and presets.
The office-casual default remains keyboard/mouse; controller bindings are not a
v1 priority.

Bindings fall into separate scopes:

| Scope | Examples | Persistence |
| --- | --- | --- |
| Safety | Boss, leave Live Overlay, release input | User/machine profile; always globally reachable |
| Application | Cockpit, Build/Play, Freeze, Reset, Help | User profile |
| Gameplay Intent | Move, Jump, Climb, Fire, Melee, Dig, Interact | User profile, optionally selected per player |
| Toolkit | Flippers, plunger, paddle action, tower placement | User profile plus toolkit defaults |
| Creator shortcuts | Select, duplicate, rotate, nudge, Inspector | User/editor profile |

The shipped level stores action names and suggested defaults, not the player's
actual personal keys. A creator may declare that a preset requires actions such
as `Fire` or `Left Flipper`, but loading it must not silently overwrite the
player's profile. Input profiles live in user settings and can be exported or
imported explicitly.

Safety bindings are a special protected class. Reassigning Boss or Live Overlay
Return requires conflict validation and an immediate “test this key” step before
the old binding is released. DACK must retain a visible menu/tray recovery route
and reject a profile that leaves an active overlay without a working escape.

For ordinary gameplay, conflicts may be intentional when contexts are mutually
exclusive—for example Space can be Platformer Jump and Pinball Plunger—but the
UI must show both assignments and identify when their contexts overlap. Text
entry suppresses gameplay and creator shortcuts while leaving Safety active.
The capture dialog must distinguish logical/localized keys from physical key
positions so WASD-style profiles behave predictably across keyboard layouts.

## Motor contract

Each Motor owns acceleration, top speed, gravity, inertia, braking, slopes, support tests, gaps, elevators, conveyors, collision recovery, and the conditions under which an intent succeeds. It queries the shared Snapshot Environment Map rather than sampling source pixels independently.

Near-term motors:

| Motor | Required behavior |
| --- | --- |
| Platform | text floors, gaps, ladders, elevators, conveyors, slides, ramps, fall/death thresholds |
| Ground patrol | platform motor subset plus edge reversal and assigned patrol/defend bounds |
| Flying | free movement, optional inertia/gravity, altitude/region constraints |
| Overhead | heading or free aim, grid/free steering, friction/inertia, localized gravity |
| Rolling | gravity-driven barrels/balls, slope response, collision bounce or break |
| Grid step | rectangular/hex movement for Rogue, maze, Snake, tactics, and Tower Defense |

Actor visuals must use a separately stored **foot baseline / motion origin**. Transparent padding, frame trimming, facing, and animation changes may not teleport or rescale the physics body. This is the fix direction for the Knight jump-return and other sprite-offset defects.

## Capability grammar

Capabilities use a common chain:

```text
Intent -> Requirements -> Motion / Action -> Animation -> Sound -> Effects -> Cooldown
```

Examples: Jump requires support; Climb requires an allowed climb surface; Fire requires a projectile/weapon and cooldown; Dig requires destructible terrain; Punch can substitute sword/melee animations in RPG families. Missing animation clips may be explicitly null rather than forcing an unrelated fallback.

## Gameplay Map

The Gameplay Map is the shared vocabulary between a level and a character. It records what the environment affords, not which key invokes it.

Document-native affordance tags include:

- `WORD`, `LETTER`, `PARAGRAPH`, `LINE`, `WHITESPACE`, `GUTTER`;
- `WINDOW`, `PANEL`, `ICON`, `PILL`, `BUTTON`, `SCROLLBAR`;
- `SOLID`, `CLIMBABLE`, `DESTRUCTIBLE`, `PIERCEABLE`, `HAZARD`, `GOAL`;
- `PATH`, `SPAWN`, `CHECKPOINT`, `DEFEND`, `LIGHT`, `OCCLUDER`.

The creator may override or author regions. A paragraph can become a movable/rotatable Card with inherited behavior. Manual authorship outranks automatic interpretation, while the immutable Snapshot remains unchanged.

## Perception service

Perception is separate from AI. It answers what an actor can currently know; the Controller decides what to do with that knowledge.

```text
Visibility query
  origin cell / point
  radius and cone
  opaque-cell / geometry query
  actor visibility modifiers
  -> visible cells, visible actors, remembered cells
```

The Environment Map supplies occluders from text blocks, creator walls, icons/UI geometry, doors, rotated paragraphs, and optional square/hex grids. A Perception Card owns range, cone, memory time, hearing, reveal/fade behavior, and rules for invisible or sneaky actors.

The initial grid implementation should use shadowcasting. Recompute only when the observer changes cell, relevant geometry changes, or a perception parameter changes. Continuous platformer visibility can later use ray/shape queries behind the same service interface. The referenced Godot example offers both raycasting and shadowcasting, is MIT-licensed, and includes a Godot 4 compatibility path; it is a design/reference input, not a dependency to paste directly into actor code: <https://github.com/aikoncwd/Godot-FOV-algorithms-roguelike>.

This service enables more than roguelikes: enemy radar, stealth/invisibility, line of fire, Tower Defense targeting, flashlight/dark-mode document dungeons, room reveal, memory fog, illuminated words, and target prioritization.

## Performance and determinism

- Controllers and Motors advance on the fixed simulation clock.
- Perception is event-invalidated and spatially bounded; it does not scan the full Snapshot every frame.
- Actors consume the committed Environment Map; they do not rerun OCR or rediscover text.
- Animation, sound, particles, and shadows are presentation and may degrade under load without changing simulation results.
- The same intent stream, level revision, and fixed-tick inputs should produce the same gameplay result.

## Implementation order

1. Extract player key handling into `PlayerController -> ActorIntent`.
2. Move current platform movement/support/climb rules into a reusable `PlatformMotor`.
3. Route one ground enemy through that same Motor to prove parity.
4. Introduce independent Locomotion, Action, and Condition state lanes; prove
   `Move + Fire` without a combined behavior class.
5. Store foot baseline/motion origin independently of sprite-frame bounds.
6. Add `PerceptionService` over the Environment Map with rectangular-grid shadowcasting.
7. Replace ad-hoc enemy radar checks with Perception Cards.
8. Add the Ambient lane for Desk Cat Observe/Watch/Chase/Pounce/Nap behavior.
9. Add flight, overhead, rolling, and grid-step Motors as game families require them.

The proof is not a class diagram. The proof is one level where player and enemy share the same terrain rules, an AI can climb or ride an elevator when its Capability Card allows it, invisible actors obey perception rules, and changing Controllers does not change physics.
