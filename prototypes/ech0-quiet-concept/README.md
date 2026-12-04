<!-- PROTOTYPE - NOT FOR PRODUCTION -->
<!-- Question: Do quiet rewards (secret passages, hidden artifacts, invisibility) make the player choose silence to explore and noise only deliberately? -->
<!-- Date: 2026-12-04 -->

# ECH0 — prototype 2 (quiet rewards)

Follows prototype 1 (`../ech0-concept/`, verdict PIVOT, see its `REPORT.md` and `PIVOT-NOTE.md`).
This project started as a copy of prototype 1; everything listed there is still in it unchanged
(shadow groups, creatures with weak spots, the Sphere, roamers, day/night, metro base and upgrades,
Echo pillars and the boss, yellow cracks).

## Hypothesis

If the quiet way gives secret passages, hidden artifacts and invisibility, and noise calls a crowd onto
a vulnerable hero, the player chooses silence to explore and makes noise only deliberately.
**True if**, within 15 minutes, the player finds 3+ notes or interiors, sneaks past 3+ shadows
quietly, makes noise deliberately at least once, and names a scary moment afterwards.

Riskiest assumption tested first: quiet rewards by themselves pull the player into sneaking.

## How to run

1. Unity Hub → Add → this folder (`prototypes/ech0-quiet-concept`), editor 6000.3.29f1.
2. Open `Assets/Scenes/SampleScene`, press Play, click in the Game view.

Controls: WASD walk (quiet), **Space jump**, Shift sprint (loud), LMB Sphere (loud), **E** read notes /
take artifacts / use hatches / metro stairs, hold E at a yellow crack, **Q invisibility** (after the
artifact), 1-4 upgrades at the hearth, F1 the counters, Esc free the mouse.

On an Android phone (landscape) the controls are on screen: a thumb on the left half walks (joystick),
one on the right turns the camera; buttons Sphere, jump, sprint (toggle), E (left side, hold at a crack
and steer the ring with the right thumb), Q, F1, 1-4 at the hearth. The APK comes from the GitHub Actions
workflow "Android build" (`GameInput.cs`, `TouchControls.cs`).

Every event goes to the Console (`[ECH0 12.3s] ...`); F1 shows the hypothesis summary and its verdict line.

## What is new

- **Vulnerable hero**: 60 HP (was 100), every blow ×1.3.
- **Noise calls a crowd**: a shot or a sprint draws wandering roamers within 45 m to its spot; each
  shot may (50%) bring one more roamer from the city, up to 4 above the day/night count.
- **Jump** (Space, 1.5 m).
- **Four interiors** with a door to the street: «Квартира з картотекою» (-37, -19, near the start),
  «Пральня з люком» (-19, 9), «Склад над тунелем» (37, 19), «Кімната на маршруті дахів» (19, -37).
- **Roof route** (a secret passage creatures cannot climb): crate stairs on the street at x = -25,
  z ≈ -40, then five low roofs and two planks across the streets at x = 0 and x = 28, along z = -37.
- **Secret tunnel**: a cellar hatch in the laundry (west) and in the store (east) lead into one tunnel
  under the quarters; creatures cannot follow (it is off their NavMesh).
- **Six notes** (placeholder text): three key ones on open routes (the archive flat, the roof-route
  room, the plaza monument) and three quiet ones (on a roof, in the tunnel, in the store). The quiet
  ones hint that some things show only in silence.
- **Five hidden artifacts** (violet, "keys of the secret ending"): visible only when there was no
  sprint or shot within 30 m for 20 s; noise makes them fade, silence brings them back. Places: the
  archive flat (the invisibility artifact), the end of the roof route, the tunnel, the store, the east
  edge street.
- **Invisibility** (Q): a pool of seconds from hidden artifacts (the invisibility artifact 16 s, each
  other one 8 s more). Q switches it on and off; it drains only while on, shown as a violet bar at
  the bottom that blinks for the last 2 s. While on, creatures neither see nor hear you (hunting
  ones lose you and wander, the boss waits) and shadows feel neither your presence nor your steps,
  so you can walk right through them; a shot still scares them. Switching it on calms every shadow
  within 35 m, a panicking one included. Off in the metro.
- **Glass caches and no recharge** (added 2026-12-04): sphere charges no longer come back by
  themselves. Ten dark glass caches on the streets hold them. A short press of E smashes one: +2,
  louder than a shot. Holding E opens the "don't crack the glass" timing game: press E while the
  marker is in the lit zone, 3 hits opens it quietly for +4, 3 misses crack it and it shatters as a
  smash. Caches may fill the sphere up to 6 past its maximum. Metro stations and a respawn refill it
  to the maximum. Values: `Tuning.cs`, section "Glass caches".
- **Phone controls on an arc** (2026-12-04): the bottom-right corner is free for the look thumb;
  round buttons sit on an arc around it (sprint, Sphere, E, jump; Q outside), the two ends a little
  closer to the corner. E moves to its own "crack" place at a yellow crack (left by default) so the
  left thumb holds it while the right one steers the ring.
- **Settings menu** (2026-12-04): the "Меню" button on a phone, F2 on a computer; the game pauses
  while it is open. Camera sensitivity (touch or mouse), invert vertical, button darkness, and on a
  phone "Розставити кнопки": a layout editor where every button (and E's crack place) is dragged
  with a finger and resized with − / +, the joystick put on the left or the right; Готово,
  Скасувати, Стандартно. Saved in PlayerPrefs as shares of the screen.
- **Easier yellow crack, Stalker keeps its distance** (2026-12-04): hold 4 s (was 5), bigger ring,
  slower light, gentler strain and decay; the Stalker stops 1.45 m from you and strikes from 1.8 m.
- **Slower Stalker, shorter Lunger leap** (2026-12-04): Stalker speed 4.4 (was 5.2; when you
  sprint about 6.3, so running gets away), stops 2.0 m away, strikes from 2.3 m. Lunger leap about
  5.6 m (was 8.3), winds up from 6.5 m (was 9).
- **Charges from creatures** (2026-12-04): a shattered creature may leave sphere charges, a
  little less than the hits it takes (Lunger 1, Stalker 2, Circler 2, Crawler 4, boss 6 always).
  Pseudo-random: a shuffled deck of 5 kills with 3 drops (60%) and never more than 2 misses in a
  row. Three pale-gold motes beside the Echo; walk into them; they fade after 30 s.
- **Creature senses** (2026-12-04): a vision cone and hearing per kind (Stalker 110° / 24 m,
  Lunger 90° / 20 m, Circler 160° / 16 m, Crawler 60° / 12 m but hears best; sight 30% shorter at
  night). Awareness builds up instead of an instant alarm: fast in the middle of the cone and close,
  slow at the edge, far or when you stand still; within 2.5 m it feels you from behind. At 0.5 it
  goes to look (yellow ? over its head, filling), at 1 it hunts (red !). Noise through a wall is
  heard half as far and placed with an error. A hunter that has not seen or heard you for 4 s
  combs the last known spot for 12 s (orange ?), then wanders.
- **Creatures no longer stick on corners; slower ? phase** (2026-12-04): a moving creature that has
  covered less than 0.4 m in 1.5 s backs off from the wall at an angle for 0.6 s and re-plans its
  path (twice in a row: a new target). Sight awareness 0.4/s (was 0.8), close-up boost 3 (2.5),
  feeling from behind 1.5/s (2.5), so the ? phase leaves time to react. The controls hint wraps to
  the screen width.
- **Stress** (2026-12-04): shots, sprinting, blows taken and loud kills raise it; after 3 s of quiet
  it falls (faster when invisible or in the metro). Shadows gain fear up to 2.5 times faster with it,
  and a zone around the hero (a ring of dim red motes, 2 m to 10 m) alarms any shadow it touches. A
  red bar under the stamina bar shows it.
- **Silent takedown** (2026-12-04): E from behind (at least 110° off its facing, within 2.2 m) a
  creature that has not noticed you: it dies at once, no noise, no stress, double Echo.
- **Fight spiral eased** (2026-12-04): a shot or sprint calls only the 2 nearest roamers; extra
  roamers from the city 25% per shot (was 50%), at most 2 (was 4); no x1.3 damage multiplier; only
  one Lunger winds up or leaps at a time; after "!" a creature freezes 0.7 s before it charges.
- **Counters** (F1): notes, interiors, roof reached, tunnel trips, artifacts, invisibility uses,
  shots, sprint bursts, roamers called, shadows passed quietly, and a verdict line.

All values are in `Assets/_Prototype/Scripts/Tuning.cs` (section "Prototype 2"); the places are in
`QuietWorld.cs`.

Cut on purpose: the secret ending itself (only the key counter), Anxiety, Observers, the detective
and story (placeholder notes), audio, menus, saving, new creature kinds, upgrade balancing.

## Status

In progress: iterating after playtest 1 (decision: continue, reward stealth, break the fight spiral).

## Findings

### Playtest 1 — 2026-12-04, phone (build-13), one player, 10.5 min, reached «Кінцева»

F1 counters: notes 1/6, interiors 4/4, roof yes, tunnel 2, keys 3/5, invisibility 2 times; shots 46,
sprint bursts 47, roamers called 22; shadows passed quietly 8, frightened 4; creatures killed 9;
Echo 13 (12 spent: stamina 2, sphere 2, quiet 1); cracks sealed 4/4; deaths 4. The game's verdict
line said "the hypothesis holds".

Against the criteria: exploration (3+ notes or interiors) **met**, 3+ shadows passed quietly
**met**, deliberate noise **met only on paper**, a scary moment **named** (several Lungers at once).

Read as **half confirmed**:
- Quiet rewards do pull: every interior, the roof, the tunnel, 3 of 5 keys, 8 quiet passes.
- "Noise only deliberately" does not hold: about one shot or sprint every 7 s. Asked why, the player
  said the noise was **forced**, not chosen: after beating one creature a crowd is already on them,
  stamina is too short to get away, and blows hit too hard. "Noise calls a crowd" snowballs into
  fights the player cannot leave.
- Invisibility as an escape felt good ("an interesting idea: go invisible to run from creatures").
- The verdict line is too lenient: it checks whether there was noise, not how much.

Changes made in response (2026-12-04): a shot or sprint calls only the 2 nearest roamers, fewer
extra roamers (chance 25%, at most 2), no x1.3 damage multiplier, one Lunger leap at a time, a 0.7 s
freeze after "!", a silent takedown from behind (double Echo, no noise), and the stress mechanic
(chaos widens a zone that alarms shadows; silence calms it).
