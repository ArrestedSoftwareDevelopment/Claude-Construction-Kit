# DACK Overhead Asset Library

- **Status:** Active content and architecture catalog
- **Scope:** Top-down Combat, driving, aircraft, space, RPG/adventure, swarm,
  escort, tower offense/defense, ambient-toy, and document-native playsets
- **Principle:** Artwork supplies identity; Cards supply behavior. No imported
  picture is inherently a player, enemy, obstacle, pickup, or boss.

## 1. Why this library exists

Overhead is a view and control family rather than one game. The same captured
document can become a tank arena, airspace, asteroid field, city, dungeon,
wildlife habitat, courier route, office siege, or Kaiju playground. The library
therefore needs broad silhouettes and a small, reusable behavioral grammar—not
hundreds of narrowly scripted exceptions.

Every admitted asset should declare:

- view and canonical facing direction;
- pivot, visual bounds, collision bounds, selection bounds, and shadow anchor;
- ground, surface, air, orbital, underground, or UI-layer altitude;
- movement model and allowed terrain/region tags;
- one or more attachment points such as muzzle, turret, engine, cargo, rider,
  sensor, damage, or effect anchors;
- default scale relative to document text and optional 0.5x/1x/2x variants;
- animation clips, directional frames, palette variants, and damage states;
- safe role suggestions without locking the art to those roles.

## 2. Shared Overhead behavior vocabulary

| Component | Representative settings |
| --- | --- |
| Locomotion | stationary, grid-step, free-8-way, tank-steer, car-steer, hover, forward-flight, rotate/thrust/coast, orbit, burrow, teleport |
| Altitude | ground, bridge/deck, low air, high air, orbit, submerged, underground, UI/desktop overlay |
| Heading | fixed, 4-way, 8-way, continuous rotation, face velocity, face target, independent turret |
| Collision | solid, soft push, damage contact, trigger-only, phase, ricochet, crush, plow-through text |
| Perception | blind, proximity, cone, line of sight, radar radius, hearing/event, text/keyword aware |
| Intent | idle, patrol, route, wander, seek, flee, intercept, flank, defend point/area, escort, harvest, swarm, boss phase |
| Combat | contact, projectile, beam, arc, mine, ram, area pulse, spawn minions, environmental deformation |
| Durability | invulnerable, hit count, health meter, armor facing, shield, weak points, break-apart stages |
| Spawn | placed, timed, wave, flock/horde, carrier release, nest/factory, text/region/keyword emergence |
| Document verbs | recolor, underline, redact, erase, throw letters, rotate word, consume icon, mine glyph, deform paragraph |

## 3. Asset catalog

### 3.1 Terrain, boundaries, and structures

- Paperclip, binder-clip, ruler, pencil, cable, staple, correction-tape, and
  highlighted-line barriers.
- Concrete, sandbag, hedge, fence, wall, trench, barricade, checkpoint gate,
  roadblock, tank trap, bollard, jersey barrier, and energy shield variants.
- Roads, intersections, roundabouts, rails, runways, taxiways, launch pads,
  bridges, tunnels, ramps, rivers, lava, ice, mud, conveyor lanes, and minefields.
- Bunkers, pillboxes, towers, turrets, radar dishes, depots, hangars, garages,
  factories, nests, hives, portals, wormholes, castles, ruins, and office forts.
- Destructible and staged-damage variants: intact, cracked, burning, disabled,
  breached, rubble, and repairable.

### 3.2 Space and orbital objects

- Asteroids: pebble, medium rock, massive body, metallic, ice, crystal, hollow,
  mineable, explosive, letter-cluster, paragraph-fragment, and rotating rubble.
- Comets, debris, satellites, probes, cargo pods, escape capsules, stations,
  docking rings, beacons, defense platforms, solar panels, and derelicts.
- Planets, moons, suns, gravity wells, black holes, pulsars, nebula patches,
  radiation zones, wormholes, and orbit/path markers.
- Space hazards: mines, drifting wreckage, tractor fields, EMP clouds, shield
  bubbles, laser grids, meteor showers, and advancing document fragments.

### 3.3 Ground vehicles

- Tanks: scout, medium, heavy, siege, hover, flame, missile, mine-layer,
  recovery, amphibious, multi-turret, and boss fortress.
- Wheeled: jeep, armored car, buggy, motorcycle, delivery van, limousine,
  police car, fire engine, ambulance, bus, taxi, forklift, street sweeper, and
  office-chair racer.
- Tracked/walking: APC, bulldozer, excavator, drill, crane, harvester, tractor,
  snowcat, mech, walker, spider tank, and mobile artillery.
- Document-native variants: stapler crawler, correction tank, paper-shredder
  harvester, printer convoy, rolling tape dispenser, and cursor bulldozer.

### 3.4 Aircraft and atmospheric vehicles

- Fighters, interceptors, bombers, gunships, cargo planes, courier aircraft,
  biplanes, jets, helicopters, autogyros, balloons, blimps, gliders, drones,
  rockets, missiles, flying saucers, and paper airplanes.
- Flight support: runway lights, windsocks, helipads, carriers, refueling craft,
  rescue beacons, flak, searchlights, radar cones, clouds, thermals, turbulence,
  and altitude gates.
- Directional requirements: neutral heading plus optional bank-left/right,
  climb/dive, rotor/propeller, landing, damaged, and crash states.

### 3.5 Spacecraft

- Interceptors, fighters, bombers, gunships, freighters, miners, salvage tugs,
  carriers, shuttles, landers, probes, satellites, capital ships, and stations.
- Alien/organic ships, modular office fleets, ASCII/glyph craft, paper-folded
  ships, envelope couriers, cursor darts, bracket cruisers, and asterisk swarms.
- Modular pieces: hull, turret, cockpit, engine, wing, cargo, shield, hardpoint,
  docking port, damage decal, exhaust, muzzle flash, and detachable debris.

### 3.6 People, creatures, and RPG actors

- Workers, couriers, guards, soldiers, firefighters, medics, scientists,
  civilians, thieves, wizards, knights, rogues, robots, androids, and tiny mobs.
- Animals: cats, dogs, rodents, birds, fish, sharks, snakes, frogs, livestock,
  dinosaurs, and fantasy mounts.
- Insects/colonies: ants, bees, beetles, spiders, flies, worms, slimes, bacteria,
  nanobots, and office-supply swarms.
- RPG monsters: skeletons, ghosts, dragons, mimics, blobs, golems, demons,
  elementals, and letter/glyph creatures.
- Required common clips where applicable: idle, move, attack, hurt, death,
  interact, carry, cast, burrow/fly, and directional facings.

### 3.7 Kaiju, bosses, and enormous moving structures

- Reptilian, insectoid, avian, aquatic, plant, mechanical, typographic, office,
  and cosmic Kaiju.
- Giant stapler, printer, shredder, coffee spill, deadline clock, red pen,
  animated logo, corrupted dialog box, rogue cursor, and semicolon boss.
- Boss anatomy should support weak-point Cards, independently animated limbs or
  turrets, phase changes, destructible armor, minion spawns, telegraphed attacks,
  screen/document deformation, and scale-independent collision regions.
- A boss may be larger than a paragraph and should be allowed to push, rotate,
  redact, consume, or throw document regions without modifying the original.

### 3.8 Obstacles, hazards, and neutral actors

- Barrels, crates, cones, rocks, trees, desks, chairs, filing cabinets, lamps,
  hydrants, trash bins, signs, cables, puddles, spills, fans, and rotating doors.
- Fire, smoke, electricity, acid, ice, glue, tar, oil, water, wind, darkness,
  alarm zones, surveillance cones, crushers, lasers, and moving machinery.
- Civilians, traffic, wildlife, cargo, trains, elevators, ferries, moving
  platforms, escort targets, and objects that can be captured or defended.

### 3.9 Pickups, objectives, and interactables

- Coins, gems, keys, cards, documents, packages, stamps, clips, ink, fuel,
  ammunition, health, armor, shield, repair, time, multiplier, and OCR tokens.
- Flags/checkpoints: start, midpoint, finish, rally, defend, capture, delivery,
  extraction, respawn, enemy spawn, and hidden trigger variants.
- Keyword/objective tokens that preserve the recognized word while highlighting,
  transporting, mining, escorting, or protecting it.

### 3.10 Projectiles and effects

- Bullets, shells, rockets, bombs, torpedoes, lasers, plasma, fire, ice, ink,
  correction fluid, staples, paper clips, letters, words, punctuation, and beams.
- Impacts, explosions, shockwaves, ricochets, trails, smoke, sparks, debris,
  shield hits, healing, teleport, spawn, tractor, gravity, and status effects.
- Onomatopoeia variants—PEW, ZAP, BANG, BOOM, CRUNCH, SPLAT, REDACT—and
  shape/letter shrapnel should remain separate Effect Cards.

### 3.11 UI and authoring-only objects

- Paths, patrol nodes, splines, formations, altitude lanes, radar/perception
  radii, defend regions, spawn volumes, local gravity sources, checkpoints,
  triggers, text-region selectors, and camera/scroll boundaries.
- Editor visibility is independent of play visibility. Every invisible object
  needs a clear editor glyph, color, label, and Inspector summary.

## 4. Shelf organization

The Overhead shelf uses compact pulldowns rather than one enormous horizontal
strip:

1. **Actors:** Players, Ground Enemies, Air Enemies, Spacecraft, Creatures,
   Civilians, Bosses/Kaiju.
2. **Vehicles:** Ground, Air, Space, Water, Construction, Office-Native.
3. **World:** Terrain, Barriers, Structures, Roads/Routes, Space Objects,
   Hazards, Neutral Movers.
4. **Combat:** Projectiles, Weapons, Defense, Explosions, Status Effects.
5. **Goals:** Starts, Checkpoints, Capture, Defend, Escort, Delivery, Spawn.
6. **Logic:** AI rules, perception, movement, formations, paths, gravity,
   altitude, text/keyword interactions.

Cards remain card-shaped, searchable, tag-filtered, draggable, and cloneable.
Variants store deltas from a base Card; no base asset needs more than five
named creator variants, and one may be marked the preferred default.

## 5. First DACK-native starter library

The existing Document Fleet already supplies the **Caret Interceptor**,
**Correction Tank**, and **Courier Plane**. The next six fixtures deliberately
exercise different contracts:

| Asset | Primary role | Architecture exercised |
| --- | --- | --- |
| Margin Rock | asteroid/cover/resource | irregular collider, rotation, fragmentation, mining |
| Binder Barricade | barrier/checkpoint | scalable static collider, destructible stages, route blocking |
| Redaction Drone | air enemy/helper | hover, face target, sensor cone, beam/projectile anchor |
| Stapler Crawler | ground enemy/vehicle | tank steering, independent tool head, text-aware terrain |
| Cursor Mine | hazard/pickup | arming radius, trigger-only perception, area effect, allegiance |
| Deadline Kaiju | boss/neutral spectacle | multi-part hit regions, phases, minion spawn, document deformation |

These begin in quarantine. Admission requires verified alpha, actual-size
48/64/96 px previews, pivots/anchors/colliders, light/dark/busy-background
tests, license/provenance entries, and at least one deterministic Overhead smoke
level that uses the same components for player and AI control.

## 6. First logic slice after art intake

**Implementation status (2026-08-24): foundation landed.** Player keyboard
input and enemy AI now feed the same deterministic `OverheadIntent` and
`OverheadLocomotion` contracts. The Overhead Player panel exposes Free 8-Way,
Tank Drive, Hover, Forward Flight, and Thrust/Inertia. Enemy Card AI modes map
onto the same motion grammar; health, weapon, spawn, altitude, perception, and
document-interaction profiles are typed and reusable rather than tied to a
picture. Player and enemy projectiles work in two dimensions. Geometry-aware
ground routing, allegiance, formation editing, and complete Overhead HUD/scoring
remain subsequent slices.

Implement behavior independently from the pictures:

1. `OverheadMovementProfile`: free-8-way, tank-steer, hover, forward-flight,
   rotate/thrust/coast, stationary.
2. `AltitudeProfile`: ground, low-air, high-air/orbit, plus collision masks.
3. `OverheadPerceptionProfile`: proximity, cone, line of sight, radar, defend
   region, text/keyword interest.
4. `WeaponMount`: owner, muzzle/hardpoint, projectile Card, cooldown, range,
   spread, damage, allegiance, impact Effect Card.
5. `OverheadHealthProfile`: hit count/health, armor, shield, weak points,
   hurt/death actions, score/value.
6. `SpawnProfile`: count 1–10, interval 1–10 seconds, active cap 1–10,
   formation/flock, spawn area, assigned Card.
7. `DocumentInteractionProfile`: solid text, plow-through, mine, collect,
   recolor, redact, throw letters, deform region.

The acceptance fixture should prove that input and AI intentions feed the same
movement commands, ground actors respect discovered geometry, air actors cross
it at the correct altitude, projectiles honor allegiance/range, and switching
families preserves the cloned playfield without resetting it.
