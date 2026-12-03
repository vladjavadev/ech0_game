<!-- PROTOTYPE - NOT FOR PRODUCTION -->
<!-- Question: Does "noise -> shadow fear -> creature" create a tense choice between sneaking and hunting? -->
<!-- Date: 2026-12-03 -->

# ECH0 — concept prototype

## Hypothesis

If the player walks a night street where shadows get frightened by running and shooting, creatures
are born from that fear, and Echo drops only from creatures, the player will feel a tense choice
between sneaking and hunting. **True if**, within 10 minutes, the player both deliberately sneaks past
at least one shadow **and** deliberately frightens at least one for Echo, and afterwards names a
moment that scared them. Only one of the two behaviours = not confirmed.

Riskiest assumption tested: the rule "noise → fear → creature" (`design/gdd/game-concept.md`, Pillars 1–2).

## How to run

1. Open this folder (`prototypes/ech0-concept`) in Unity Hub with editor 6000.3.29f1.
2. Open `Assets/Scenes/SampleScene` (any scene works: the district is built in code on Play).
3. Press Play, click in the Game view to capture the mouse.

Controls: WASD walk (quiet), Shift sprint (loud, limited by stamina), LMB Sphere (loud),
E take the metro stairs, 1-4 buy upgrades at the hearth in the hall, Esc free the mouse, F1 show the counters, R restart after
reaching the goal station.

Every event is written to the Console with the run time (`[ECH0 12.3s] ...`); opening the last
station prints the summary. All tuning values are in `Assets/_Prototype/Scripts/Tuning.cs`, the
district layout in `CityLayout.cs`.

## What is in it

- A non-linear night district, 120 x 120 m, built from primitives at runtime (`EchoBootstrap.cs`):
  a 4 x 4 grid of blocks with one open square, rubble across six street segments (no straight run
  across), parked cars as cover, street lamps, lit windows, fog. 12 shadows on the streets.
  (Iteration 2: the first build was one straight street that could simply be sprinted through.)
- Two metro stations (iteration 5, was three checkpoints). The goal «Кінцева» is in the far corner:
  reaching it ends the run. The base «Ливарна» has stairs down (E, iteration 6) into an underground
  hall (`MetroHall.cs`): the run starts there, you respawn there, health and stamina refill there, and
  Echo is spent on upgrades with keys 1-4 at the glowing Echo hearth (`Upgrades.cs`). Stairs at the
  hall's end lead back up (E). The hall is built far outside the district walls, so no creature can
  reach, hear or see you down there; chasers give up after 6 s. On the street the HUD shows the
  distance and side of both stations.
- Upgrades, 3 levels each, price 2 / 3 / 4 Echo, kept through deaths, reset by R:
  Health (+25), Stamina (+1.5 s sprint, faster breath), Sphere (+2 charges, recharge x0.8, weak-spot
  stagger +0.25 s), Quiet steps (step and sprint noise radius x0.75). Echo now has a use, which is
  meant to make hunting worth the risk.
- Stamina: ~6 s of sprint (was 4; iteration 8 raised it with creature speeds, for a faster pace); empty it and you are out of breath (slower than walking) until it
  recovers to 1.5 s.
- Frenzy: while the player sprints, every creature moves 1.45x faster (the Stalker, 5.2 m/s, then outruns you).
  Iteration 8: all creatures ~25% faster (Stalker 5.2, Lunger 4.2 / dash 15, Circler 4.4 / dart 9,
  Crawler 2.9, roamers wander at 1.9).
- Shadows wander; noise raises fear (near-black → violet → red), and so does simply being close
  (within 3.5 m, faster the closer, half as fast when standing still). Full fear spawns a creature.
- The creature kind is pseudo-random (`CauseMatchChance = 0`): drawn from a shuffled bag of 8 —
  3 Lungers, 2 Stalkers, 2 Circlers, 1 Crawler (copies = hardest kind's hits / own hits, so tougher is
  rarer). Every 8 births hold exactly that mix, and a new bag never opens with the kind just drawn. Setting it to 0.7 restores the original link,
  where what frightened the shadow usually picks the kind as listed below. All shatter and drop
  Echo (heals 10):
  - careless step → **Stalker** (Переслідувач): steady straight chase, 3 hits
  - sprint → **Lunger** (Стрибун): creeps in, trembles, dashes, then stands exposed, 2 hits
  - shot → **Circler** (Кружляч): orbits at 7 m (slowed after playtest), hovers and glows for 0.4 s,
    then darts in; 3 hits
  - too close → **Crawler** (Повзун): slow, low, 6 hits, hits hard
- Each creature has a glowing pale weak spot (Stalker: front of the head, its face toward you as it chases; Lunger: chest core, facing you while it
  winds up; Circler: its back; Crawler: hump on top). A hit there makes it stagger for 0.9 s: pushed back
  ~1.2 m, leaning away from the hit and swaying upright, never falling; it neither moves nor attacks
  meanwhile (still counts as one hit) and a КРИТ marker shows.
- Pathfinding (iteration 3: creatures got stuck on building corners): the district's NavMesh is baked
  at startup from its colliders (`NavMeshSurface`). A creature that sees the player moves by its own
  pattern; when a wall blocks the view it follows a NavMesh path around the corner, re-planned 4 times
  a second. The Lunger leaps and the Circler orbits only with the player in sight.
- Shadow groups (iteration 12, `ShadowGroup.cs`): 16 shadows in groups of 2-4 that drift through
  the streets together. Fear is contagious: when one panics, every other member of its group gets
  +0.45 fear 0.2-0.7 s later (alarms add up), so an already uneasy group can panic in a chain and
  release several creatures at once. A vanished member comes back to its group, never right in front
  of you; when the whole group is gone it reappears elsewhere.
- Echo vortex (iteration 13, `EchoPillar.cs`): two creatures shattered within 15 m of each other
  (and within 60 s; iteration 15, was every kill) raise a column of amber light between them into the sky with a whirl of sparks spinning up at its foot. Shadow groups within its pull
  radius walk to it along the streets (NavMesh) and gather in a ring 3-6 m around it. A kill within
  15 m of an existing column feeds it instead: wider, brighter, more sparks, and a pull radius of
  18 m + 8 m per kill after the first two (up to 70 m). It lasts 45 s after the last kill near it, then fades. Hunting
  at one spot therefore keeps bringing more shadows (more creatures, more Echo, more danger).
- Miniboss (iteration 14): the 7th kill feeding one Echo pillar calls out its guardian, the
  **Вартовий вихору**, from a huge rift (once per pillar). 4.6 m tall, 24 hits, 3.6 m/s, never gives
  up. Close to you it rears up glowing for 1 s (its chest core faces you: the moment for a crit,
  which staggers it half as long), then slams the street: a ring of fire sparks, 35 damage within
  6 m, and it stands still for 1.4 s. Its health bar shows under the clock. Broken, it drops 10 Echo
  and its pillar dies down.
- Twin births (iteration 11): a panicking shadow gives birth to two creatures, each from its own
  rift 1.8 m apart, with a 30% chance by day and 60% at night.
- Day and night (iteration 9, `DayNight.cs`): a clock at the top of the screen; 24 h pass in 10 real
  minutes, the run starts at 14:00. 19-21 dusk, 21-5 night, 5-7 dawn. By day: a pale, faded city,
  light fog, lamps off, 1 roamer. By night: the dark blue look, dense fog, lamps on, 10 roamers (iteration 10, was 4; a
  missing one returns in 3 s), every creature 15% faster, and each kill leaves 2 Echo (a bigger orb).
  At dawn extra roamers far from you dissolve. The bench in the metro hall sleeps through the night
  (E, from 19:00 until 07:00).
- Roamers (iteration 4, count now set by day and night): creatures already wander the streets from the start, not born from any
  shadow (`RoamerSpawner.cs`). They walk calmly along the NavMesh until they see you within 24 m (was 14),
  hear your noise (1.5x its radius), or you come within 6 m (was 3); then they hunt by their kind. Lose them and they wander on. A
  killed roamer is replaced after 30 s, at least 30 m from you.
- Effects (iteration 7, `Vfx.cs`): a creature born from a shadow tears a glowing red crack in the
  street, red fog seeps out of it, and the creature rises out of the crack. A weak-spot hit throws a
  white-gold flash, a spray of sparks back toward you and a burst of light, and freezes the world for
  0.06 s (hit-stop). An ordinary body hit throws a smaller spray of sparks in the creature's own glow
  colour, a few dark chips that fall, a small flash and light, and the body swells and shudders for
  0.15 s. Roamers appear with no rift (they were already there).
- Bloom: post-processing on the camera with a code-built volume holding only Bloom (the template's
  volume is removed), so lamps, windows, rifts, sparks and the Sphere glow. Values in `Tuning.cs`.
- Close quarters (iteration 24): creatures stop at arm's length (their radius + 0.6 m, still inside
  attack range) and step back if pressed closer; a shot at a creature within 1.6 m of the camera hits
  it at once (before, a creature right against you swallowed the hand and the arrow passed through).
- Sphere: 8 charges, 1 back every 2.5 s, arrows fly at 90 m/s and hit anything within
  0.3 m of their path (both changed because the Circler was too hard to hit).

- Yellow cracks (iteration 22, `YellowCrack.cs`): 4 yellow seams to the real world on the streets.
  Stand close and hold E: looking freezes and the crosshair becomes a ring you steer with the mouse
  inside a circular field; a light runs its own looping path there (faster as you progress). Keep the
  light inside the ring for 6 s in total, without moving, shooting or taking hits (iteration 23; the
  first version, aiming the crosshair at a tiny point on the seam, filled the strain almost at once).
  Strain (red bar) rises when the light leaves the ring (0.5/s after a 1 s grace; iteration 25), while moving, when hit
  or on loud noise nearby, and eases while the light is in the ring; at full strain the crack bursts with noise that frightens shadows within 18 m.
  Sealed: a line of the message appears (placeholder text), a word is written on the nearest wall,
  the nearest rubble pile vanishes (NavMesh re-baked) and a warm light stays where shadows gain fear
  half as fast. HUD shows `Розколи n/4`; F1 summary counts them.

Cut on purpose: Anxiety, the Rift with the hand, Observers, notes,
story, menus, audio, saving. (Upgrades were cut at first and added in iteration 5 on request.)

## Status

Concluded 2026-12-04. Verdict: **PIVOT**. Full report: [REPORT.md](REPORT.md).

## Findings

- Hypothesis **refuted**: the player hunted and saw no reason to sneak (1 shadow passed quietly vs.
  many frightened). Noise paid out Echo, upgrades and pillars and cost almost nothing.
- Hero nearly invulnerable; the loop flattened into "shadow → shot → Echo"; too little to explore
  (no jumping, no interiors).
- Worth keeping: Echo pillars that call the miniboss on the 7th kill (best moment), the yellow crack
  ring-and-light minigame, weak spots, shadow groups, day/night, metro base with upgrades.
- Pivot direction: silence must earn its own rewards (cracks, notes, interiors), noise must escalate
  into real danger (boss, crowds), and the world needs places to explore.
