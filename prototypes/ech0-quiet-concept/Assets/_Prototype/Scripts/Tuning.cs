// PROTOTYPE - NOT FOR PRODUCTION
// Question: Do quiet rewards (secret passages, hidden artifacts, invisibility) make the player choose silence to explore and noise only deliberately?
// Date: 2026-12-04

namespace Ech0Prototype
{
    /// <summary>Every tuning value of the prototype, in one place, so a change is one edit.</summary>
    public static class Tuning
    {
        // Player
        public const float WalkSpeed = 3f;
        public const float SprintSpeed = 6.5f;
        public const float MouseSensitivity = 0.08f;
        // Phone (on-screen controls)
        public const float TouchLookDegreesPerScreen = 160f; // a swipe the screen's height turns this far
        public const float TouchStickRadius = 110f;          // joystick reach, in 720p pixels
        public const float TouchStickDeadZone = 0.15f;
        public const float CrackRingTouchSpeed = 3f;         // ring travel (field radii) per screen-height swipe
        public const float TouchArcRadius = 480f;            // default layout: buttons on an arc this far from the free corner (720p pixels; movable in the layout editor)...
        public const float TouchArcButton = 120f;            // ...this big
        public const float TouchFireButton = 150f;           // the Sphere, bigger
        public const float TouchArcEndFactor = 0.85f;        // sprint and jump, at the arc's ends, sit this much closer to the corner
        public const float TouchQGap = 180f;                 // Q sits this far outside the arc
        public const float TouchButtonAlpha = 0.35f;         // default darkness of the buttons (settings menu)
        public const float TouchHudScaleBase = 680f;         // the HUD is drawn as if the screen were this tall
        public const float PlayerMaxHealth = 60f;         // prototype 2: a vulnerable hero (was 100)
        public const float CreatureDamageMultiplier = 1f;   // was 1.3: fights snowballed into deaths too fast
        public const float JumpHeight = 1.5f;             // clears the 1.2 m crate steps up to the roofs

        // Stamina: sprinting is a decision, not a mode
        public const float StaminaMax = 6f;               // seconds of sprint (was 4: more dynamic, iteration 8)
        public const float StaminaRegen = 1f;             // per second, after the delay (was 0.6)
        public const float StaminaRegenDelay = 0.6f;      // seconds after sprinting stops (was 0.8)
        public const float ExhaustedRecoverLevel = 1.5f;  // emptied stamina: no sprint until it is back to this
        public const float ExhaustedWalkSpeed = 2.2f;     // out of breath: slower than walking

        // District
        public const int ShadowCount = 16;                // was 12; now in groups
        // Shadow groups: they drift together, and one panicking member frightens the rest
        public const int ShadowGroupMin = 2;
        public const int ShadowGroupMax = 4;
        public const float ShadowGroupSpread = 2.5f;      // members stay within this of the group's anchor
        public const float ShadowGroupRoam = 10f;         // the anchor drifts to street points this far away
        public const float ShadowGroupDriftSpeed = 0.5f;
        public const float ShadowGroupPanicSpread = 0.45f; // fear each member gets when another panics (1 = panic)
        public const float StationRadius = 3.5f;          // standing this close to the goal entrance = arrived
        public const float StairsRadius = 2.5f;           // this close to the base stairs (street or hall) = E takes them
        public const float HearthRadius = 2.5f;           // this close to the Echo hearth in the hall = upgrade menu
        public const float Gravity = -20f;

        // Noise: a pulse every StepInterval while moving, one pulse per shot
        public const float StepInterval = 0.3f;
        public const float WalkNoiseRadius = 1.8f;
        public const float WalkNoiseStrength = 0.12f;
        public const float SprintNoiseRadius = 9f;
        public const float SprintNoiseStrength = 0.35f;
        public const float ShotNoiseRadius = 14f;
        public const float ShotNoiseStrength = 1.2f;

        // Shadows
        public const float ShadowWanderSpeed = 0.8f;
        public const float ShadowFearDecay = 0.15f;      // fear lost per second
        public const float ShadowAlertThreshold = 0.3f;  // fear above this: the shadow stops and watches
        public const float ShadowPanicTime = 0.7f;       // seconds of trembling before a creature is born
        public const float ShadowRespawnDelay = 25f;
        public const float EncounterEnterDistance = 4.5f; // player this close = an encounter starts
        public const float EncounterExitDistance = 9f;    // player this far again = encounter over

        // Shadows: presence. Being close frightens a shadow even without noise.
        public const float ShadowPresenceRadius = 3.5f;
        public const float ShadowPresenceFearRate = 0.45f; // fear per second at point-blank, fading to 0 at the radius
        public const float ShadowPresenceStillFactor = 0.5f; // standing still near it frightens it half as fast

        // Creatures — shared
        public const float CreatureAttackRange = 1.4f;
        public const float CreatureKeepGap = 0.6f;        // creatures stop this far beyond their own radius (still within attack range)
        public const float CreaturePushBackSpeed = 2f;    // and step back if pressed closer
        public const float PointBlankReach = 1.6f;        // a shot hits a creature this close at once...
        public const float PointBlankRadius = 0.35f;      // ...within this radius of the camera's ray
        public const float CreatureTurnSpeed = 10f;       // how fast a creature turns to face where it moves
        public const float CreatureFrenzyMultiplier = 1.45f; // (was 1.6, base speeds went up) while the player sprints, creatures hear it and speed up
        public const float CreatureRepathInterval = 0.25f;  // seconds between NavMesh path updates
        public const float CreatureCornerReach = 0.8f;      // a path corner this close counts as reached
        public const float StuckCheckInterval = 1.5f;       // every this many seconds a moving creature checks...
        public const float StuckMinMove = 0.4f;             // ...that it covered at least this much; if not, it is jammed...
        public const float StuckBackoffTime = 0.6f;         // ...and backs off from the wall at an angle this long, then re-plans

        // Weak spots: a glowing point on each creature. A hit there makes it stagger: it reels back a step
        // and leans away from the hit, then sways upright. It does not fall and does nothing meanwhile.
        public const float StunTime = 0.9f;
        public const float StaggerTilt = 25f;             // degrees it leans back at the moment of the hit
        public const float StaggerDistance = 1.2f;        // metres it is pushed back
        public const float StaggerPushTime = 0.2f;        // the push happens over the first part of the stagger
        public const float WeakSpotTolerance = 0.08f;     // extra hit radius around the visible spot

        // Effects
        public const float RiftHoldTime = 1f;             // the crack glows this long after the creature is out
        public const float RiftFadeTime = 1.5f;
        public const float RiftFogRate = 20f;             // red fog puffs per second, for about a second
        public const int RiftFogBurst = 15;               // puffs at the moment the street cracks
        public const int CritSparkCount = 40;
        public const int HitSparkCount = 16;              // an ordinary body hit: sparks in the creature's colour
        public const int HitFragmentCount = 6;            // dark chips knocked off the body
        public const float HitJoltTime = 0.15f;           // the body swells and shudders this long after a hit
        public const float HitJoltScale = 0.18f;          // how much it swells at the moment of the hit
        public const float HitStopTime = 0.06f;           // real seconds the world nearly freezes on a crit
        public const float HitStopScale = 0.05f;

        // Bloom: the glow around bright things
        public const float BloomThreshold = 0.75f;        // brightness above which a pixel starts to glow
        public const float BloomIntensity = 1.4f;         // how strong the glow is (0 = off)
        public const float BloomScatter = 0.7f;           // how far it spreads (0..1)

        // Stalker (Переслідувач): steady straight chase
        public const float StalkerSpeed = 4.4f;           // was 5.2; frenzied about 6.3 < sprint 6.5, so running gets away
        public const int StalkerHits = 3;
        public const float StalkerDamage = 20f;
        public const float StalkerKeepGap = 1.55f;        // stops 2.0 m away (was 1.45): its head juts forward, closer it fills the camera
        public const float StalkerAttackRange = 2.3f;     // must stay beyond radius + keep gap (2.0), or it could never strike

        // Lunger (Стрибун): creeps closer, winds up, dashes, then stands exposed
        public const float LungerApproachSpeed = 4.2f;    // was 3.2
        public const float LungerTriggerDistance = 6.5f;  // was 9: the shorter leap must still reach you
        public const float LungerWindupTime = 0.45f;
        public const float LungerDashSpeed = 14f;         // was 15; leap about 5.6 m (was 8.3)
        public const float LungerDashTime = 0.4f;         // was 0.55
        public const float LungerRecoverTime = 1.3f;
        public const int LungerHits = 2;
        public const float LungerDamage = 25f;

        // Circler (Кружляч): orbits the player, then darts in
        public const float CirclerSpeed = 4.4f;           // was 3.8 (and 5 before that: too hard to hit); orbit 0.63 rad/s
        public const float CirclerOrbitRadius = 7f;       // was 6
        public const float CirclerHoverTime = 0.4f;       // freezes and glows before each dart: the hit window
        public const float CirclerDartInterval = 3.5f;
        public const float CirclerDartTime = 1f;
        public const float CirclerDartSpeed = 9f;         // was 7.5
        public const int CirclerHits = 3;
        public const float CirclerDamage = 15f;

        // Crawler (Повзун): slow, low, tough, hits hard
        public const float CrawlerSpeed = 2.9f;           // was 2.2
        public const int CrawlerHits = 6;
        public const float CrawlerDamage = 35f;

        // Which creature each fear cause gives birth to: chance of its own kind, else a random other kind
        // 0 = fully random creatures (current, asked for after playtest); 0.7 = the cause usually decides the kind
        public const float CauseMatchChance = 0f;
        public const float CreatureAttackCooldown = 1f;
        public const float CreatureEmergeTime = 0.6f;
        // Twin births: a panicking shadow sometimes gives birth to two creatures
        public const float TwinBirthChanceDay = 0.3f;
        public const float TwinBirthChanceNight = 0.6f;
        public const float TwinBirthOffset = 1.8f;        // metres between the two rifts
        public const float CreatureGiveUpDistance = 30f;
        public const float CreatureGiveUpTime = 6f;

        // Roamers: a few creatures already wander the streets, not born from any shadow.
        // They walk calmly until they see you (or hear you), then hunt by their kind's pattern;
        // when they lose you they go back to wandering instead of dissolving.
        // How many roam: RoamersDay / RoamersNight in the Day and night block below.
        public const float RoamerNightArrivalDelay = 3f;  // at night a missing roamer comes back this fast (was 8)
        public const float RoamerWanderSpeed = 1.9f;      // was 1.4
        // Senses: a vision cone and hearing per kind, and awareness that builds up instead of an instant alarm.
        public const float StalkerFov = 110f, StalkerSight = 24f, StalkerHearing = 1.5f;  // hearing: x the noise's radius
        public const float LungerFov = 90f, LungerSight = 20f, LungerHearing = 1f;        // narrow, sharp in the middle
        public const float CirclerFov = 160f, CirclerSight = 16f, CirclerHearing = 1.5f;  // sees to the sides
        public const float CrawlerFov = 60f, CrawlerSight = 12f, CrawlerHearing = 2.5f;   // nearly blind, hears best
        public const float NightSightFactor = 0.7f;        // sight 30% shorter at night (hearing is not)
        public const float SenseInterval = 0.15f;          // seconds between looks
        public const float SightAwarenessRate = 0.4f;      // (was 0.8: the ? phase was too short to react) awareness per second seen in the middle of the cone at the far end...
        public const float SightNearBoost = 3f;            // ...this much faster right in front of it...
        public const float SightEdgeFactor = 0.35f;        // ...this much slower at the cone's edge...
        public const float SightStillFactor = 0.5f;        // ...and half as fast while you stand still
        public const float CreatureFeelDistance = 2.5f;    // this close it feels you even from behind...
        public const float FeelAwarenessRate = 1.5f;       // ...this fast (was 2.5: about 0.7 s to step away)
        public const float AwarenessDecay = 0.12f;         // per second when it perceives nothing
        public const float SuspicionLevel = 0.5f;          // awareness at which it goes to look (?); 1 = it hunts (!)
        public const float HearingAwarenessGain = 0.9f;    // awareness per unit of heard noise strength
        public const float WallMuffle = 0.5f;              // a wall between halves how far it hears
        public const float NoiseErrorMax = 4f;             // a noise heard at the edge of its hearing is placed this far off
        public const float HuntMemory = 4f;                // hunting, out of sight and unheard this long: it lost you...
        public const float SearchTime = 12f;               // ...and combs the last known spot this long
        public const float SearchRadius = 8f;
        public const float SearchSpeedFactor = 0.8f;       // searching or going to look: a little slower than wandering
        public const float AlertMarkRange = 45f;           // ? and ! show over creatures this close
        public const float LookAroundSpeed = 70f;
        public const float SpottedFreeze = 0.7f;           // after ! it stands and shudders this long before it charges: time to react

        // Silent takedown: E from behind a creature that has not noticed you
        public const float TakedownRange = 2.2f;
        public const float TakedownBehindAngle = 110f;     // you must be at least this many degrees off its facing (behind it)
        public const int TakedownEchoMultiplier = 2;       // a silent kill gives double Echo

        // Stress (PlayerStress): chaos raises it, silence lets it fall
        public const float StressPerShot = 0.1f;
        public const float StressPerSprintStep = 0.02f;   // each sprint footstep pulse
        public const float StressPerHit = 0.15f;          // each blow taken
        public const float StressPerKill = 0.05f;         // a loud kill (a takedown adds none)
        public const float StressCalmDelay = 3f;          // seconds of quiet before it starts to fall...
        public const float StressDecay = 0.04f;           // ...this much per second (full to none in 25 s)
        public const float StressDecayInvisible = 0.12f;  // invisible: calms three times faster
        public const float StressDecayMetro = 0.3f;
        public const float StressFearBonus = 1.5f;        // shadows gain fear up to 2.5 times faster at full stress
        public const float StressZoneMinLevel = 0.2f;     // the zone appears above this stress...
        public const float StressZoneMinRadius = 2f;      // ...this wide...
        public const float StressZoneMaxRadius = 10f;     // ...and grows to this at full stress
        public const float StressZoneFearRate = 0.6f;     // fear per second a shadow inside the zone gains
        public const int StressRingMotes = 28;          // degrees per second it turns, looking around where it went to look
        public const float RoamerRespawnDelay = 30f;      // seconds before a killed roamer is replaced
        public const float RoamerMinSpawnDistance = 30f;  // never appears closer than this to the player

        // Day and night. A full 24 h takes DayLengthSeconds of real time (600 s: one game hour = 25 s).
        public const float DayLengthSeconds = 600f;
        public const float StartHour = 14f;               // a calm afternoon first; night comes ~3 min in
        public const float DuskStartHour = 19f;           // 19-21 dusk, 21-5 night, 5-7 dawn, 7-19 day
        public const float NightStartHour = 21f;
        public const float NightEndHour = 5f;
        public const float DawnEndHour = 7f;
        public const float WakeHour = 7f;                 // sleeping on the hall bench skips to this hour
        public const float SunIntensity = 1.1f;
        public const float MoonIntensity = 0.15f;
        public const float DayFogDensity = 0.02f;
        public const float NightFogDensity = 0.045f;
        // What night changes: more roamers, faster creatures, more Echo per kill
        public const int RoamersDay = 1;
        public const int RoamersNight = 10;              // was 4: the night belongs to the nightmares
        public const float NightCreatureSpeedBonus = 0.15f; // +15% speed at full night
        public const int EchoPerKillDay = 1;
        public const int EchoPerKillNight = 2;
        public const float BenchRadius = 2f;              // this close to the hall bench = E sleeps until morning

        // Echo pillar: each kill raises (or feeds) a column of light that draws shadows to it
        public const float PillarLifetime = 45f;          // seconds after the last kill near it
        public const float PillarFadeTime = 5f;           // fades out (and stops pulling) at the end
        public const float PillarMergeRadius = 15f;       // a kill this close feeds the existing column
        public const int PillarSeedKills = 2;             // kills this close together raise a column
        public const float PillarSeedWindow = 60f;        // ...within this many seconds of each other
        public const float PillarAttractBase = 18f;       // pull radius with one kill
        public const float PillarAttractPerKill = 8f;     // + per further kill
        public const float PillarAttractMax = 70f;
        public const float PillarRadiusBase = 0.35f;      // beam radius with one kill
        public const float PillarRadiusPerKill = 0.2f;
        public const float PillarRadiusMax = 1.6f;
        public const float PillarGatherMin = 3f;          // shadows gather in a ring this far from it
        public const float PillarGatherMax = 6f;
        public const float PillarSwirlRate = 25f;         // vortex sparks per second, per kill (up to 6)
        public const float PillarSwirlSpin = 2.5f;        // radians per second
        public const float PillarSwirlRise = 2f;          // metres per second
        public const float ShadowAttractSpeed = 1.3f;
        public const int PillarBossKills = 7;             // kills feeding one column that call out its guardian

        // Miniboss: Вартовий вихору (the vortex guardian)
        public const int BossHits = 24;
        public const float BossDamage = 30f;              // a blow when it reaches you
        public const float BossSpeed = 3.6f;
        public const float BossEmergeTime = 2.2f;         // rises slowly out of a huge rift
        public const float BossRiftScale = 2.6f;
        public const float BossSlamTrigger = 6f;          // it rears up to slam when you are this close
        public const float BossSlamInterval = 5f;
        public const float BossSlamWindup = 1f;           // rearing and glowing: the moment to hit its core
        public const float BossSlamRadius = 6f;
        public const float BossSlamDamage = 35f;
        public const float BossRecoverTime = 1.4f;        // stands still after a slam
        public const float BossStunFactor = 0.5f;         // a crit staggers it half as long
        public const int BossEcho = 10;     // a drawn group's anchor moves this fast

        // Yellow cracks: seams to the real world, held shut in silence (E)
        public const int CrackCount = 4;
        public const float CrackMinSpacing = 30f;
        public const float CrackBottom = 0.4f;            // the seam hangs from this height...
        public const float CrackHeight = 2.4f;            // ...this tall
        public const float CrackUseRadius = 2.8f;         // stand this close and hold E
        public const float CrackHoldTime = 4f;            // seconds on the light to seal it (was 5: a little easier)
        public const float CrackRingRadius = 0.26f;       // (was 0.22) the ring's size, in the HUD field (field radius = 1)
        public const float CrackRingMouseSpeed = 0.004f;  // field units per pixel of mouse movement
        public const float CrackDotSpeed = 0.6f;          // (was 0.7) how fast the light runs its path
        public const float CrackFieldPixels = 170f;       // the HUD field's radius on screen
        public const float CrackGraceTime = 1.5f;         // no strain from losing the light at the start
        public const float CrackOnTargetRelief = 0.1f;    // strain eased per second while the light is in the ring
        public const float CrackSpeedUp = 1.2f;           // the light wanders this much faster near the end
        public const float CrackProgressDecay = 0.09f;    // (was 0.12) progress lost per second off the light or letting go
        public const float CrackOffTargetStrain = 0.28f;  // (was 0.35) strain per second off the light
        public const float CrackMoveStrain = 1.4f;        // strain per second while moving
        public const float CrackDamageStrain = 0.5f;      // strain per hit taken
        public const float CrackNoiseStrain = 0.4f;       // strain per unit of loud noise strength nearby
        public const float CrackNoiseRadius = 12f;
        public const float CrackStrainDecay = 0.1f;       // strain lost per second when not holding
        public const float CrackBurstNoiseRadius = 18f;   // a failed hold crashes: shadows this close are frightened
        public const float CrackBurstNoiseStrength = 1.5f;
        public const float CrackRetryDelay = 2f;
        public const float CrackCalmRadius = 10f;         // the light a sealed crack leaves calms shadows this close
        public const float CrackCalmFearFactor = 0.5f;    // ...they gain fear half as fast

        // Sphere of Dispersion
        public const int SphereMaxCharges = 8;
        public const float SphereFireCooldown = 0.25f;
        public const float ProjectileSpeed = 90f;         // was 45: too slow to hit the Circler
        public const float ProjectileLifetime = 2f;
        public const float ProjectileHitRadius = 0.3f;    // arrows hit anything within this distance of their path

        // Upgrades, bought with Echo at the base station (keys 1-4). Price: base + level * step (2, 3, 4).
        public const int UpgradeMaxLevel = 3;
        public const int UpgradeBaseCost = 2;
        public const int UpgradeCostStep = 1;
        public const float UpgradeHealthPerLevel = 25f;
        public const float UpgradeStaminaPerLevel = 1.5f;     // seconds of sprint
        public const float UpgradeStaminaRegenPerLevel = 0.2f;
        public const int UpgradeChargesPerLevel = 2;
        public const float UpgradeStunPerLevel = 0.25f;       // longer weak-spot stagger
        public const float UpgradeQuietFactor = 0.75f;        // step and sprint noise radius x0.75 per level

        // Echo
        public const float EchoPickupRadius = 1.6f;
        public const float EchoHeal = 10f;

        // Prototype 2: noise calls a crowd
        public const float CrowdCallRadius = 45f;         // a shot or a sprint pulls wandering roamers this far to its spot
        public const float CrowdSpawnChance = 0.25f;      // (was 0.5) each shot may also bring one more roamer from the city
        public const int CrowdExtraMax = 2;               // (was 4) at most this many roamers above the day/night count
        public const int CrowdCallCount = 2;              // a shot or a sprint pulls only this many nearest wandering roamers (was all within the radius)
        public const float CrowdLinger = 40f;             // seconds the extra roamers stay before dawn-style dismissal

        // Prototype 2: quiet rewards
        public const float UseRadius = 2f;                // notes, artifacts, hatches: E within this
        public const float ArtifactQuietRadius = 30f;     // a loud noise (sprint, shot) this close hides a hidden artifact...
        public const float ArtifactQuietTime = 20f;       // ...for this long; silence brings it back
        public const float ArtifactFadeSpeed = 1.5f;
        // Invisibility (Q): a pool of seconds from hidden artifacts. Q switches it on and off; it drains only while on.
        // Creatures neither see nor hear you; shadows feel neither your presence nor your steps (a shot still scares them).
        public const float InvisibilityFirstSeconds = 16f;    // the invisibility artifact gives this many seconds...
        public const float InvisibilitySecondsPerArtifact = 8f; // ...every other hidden artifact this many more
        public const float InvisibilityCalmRadius = 35f;      // switching it on calms every shadow this close (fear and panic gone)
        public const float InvisibilityBarSeconds = 16f;      // the HUD bar is full at this many seconds
        public const float InvisibilityWarnTime = 2f;         // the bar blinks for the last seconds
        public const float RoomHeight = 3.2f;             // interiors: one storey with a door to the street
        public const float RouteRoofHeight = 6f;          // the buildings of the roof route
        public const float CrateStep = 1.2f;              // crate stairs up to the roof route

        // Sphere charges left by creatures (AmmoDrop): a little less than the hits each kind takes
        public const int LungerAmmo = 1;                  // 2 hits
        public const int StalkerAmmo = 2;                 // 3 hits
        public const int CirclerAmmo = 2;                 // 3 hits
        public const int CrawlerAmmo = 4;                 // 6 hits
        public const int BossAmmo = 6;                    // always dropped
        public const int AmmoDropDeckSize = 5;            // pseudo-random: a shuffled deck of this many kills...
        public const int AmmoDropDeckHits = 3;            // ...of which this many drop (60%)...
        public const int AmmoDropMaxMisses = 2;           // ...and never more than this many misses in a row
        public const float AmmoDropLifetime = 30f;        // seconds before the charges fade (they blink for the last 5)
        public const float AmmoPickupRadius = 1.6f;

        // Glass caches: the only sphere charges on the streets (charges no longer recharge by themselves)
        public const int CacheCount = 10;
        public const float CacheStartClearance = 15f;     // no cache this close to the start
        public const float CacheMinSpacing = 18f;
        public const int CacheSmashCharges = 2;           // a short press of E: smash it, loud
        public const int CacheQuietCharges = 4;           // the timing game won: opened quietly
        public const int CacheBonusMax = 6;               // caches may fill the sphere this far past its maximum
        public const float CacheHoldToOpen = 0.35f;       // hold E this long to start the timing game instead of smashing
        public const int CacheHitsNeeded = 3;
        public const int CacheCracksToBreak = 3;          // misses before the glass gives way (as a smash)
        public const float CacheZoneWidth = 0.22f;        // first zone, as a share of the bar...
        public const float CacheZoneShrink = 0.05f;       // ...narrower by this after each hit
        public const float CacheMarkerSpeed = 0.9f;       // bar lengths per second...
        public const float CacheMarkerSpeedup = 0.3f;     // ...+30% after each hit
        public const float CacheSmashNoiseRadius = 16f;   // louder than a shot
        public const float CacheSmashNoiseStrength = 1.3f;
        public const int CacheShardCount = 10;
    }
}
