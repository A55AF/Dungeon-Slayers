# Dungeon Slayers — Rooms & Game Flow Design

Owner: rooms part (one team member). Other teammates own the knight, camera,
monsters, boss, skills, loot and UI.

## Intent

Build the three dungeon rooms of a third-person 3D game and the code that runs
the game flow through them: enter room → monster waves → boss → room cleared →
next room unlocks → beat Room 3's boss to win. Dying restarts the room. The code
must be easy to explain and discuss line by line, so it favors direct method
calls over events or patterns that hide the flow.

Source docs: Assignment 1 (flowboard), Homeplay 2 (challenges/actions),
Homeplay 3 (resources, entities, mechanics).

## Goals

- 3 rooms in **one continuous scene**, joined by corridors with gates.
- Room state: `Locked / Active / Cleared`, monsters remaining, boss defeated.
- Monsters come in **waves set per room in the Inspector** (spawn order is not
  decided yet: 5 waves of 1 = flowboard version, 1 wave of 5 = Homeplay 3).
- **Decided 2026-12-17:** Rooms 1 and 2 have 5 monsters and no boss; Room 3 has
  only the final boss. (Differs from Homeplay 3, where every room has a boss.)
  Each room has a `hasBoss` checkbox; without a boss, the room clears when the
  last monster dies. With a boss, the boss appears when all monsters are dead.
- Placeholder enemies die in one hit for now (`dieInOneHit`).
- Last enemy (boss, or last monster in a boss-less room) dies → room Cleared → exit gate opens → next room becomes enterable.
- Entering the next room closes the door behind the knight, including the
  previous room's exit door.
- Corridors are safe zones (where gear upgrades will happen — UI is a teammate's).
- Knight dies → room restarts: enemies cleared and respawned, knight restored to
  the state saved on room entry (HP, gold, inventory, gear) and skills recharged.
- Each room carries a difficulty level 1–3 that spawned enemies can read.
- Rooms are testable now with placeholder capsules.

- **Decided 2026-12-17:** Rooms look like a real dungeon: generated stone-brick,
  flagstone and wood textures, ceilings, pillars, flickering wall torches, barrels,
  crates, rubble, banners, dark fog, and a throne with a carpet in the boss room.
  Doors are iron portcullises (see-through bars) in 4 m stone arches that rise into
  the wall to open. Built from Unity primitives by `Dungeon Slayers > Build Dungeon`.

- **Decided 2026-12-17:** The knight starts in a **Starter Room** (16 x 16 m, south of
  Room 1, joined by a corridor): safe, no enemies, no gate. Decorated as a camp (fire
  pit, benches, weapon rack, anvil, coin table). An empty `Upgrade Station (future)`
  marker by the anvil is where gear upgrades will go later.

## Non-goals

- Knight movement/combat, camera, enemy AI, skills, loot, gear, UI — teammates.
- Final art. Decoration is built from primitives; an art kit can replace it later.

## Anti-goals

- Code that needs a diagram to understand (event buses, ScriptableObject channels).
- Rooms that are too tight for a third-person camera or for dodging a boss.

## Approaches considered

1. Shared static events file — decoupled, but the flow is hidden behind
   subscriptions; harder to explain.
2. **Direct calls with a small DungeonManager + one RoomController per room
   (chosen)** — every step is readable: "monster dies → calls room.MonsterDied()".
3. ScriptableObject event assets — "proper" Unity but most setup and explanation.

Chosen 2 because the owner will present and discuss this code.

## Design

```
DungeonManager   (one in the scene)
  rooms[3], current room, knight reference
  RoomCleared(room)  -> next room unlocked, or Victory after room 3
  KnightDied()       -> current room restarts

RoomController   (one per room)
  roomNumber, waves (list of monster counts), monsterPrefab, bossPrefab,
  monster spawn points, boss spawn point,
  entryGate, exitGate, entry trigger
  StartRoom()    -> close entry gate, DungeonManager saves knight, spawn wave 1
  MonsterDied()  -> count down; next wave, or spawn boss
  BossDied()     -> state = Cleared, open exit gate, tell DungeonManager
  RestartRoom()  -> destroy enemies (DungeonManager restores knight first),
                    spawn wave 1 again

Gate             Open() / Close() (moves a wall up/down)
RoomEntryTrigger knight walks in -> room.StartRoom() (only when room is Unlocked)
```

### Contract with teammates (4 calls)

- Monster script: on death call `room.MonsterDied()`. The room assigns `room`
  when it spawns the monster (via `RoomEnemy` component).
- Boss script: on death call `room.BossDied()` (same `RoomEnemy` component).
- Knight script: on death call `DungeonManager.Instance.KnightDied()`.
- Knight implements `SaveState()` / `RestoreState()` (interface `IRoomResettable`),
  covering HP, gold, inventory, gear and skill recharge. Skills reset in
  `RestoreState()` and also when a new room starts (`OnRoomStarted()`).

`RoomEnemy` is a tiny component the room adds to every spawned enemy: it stores
the room and the difficulty and exposes `Die()`, so teammates call one method.

### Room states

`Locked` (gates closed, not enterable) → `Unlocked` (entry gate open, waiting for
knight) → `Active` (fighting, gates closed) → `Cleared` (exit gate open).
Homeplay 3 lists Locked/Active/Cleared; "Unlocked" is added so the room knows the
knight may walk in. Room 1 starts Unlocked.

### Layout

Each room ~24 × 24 m, walls 6 m tall, corridors 6 m wide × 10 m long, laid out
along +Z. Built by an editor menu `Dungeon Slayers > Build Dungeon` so
the scene can be regenerated and nobody edits scene YAML by hand.

## Builder's calls (marked as such)

- Placeholder knight: capsule + CharacterController, WASD, K = die (for testing).
- Placeholder monster/boss: colored capsules, click/press key to kill.
- Victory / game over are `Debug.Log` + a simple on-screen label until UI exists.
- Code targets Unity 2021.3 (the repo's version); avoids Unity-6-only APIs.
