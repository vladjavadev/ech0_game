// PROTOTYPE - NOT FOR PRODUCTION
// Question: Do quiet rewards (secret passages, hidden artifacts, invisibility) make the player choose silence to explore and noise only deliberately?
// Date: 2026-12-04

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Ech0Prototype
{
    /// <summary>The four nightmares a shadow's fear can become.</summary>
    public enum CreatureKind
    {
        Stalker, // Переслідувач: steady straight chase (born from a careless step)
        Lunger,  // Стрибун: creeps closer, winds up, dashes, stands exposed (born from sprinting)
        Circler, // Кружляч: orbits the player, darts in (born from a shot)
        Crawler, // Повзун: slow, low, tough, hits hard (born from coming too close)
        Boss     // Вартовий вихору: a miniboss called out of an Echo pillar fed by 7 kills
    }

    /// <summary>
    /// A nightmare born from a shadow's fear. Moves by its kind's pattern; when a wall hides the player
    /// it follows a NavMesh path around corners instead of pushing straight into the building.
    /// shatters like glass after enough hits and leaves Echo behind.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class Creature : MonoBehaviour
    {
        enum Phase { Move, Windup, Dash, Recover }

        static readonly List<Creature> All = new List<Creature>();
        static Material _shardMaterial;
        static Material _weakSpotMaterial;

        /// <summary>Time of the last weak-spot hit, for the HUD's hit marker.</summary>
        public static float LastCritTime { get; private set; } = -10f;

        Transform _weakSpot;
        float _weakSpotRadius;
        float _bodyY;
        float _stunTimer;
        float _stunDuration = Tuning.StunTime; // set at each crit from the Sphere upgrade
        Vector3 _knockDirection = Vector3.forward;

        CreatureKind _kind;
        CharacterController _cc;
        Transform _body;
        Material[] _materials;
        Color[] _baseColors;
        int _hits;
        int _maxHits;
        float _damage;
        float _age;
        float _attackCooldown;
        float _farTimer;
        float _flash;
        float _emergeTime = Tuning.CreatureEmergeTime;
        float _slamTimer;   // the boss: seconds until it may slam again
        float _jolt;      // counts down after a hit: the body swells and shudders
        Color _glow;      // the creature's glow colour, for its hit sparks
        float _verticalVelocity;

        // Pattern state
        Phase _phase = Phase.Move;
        float _phaseTimer;
        Vector3 _dashDirection;
        float _orbitSign = 1f;
        float _dartTimer;

        // Pathfinding: straight at the player when it can see them, along the NavMesh path when it cannot.
        NavMeshPath _path;
        Vector3[] _corners = new Vector3[0];
        int _cornerIndex;
        float _repathTimer;
        bool _canSee = true;

        // Roamers wander the streets until they notice the player.
        bool _isRoamer;
        bool _roaming;
        Vector3 _roamTarget;

        // Senses (see Sense and OnNoise): a vision cone, hearing, and an awareness meter instead of
        // an instant alarm. Calm -> Suspicious (0.5: goes to look) -> Hunting (1.0) -> Searching
        // (lost you: combs the spot it last knew of) -> wandering again.
        float _awareness;
        Vector3 _stimulus;       // where it thinks something is (a glimpse, a noise with an error)
        bool _suspicious;        // went to look at the stimulus
        bool _searching;
        float _searchTimer;
        Vector3 _lastSeen;       // while hunting: where it last saw or heard you
        float _lastSeenTime;
        float _senseTimer;
        float _spottedTimer;     // after !: stands and shudders before it charges
        static Creature _leaper; // the one Lunger allowed to wind up or leap right now

        // Stuck on a corner (see Unstick): a path corner counted as reached a little early can leave the
        // straight line to the next one through a building's corner.
        Vector3 _stuckCheckPos;
        float _stuckTimer;
        float _backoffTimer;
        Vector3 _backoffDir;
        int _stuckCount;

        /// <summary>What a creature is doing about the hero, for the HUD's ? and ! marks.</summary>
        public enum Alert { Calm, Suspicious, Hunting, Searching }

        public Alert AlertState => !_roaming ? Alert.Hunting : _searching ? Alert.Searching
            : _awareness >= Tuning.SuspicionLevel || _suspicious ? Alert.Suspicious : Alert.Calm;

        /// <summary>Awareness of the hero, 0..1 (1: it hunts).</summary>
        public float Awareness => _roaming ? _awareness : 1f;

        /// <summary>Just above its head, for the HUD's marks.</summary>
        public Vector3 HeadPosition => transform.position + Vector3.up * (_kind == CreatureKind.Crawler ? 1.3f : _kind == CreatureKind.Boss ? 4f : 2.5f);

        /// <summary>Every creature alive.</summary>
        public static IReadOnlyList<Creature> Everyone => All;

        /// <summary>How many roamers exist right now (wandering or hunting).</summary>
        /// <summary>The miniboss walking the district right now, or null (the HUD shows its health).</summary>
        public static Creature ActiveBoss { get; private set; }

        /// <summary>Share of health left, 0..1.</summary>
        public float HealthFraction => 1f - _hits / (float)_maxHits;

        /// <summary>Calls the miniboss out of an Echo pillar: a huge rift, then it rises.</summary>
        public static Creature SpawnBoss(Vector3 position)
        {
            var boss = Spawn(position, CreatureKind.Boss);
            ActiveBoss = boss;
            Stats.Log("З вихору Ехо вийшов Вартовий вихору!");
            return boss;
        }

        public static int RoamerCount
        {
            get
            {
                int n = 0;
                foreach (var c in All) if (c._isRoamer) n++;
                return n;
            }
        }

        /// <summary>
        /// Dissolves one roamer that is still wandering and farther than minDistance from the player
        /// (used at dawn, when fewer should roam). Returns whether one was found.
        /// </summary>
        public static bool DismissFarRoamer(Vector3 playerPosition, float minDistance)
        {
            foreach (var c in All)
            {
                if (!c._isRoamer || !c._roaming) continue;
                Vector3 d = c.transform.position - playerPosition;
                d.y = 0f;
                if (d.magnitude < minDistance) continue;
                Stats.Log($"Блукач ({c._kind}) розчинився зі світанком");
                Destroy(c.gameObject);
                return true;
            }
            return false;
        }

        /// <summary>Places a wandering creature of a pseudo-random kind on the street.</summary>
        public static Creature SpawnRoamer(Vector3 position)
        {
            var creature = Spawn(position, RandomKindByToughness(), rift: false);
            creature._isRoamer = true;
            creature._roaming = true;
            creature._roamTarget = CityLayout.RandomStreetPoint();
            creature._age = Tuning.CreatureEmergeTime; // already fully grown, it did not just emerge
            return creature;
        }

        /// <summary>Picks the creature a fear cause gives birth to: usually its own kind, sometimes another.</summary>
        public static CreatureKind KindFor(FearCause cause)
        {
            CreatureKind match;
            switch (cause)
            {
                case FearCause.Sprint: match = CreatureKind.Lunger; break;
                case FearCause.Shot: match = CreatureKind.Circler; break;
                case FearCause.Presence: match = CreatureKind.Crawler; break;
                default: match = CreatureKind.Stalker; break;
            }
            if (Random.value < Tuning.CauseMatchChance) return match;
            return RandomKindByToughness();
        }

        static readonly List<CreatureKind> Bag = new List<CreatureKind>();
        static CreatureKind? _lastDrawn;

        /// <summary>
        /// Pseudo-random kind from a shuffle bag. The bag holds each kind (hardest kind's hits / its hits)
        /// times, so the tougher the creature, the rarer: with 2/3/3/6 hits the bag is
        /// 3 Lungers, 2 Stalkers, 2 Circlers, 1 Crawler (37.5 / 25 / 25 / 12.5 %).
        /// Every 8 births contain exactly that mix: no long streaks, no kind missing for long,
        /// and a refilled bag never starts with the kind that just came out.
        /// </summary>
        static CreatureKind RandomKindByToughness()
        {
            if (Bag.Count == 0) RefillBag();
            var kind = Bag[Bag.Count - 1];
            Bag.RemoveAt(Bag.Count - 1);
            _lastDrawn = kind;
            return kind;
        }

        static void RefillBag()
        {
            int toughest = Mathf.Max(Mathf.Max(Tuning.LungerHits, Tuning.StalkerHits), Mathf.Max(Tuning.CirclerHits, Tuning.CrawlerHits));
            AddToBag(CreatureKind.Lunger, toughest, Tuning.LungerHits);
            AddToBag(CreatureKind.Stalker, toughest, Tuning.StalkerHits);
            AddToBag(CreatureKind.Circler, toughest, Tuning.CirclerHits);
            AddToBag(CreatureKind.Crawler, toughest, Tuning.CrawlerHits);

            // Fisher–Yates shuffle
            for (int i = Bag.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (Bag[i], Bag[j]) = (Bag[j], Bag[i]);
            }

            // Draws come from the end: avoid repeating the last kind of the previous bag.
            int last = Bag.Count - 1;
            if (_lastDrawn.HasValue && Bag[last] == _lastDrawn.Value)
            {
                for (int i = 0; i < last; i++)
                {
                    if (Bag[i] == _lastDrawn.Value) continue;
                    (Bag[i], Bag[last]) = (Bag[last], Bag[i]);
                    break;
                }
            }
            Stats.Log($"Новий мішок істот: {string.Join(", ", Bag)}");
        }

        static void AddToBag(CreatureKind kind, int toughest, int hits)
        {
            int copies = Mathf.Max(1, Mathf.RoundToInt(toughest / (float)hits));
            for (int i = 0; i < copies; i++) Bag.Add(kind);
        }

        /// <summary>Builds a creature of a kind where a shadow panicked.</summary>
        public static Creature Spawn(Vector3 position, CreatureKind kind, bool rift = true)
        {
            if (rift) Vfx.Rift(position, kind == CreatureKind.Boss ? Tuning.BossRiftScale : 1f); // born from fear: the street cracks red and fog seeps out

            if (_shardMaterial == null)
                _shardMaterial = Mats.Lit(new Color(0.6f, 0.1f, 0.15f), new Color(0.8f, 0.1f, 0.15f));

            Color color, glow;
            Vector3 bodyScale;
            float height, bodyY, lightIntensity;
            int maxHits;
            float damage;
            string name;
            switch (kind)
            {
                case CreatureKind.Lunger:
                    color = new Color(0.3f, 0.05f, 0.35f); glow = new Color(0.7f, 0.1f, 0.9f);
                    bodyScale = new Vector3(0.45f, 1.25f, 0.45f); height = 2.5f; bodyY = 1.25f; lightIntensity = 2.5f;
                    maxHits = Tuning.LungerHits; damage = Tuning.LungerDamage; name = "Стрибун";
                    break;
                case CreatureKind.Circler:
                    color = new Color(0.05f, 0.25f, 0.3f); glow = new Color(0.1f, 0.8f, 0.9f);
                    bodyScale = new Vector3(0.7f, 0.8f, 0.7f); height = 1.8f; bodyY = 1.2f; lightIntensity = 2f;
                    maxHits = Tuning.CirclerHits; damage = Tuning.CirclerDamage; name = "Кружляч";
                    break;
                case CreatureKind.Crawler:
                    color = new Color(0.12f, 0.04f, 0.04f); glow = new Color(0.25f, 0.03f, 0.03f);
                    bodyScale = new Vector3(1.3f, 0.45f, 1.3f); height = 1f; bodyY = 0.5f; lightIntensity = 0.6f;
                    maxHits = Tuning.CrawlerHits; damage = Tuning.CrawlerDamage; name = "Повзун";
                    break;
                case CreatureKind.Boss:
                    color = new Color(0.1f, 0.03f, 0.02f); glow = new Color(1f, 0.35f, 0.08f);
                    bodyScale = new Vector3(1.7f, 2.2f, 1.7f); height = 4.6f; bodyY = 2.2f; lightIntensity = 5f;
                    maxHits = Tuning.BossHits; damage = Tuning.BossDamage; name = "Вартовий вихору";
                    break;
                default:
                    color = new Color(0.35f, 0.02f, 0.06f); glow = new Color(0.5f, 0.02f, 0.08f);
                    bodyScale = new Vector3(0.8f, 1f, 0.8f); height = 2.2f; bodyY = 1.1f; lightIntensity = 2f;
                    maxHits = Tuning.StalkerHits; damage = Tuning.StalkerDamage; name = "Переслідувач";
                    break;
            }

            var root = new GameObject("Creature " + kind);
            root.transform.position = new Vector3(position.x, 0.05f, position.z);
            var cc = root.AddComponent<CharacterController>();
            cc.height = height;
            cc.radius = kind == CreatureKind.Boss ? 1.1f : kind == CreatureKind.Crawler ? 0.6f : 0.45f;
            cc.center = new Vector3(0f, height / 2f, 0f);

            var body = new GameObject("Body").transform;
            body.SetParent(root.transform, false);
            body.localPosition = new Vector3(0f, bodyY, 0f);
            var bodyMaterial = Mats.Lit(color, glow);
            Mats.Prim(kind == CreatureKind.Circler ? PrimitiveType.Sphere : PrimitiveType.Capsule,
                Vector3.zero, bodyScale, bodyMaterial, false, body);
            // Glass-like shards sticking out of the body
            var shardMaterial = Mats.Lit(color * 1.6f, glow);
            int shards = kind == CreatureKind.Crawler ? 9 : 5;
            for (int i = 0; i < shards; i++)
            {
                var shard = Mats.Prim(PrimitiveType.Cube, Vector3.Scale(Random.insideUnitSphere, bodyScale) * 0.6f,
                    new Vector3(0.12f, Random.Range(0.3f, 0.8f), 0.12f), shardMaterial, false, body);
                shard.transform.localRotation = Random.rotation;
            }
            Mats.PointLight(root.transform, new Vector3(0f, bodyY + 0.3f, 0f), glow, 5f, lightIntensity);

            // Weak spot, placed on the root (which faces where the creature moves), not on the spinning body.
            if (_weakSpotMaterial == null) _weakSpotMaterial = Mats.Unlit(new Color(1f, 0.95f, 0.7f));
            Vector3 spotPosition;
            float spotSize;
            switch (kind)
            {
                case CreatureKind.Lunger: spotPosition = new Vector3(0f, 1.45f, 0.3f); spotSize = 0.3f; break;   // chest core, faces you while it winds up
                case CreatureKind.Circler: spotPosition = new Vector3(0f, 1.2f, -0.55f); spotSize = 0.24f; break; // on its back
                case CreatureKind.Crawler: spotPosition = new Vector3(0f, 0.95f, -0.3f); spotSize = 0.3f; break;  // hump on top
                case CreatureKind.Boss: spotPosition = new Vector3(0f, 3f, 0.85f); spotSize = 0.55f; break;      // a burning core in its chest
                default: spotPosition = new Vector3(0f, 1.8f, 0.38f); spotSize = 0.28f; break;                    // the Stalker's face: front of the head, toward you as it chases
            }
            var spot = Mats.Prim(PrimitiveType.Sphere, spotPosition, Vector3.one * spotSize, _weakSpotMaterial, false, root.transform, "Weak spot");

            var creature = root.AddComponent<Creature>();
            creature._kind = kind;
            creature._emergeTime = kind == CreatureKind.Boss ? Tuning.BossEmergeTime : Tuning.CreatureEmergeTime;
            creature._slamTimer = Tuning.BossSlamInterval;
            creature._body = body;
            creature._bodyY = bodyY;
            creature._weakSpot = spot.transform;
            creature._weakSpotRadius = spotSize / 2f + Tuning.WeakSpotTolerance;
            creature._maxHits = maxHits;
            creature._damage = damage;
            creature._glow = glow;
            creature._orbitSign = Random.value < 0.5f ? -1f : 1f;
            creature._dartTimer = Tuning.CirclerDartInterval;
            Stats.Log($"Народилася істота: {name}");
            return creature;
        }

        /// <summary>Removes every creature (used when the player respawns).</summary>
        public static void DespawnAll()
        {
            for (int i = All.Count - 1; i >= 0; i--) Destroy(All[i].gameObject);
        }

        void Awake()
        {
            _cc = GetComponent<CharacterController>();
            All.Add(this);
            _lastSeenTime = Time.time; // a creature born from fear knows where you are
            if (PlayerController.Instance != null) _lastSeen = PlayerController.Instance.transform.position;
            NoiseBus.Emitted += OnNoise;
        }

        /// <summary>
        /// Hearing: a noise within its radius times this kind's hearing (halved through a wall) is heard.
        /// It does not know exactly where: the farther, the bigger the error. Hunting, it updates where
        /// it thinks you are; wandering, it raises awareness and may go to look.
        /// </summary>
        void OnNoise(Vector3 position, float radius, float strength, FearCause cause)
        {
            if (_kind == CreatureKind.Boss) return;
            var player = PlayerController.Instance;
            if (player != null && player.Invisible) return; // invisible: not heard either
            Vector3 me = transform.position;
            float d = Vector3.Distance(new Vector3(position.x, 0f, position.z), new Vector3(me.x, 0f, me.z));
            float hearing = radius * HearingFor(_kind);
            if (d < hearing && Muffled(position)) hearing *= Tuning.WallMuffle;
            if (d < hearing)
            {
                Vector2 err = Random.insideUnitCircle * Tuning.NoiseErrorMax * (d / hearing);
                Vector3 guess = new Vector3(position.x + err.x, 0f, position.z + err.y);
                if (!_roaming) { _lastSeen = guess; _lastSeenTime = Time.time; return; }
                _awareness = Mathf.Clamp01(_awareness + strength * (1f - d / hearing) * Tuning.HearingAwarenessGain);
                _stimulus = guess;
                if (_awareness >= 1f) { Notice("почув тебе"); return; }
                if (_awareness >= Tuning.SuspicionLevel) Investigate(guess);
            }
            // A shot or a sprint farther off: only the nearest few come to see (CallNearestRoamers).
        }

        /// <summary>
        /// A shot or a sprint: the count nearest wandering roamers within radius walk to the noise (the rest
        /// do not hear it from that far). Returns how many were called.
        /// </summary>
        public static int CallNearestRoamers(Vector3 position, int count, float radius)
        {
            var picked = new List<Creature>();
            foreach (var c in All)
                if (c._isRoamer && c._roaming && !c._searching && (c.transform.position - position).sqrMagnitude < radius * radius)
                    picked.Add(c);
            picked.Sort((a, b) => (a.transform.position - position).sqrMagnitude.CompareTo((b.transform.position - position).sqrMagnitude));
            int n = Mathf.Min(count, picked.Count);
            for (int i = 0; i < n; i++) picked[i].HeadTo(position);
            return n;
        }

        /// <summary>
        /// The creature the hero can kill silently now: within TakedownRange, behind it (the hero at least
        /// TakedownBehindAngle off its facing), and it has not noticed the hero (no ? yet). Null if none.
        /// </summary>
        public static Creature TakedownTarget(PlayerController player)
        {
            if (player == null || player.Underground || player.Finished) return null;
            Creature best = null;
            float bestSqr = Tuning.TakedownRange * Tuning.TakedownRange;
            foreach (var c in All)
            {
                if (c._kind == CreatureKind.Boss || !c._roaming || c._searching || c._suspicious) continue;
                if (c._awareness >= Tuning.SuspicionLevel || c._stunTimer > 0f || c._age < Tuning.CreatureEmergeTime) continue;
                Vector3 to = player.transform.position - c.transform.position;
                to.y = 0f;
                float sqr = to.sqrMagnitude;
                if (sqr > bestSqr) continue;
                Vector3 fwd = c.transform.forward;
                fwd.y = 0f;
                if (Vector3.Angle(fwd, to) < Tuning.TakedownBehindAngle) continue;
                best = c;
                bestSqr = sqr;
            }
            return best;
        }

        /// <summary>Killed silently from behind: no noise, no stress, double Echo.</summary>
        public void Takedown()
        {
            Stats.Takedowns++;
            Stats.Log($"Тихе вбивство: {_kind}");
            Shatter(Tuning.TakedownEchoMultiplier, silent: true);
        }

        /// <summary>A wall stands between a noise and its ears.</summary>
        bool Muffled(Vector3 source)
        {
            Vector3 eye = transform.position + Vector3.up * 1f;
            Vector3 from = new Vector3(source.x, 1f, source.z);
            if (!Physics.Linecast(from, eye, out var hit, ~0, QueryTriggerInteraction.Ignore)) return false;
            return hit.collider.GetComponentInParent<PlayerController>() == null && hit.collider.GetComponentInParent<Creature>() == null;
        }

        /// <summary>Goes to look at something it half-noticed.</summary>
        void Investigate(Vector3 point)
        {
            if (!_suspicious) Stats.Log($"{_kind}: щось помітив — іде перевірити");
            _suspicious = true;
            HeadTo(point);
        }

        /// <summary>A wandering roamer walks to a point (a noise it heard from afar).</summary>
        public void HeadTo(Vector3 point)
        {
            if (!_roaming) return;
            _roamTarget = new Vector3(point.x, 0f, point.z);
            _corners = new Vector3[0];
            _repathTimer = 0f;
        }

        /// <summary>The hero went invisible: the hunt is lost, the creature wanders the streets.</summary>
        void LoseTrack()
        {
            _isRoamer = true;
            _roaming = true;
            _searching = _suspicious = false;
            _awareness = 0f;
            EnterPhase(Phase.Move, 0f);
            _roamTarget = CityLayout.RandomStreetPoint();
            _corners = new Vector3[0];
            _repathTimer = 0f;
            Stats.Log($"{_kind} загубив тебе — ти невидимий");
        }

        void Notice(string how)
        {
            var player = PlayerController.Instance;
            if (player != null && player.Invisible) return;
            _roaming = false;
            _searching = _suspicious = false;
            _awareness = 1f;
            _spottedTimer = Tuning.SpottedFreeze;
            if (player != null) _lastSeen = player.transform.position;
            _lastSeenTime = Time.time;
            _repathTimer = 0f;
            Stats.Log($"Блукач ({_kind}) {how}");
        }

        void Start()
        {
            var renderers = GetComponentsInChildren<Renderer>();
            _materials = new Material[renderers.Length];
            _baseColors = new Color[renderers.Length];
            for (int i = 0; i < renderers.Length; i++)
            {
                _materials[i] = renderers[i].material; // per-creature copy, so the flash is local
                _baseColors[i] = _materials[i].GetColor("_BaseColor");
            }
        }

        void OnDestroy()
        {
            All.Remove(this);
            if (ActiveBoss == this) ActiveBoss = null;
            if (_leaper == this) _leaper = null;
            NoiseBus.Emitted -= OnNoise;
        }

        void Update()
        {
            var player = PlayerController.Instance;
            if (player == null) return;
            _age += Time.deltaTime;

            // Emerging: grows out of the shadow, does not move yet
            float grow = Mathf.Clamp01(_age / _emergeTime);
            // Hit jolt: swells at the hit and shudders back to size.
            _jolt = Mathf.Max(0f, _jolt - Time.deltaTime);
            float jolt = _jolt / Tuning.HitJoltTime;
            float swell = 1f + Tuning.HitJoltScale * jolt * (0.6f + 0.4f * Mathf.Cos(jolt * 40f));
            _body.localScale = Vector3.one * Mathf.Lerp(0.2f, 1f, grow) * swell;
            // Rises out of the rift: starts below the street, slows as it comes up.
            float rise = 1f - (1f - grow) * (1f - grow);
            _body.localPosition = new Vector3(0f, Mathf.Lerp(-_bodyY * 0.6f, _bodyY, rise), 0f);
            _weakSpot.localScale = Vector3.one * (_weakSpotRadius - Tuning.WeakSpotTolerance) * 2f * grow
                                   * (1f + 0.15f * Mathf.Sin(_age * 6f)) * (_stunTimer > 0f ? 0.6f : 1f);

            // Staggered: reels back a step, leans away from the hit, sways upright. Does not fall.
            if (_stunTimer > 0f)
            {
                _stunTimer -= Time.deltaTime;
                float elapsed = _stunDuration - _stunTimer;
                float p = Mathf.Clamp01(elapsed / _stunDuration);

                Vector3 push = elapsed < Tuning.StaggerPushTime
                    ? _knockDirection * (Tuning.StaggerDistance / Tuning.StaggerPushTime) * (1f - elapsed / Tuning.StaggerPushTime) * 2f
                    : Vector3.zero;
                if (_cc.isGrounded && _verticalVelocity < 0f) _verticalVelocity = -2f;
                _verticalVelocity += Tuning.Gravity * Time.deltaTime;
                push.y = _verticalVelocity;
                _cc.Move(push * Time.deltaTime);

                // Strongest lean at the hit, then a decaying sway back to upright.
                float lean = Tuning.StaggerTilt * (1f - p) * (1f - p) * Mathf.Cos(p * 10f);
                Vector3 axis = Vector3.Cross(Vector3.up, _knockDirection);
                _body.rotation = Quaternion.AngleAxis(lean, axis) * transform.rotation;

                if (_stunTimer <= 0f) EnterPhase(Phase.Move, 0f);
                UpdateFlash();
                return;
            }

            float shake = _phase == Phase.Windup ? 25f : 6f;
            _body.localRotation = Quaternion.Euler(0f, _age * 40f, Mathf.Sin(_age * (_phase == Phase.Windup ? 40f : 7f)) * shake);

            UpdateFlash();

            if (grow < 1f || player.Finished) return;

            Vector3 to = player.transform.position - transform.position;
            to.y = 0f;
            float distance = to.magnitude;
            Vector3 toDir = distance > 0.01f ? to / distance : Vector3.zero;

            if (player.Invisible && !_roaming)
            {
                if (_kind == CreatureKind.Boss) return; // the boss waits by its pillar until you show yourself
                LoseTrack();
            }

            if (_roaming)
            {
                Roam(player, distance);
                return;
            }

            // Just spotted you: it stands, faces you and shudders a moment before the charge.
            if (_spottedTimer > 0f)
            {
                _spottedTimer -= Time.deltaTime;
                if (toDir.sqrMagnitude > 0.01f)
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(toDir), Time.deltaTime * Tuning.CreatureTurnSpeed);
                _body.localRotation = Quaternion.Euler(0f, _age * 40f, Mathf.Sin(_age * 45f) * 18f);
                if (_cc.isGrounded && _verticalVelocity < 0f) _verticalVelocity = -2f;
                _verticalVelocity += Tuning.Gravity * Time.deltaTime;
                _cc.Move(new Vector3(0f, _verticalVelocity, 0f) * Time.deltaTime);
                return;
            }

            Vector3 chaseDir = ChaseDirection(player, toDir);

            Vector3 move;
            switch (_kind)
            {
                case CreatureKind.Lunger: move = LungerMove(toDir, chaseDir, distance); break;
                case CreatureKind.Circler: move = CirclerMove(toDir, chaseDir, distance); break;
                case CreatureKind.Crawler: move = chaseDir * Tuning.CrawlerSpeed; break;
                case CreatureKind.Boss: move = BossMove(player, chaseDir, distance); break;
                default: move = chaseDir * Tuning.StalkerSpeed; break;
            }

            // Night: nightmares are stronger, every creature is faster.
            move *= DayNight.CreatureSpeedFactor;

            // Frenzy: a sprinting player is heard, and every creature speeds up (the Lunger's dash is already fast).
            if (player.IsSprinting && !(_kind == CreatureKind.Lunger && _phase == Phase.Dash))
                move *= Tuning.CreatureFrenzyMultiplier;

            // Arm's length: it strikes from here but never walks into you (inside you, shots would pass through it).
            float keep = _cc.radius + (_kind == CreatureKind.Stalker ? Tuning.StalkerKeepGap : Tuning.CreatureKeepGap);

            // Following a path out of sight, it may jam on a corner too: back off and re-plan.
            if (!_canSee && _kind != CreatureKind.Boss && _phase == Phase.Move && distance > keep + 1f
                && Unstick(move, out var chaseBackoff, out _))
                move = chaseBackoff * move.magnitude;
            float toward = Vector3.Dot(move, toDir);
            if (distance < keep && toward > 0f) move -= toDir * toward;
            if (distance < keep * 0.8f) move -= toDir * Tuning.CreaturePushBackSpeed;

            // Face where it moves; while winding up or standing exposed, face the player.
            Vector3 facing = (_phase == Phase.Windup || _phase == Phase.Recover || move.sqrMagnitude < 0.01f) ? toDir : move.normalized;
            if (facing.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(facing),
                    Time.deltaTime * Tuning.CreatureTurnSpeed);

            if (_cc.isGrounded && _verticalVelocity < 0f) _verticalVelocity = -2f;
            _verticalVelocity += Tuning.Gravity * Time.deltaTime;
            move.y = _verticalVelocity;
            _cc.Move(move * Time.deltaTime);

            _attackCooldown -= Time.deltaTime;
            float reach = _kind == CreatureKind.Stalker ? Tuning.StalkerAttackRange
                : Tuning.CreatureAttackRange + (_kind == CreatureKind.Crawler ? 0.3f : _kind == CreatureKind.Boss ? 1.2f : 0f);
            if (distance < reach && _attackCooldown <= 0f)
            {
                _attackCooldown = Tuning.CreatureAttackCooldown;
                player.TakeDamage(_damage);
                if (_kind == CreatureKind.Lunger && _phase == Phase.Dash) EnterPhase(Phase.Recover, Tuning.LungerRecoverTime);
            }

            // The boss never gives up: it belongs to the vortex until it is broken.
            _farTimer = distance > Tuning.CreatureGiveUpDistance && _kind != CreatureKind.Boss ? _farTimer + Time.deltaTime : 0f;
            if (_farTimer > Tuning.CreatureGiveUpTime && _isRoamer)
            {
                // A roamer does not dissolve: it loses you and wanders on.
                _farTimer = 0f;
                _roaming = true;
                EnterPhase(Phase.Move, 0f);
                _roamTarget = CityLayout.RandomStreetPoint();
                _corners = new Vector3[0];
                Stats.CreaturesLost++;
                Stats.Log($"Блукач ({_kind}) загубив тебе");
            }
            else if (_farTimer > Tuning.CreatureGiveUpTime)
            {
                Stats.CreaturesLost++;
                Stats.Log("Істота відстала й розчинилася");
                Destroy(gameObject);
            }
        }

        /// <summary>
        /// Where to walk to reach the player. Straight at them while nothing blocks the view; otherwise toward
        /// the next corner of a NavMesh path, re-planned a few times a second, so it walks around buildings.
        /// </summary>
        Vector3 ChaseDirection(PlayerController player, Vector3 toDir)
        {
            _repathTimer -= Time.deltaTime;
            if (_repathTimer <= 0f)
            {
                _repathTimer = Tuning.CreatureRepathInterval;
                _canSee = CanSee(player);
                if (_canSee || _kind == CreatureKind.Boss) { _lastSeen = player.transform.position; _lastSeenTime = Time.time; }
                else if (Time.time - _lastSeenTime > Tuning.HuntMemory) { StartSearch(); return Vector3.zero; }
                // Out of sight it walks to where it last knew you were, not to where you are.
                if (!_canSee) Repath(_lastSeen);
            }
            if (_canSee) return toDir;
            Vector3 toLast = _lastSeen - transform.position;
            toLast.y = 0f;
            return NextCornerDirection(toLast.sqrMagnitude > 0.01f ? toLast.normalized : toDir);
        }

        /// <summary>
        /// Every StuckCheckInterval: if it meant to move but covered less than StuckMinMove, it is jammed
        /// (usually on a building's corner). It then backs off from the wall at an angle for StuckBackoffTime
        /// and plans its path again. Returns true while backing off, with the direction to take; again is
        /// true when this is the second jam in a row (the caller may pick another target).
        /// </summary>
        bool Unstick(Vector3 intended, out Vector3 direction, out bool again)
        {
            direction = Vector3.zero;
            again = false;
            if (_backoffTimer > 0f)
            {
                _backoffTimer -= Time.deltaTime;
                direction = _backoffDir;
                if (_backoffTimer <= 0f) { _corners = new Vector3[0]; _repathTimer = 0f; } // re-plan from here
                return true;
            }
            _stuckTimer += Time.deltaTime;
            if (_stuckTimer < Tuning.StuckCheckInterval) return false;
            Vector3 here = transform.position;
            Vector3 moved = here - _stuckCheckPos;
            moved.y = 0f;
            _stuckCheckPos = here;
            _stuckTimer = 0f;
            intended.y = 0f;
            if (intended.sqrMagnitude < 0.01f || moved.magnitude >= Tuning.StuckMinMove) { _stuckCount = 0; return false; }

            _stuckCount++;
            again = _stuckCount >= 2;
            // Back away from where it was pushing, turned 35-60 degrees to one side, so it clears the corner.
            float side = Random.value < 0.5f ? -1f : 1f;
            _backoffDir = Quaternion.Euler(0f, side * Random.Range(35f, 60f), 0f) * -intended.normalized;
            _backoffTimer = Tuning.StuckBackoffTime;
            direction = _backoffDir;
            Stats.Log($"{_kind} застряг (раз {_stuckCount}) — відходить і будує шлях наново");
            return true;
        }

        /// <summary>Lost you while hunting: combs the place it last knew of, then wanders.</summary>
        void StartSearch()
        {
            _roaming = true;
            _searching = true;
            _suspicious = false;
            _searchTimer = Tuning.SearchTime;
            _awareness = Tuning.SuspicionLevel;
            _stimulus = _lastSeen;
            EnterPhase(Phase.Move, 0f);
            _roamTarget = new Vector3(_lastSeen.x, 0f, _lastSeen.z);
            _corners = new Vector3[0];
            _repathTimer = 0f;
            Stats.Log($"{_kind} загубив тебе з виду — шукає");
        }

        /// <summary>Direction to the next unreached corner of the current path, or the fallback with none left.</summary>
        Vector3 NextCornerDirection(Vector3 fallback)
        {
            Vector3 here = transform.position;
            while (_cornerIndex < _corners.Length)
            {
                Vector3 d = _corners[_cornerIndex] - here;
                d.y = 0f;
                if (d.magnitude > Tuning.CreatureCornerReach) return d.normalized;
                _cornerIndex++;
            }
            return fallback; // no path: fall back to the straight line
        }

        /// <summary>
        /// Wandering: walks the NavMesh from one street point to another. Notices the player who is in
        /// its vision cone, who comes very close, or (see OnNoise) who is heard (see Sense).
        /// </summary>
        void Roam(PlayerController player, float distance)
        {
            _senseTimer -= Time.deltaTime;
            if (_senseTimer <= 0f)
            {
                _senseTimer = Tuning.SenseInterval;
                Sense(player, distance, Tuning.SenseInterval);
                if (!_roaming) return; // it noticed you
            }
            if (_searching)
            {
                _searchTimer -= Time.deltaTime;
                if (_searchTimer <= 0f)
                {
                    _searching = false;
                    _isRoamer = true; // gave up: from now on it is one more wanderer of the streets
                    _awareness = Mathf.Min(_awareness, Tuning.SuspicionLevel * 0.6f);
                    _roamTarget = CityLayout.RandomStreetPoint();
                    _corners = new Vector3[0];
                    _repathTimer = 0f;
                    Stats.Log($"{_kind} припинив пошуки");
                }
            }
            if (_suspicious && _awareness < Tuning.SuspicionLevel * 0.6f) _suspicious = false; // nothing there: calms down

            _repathTimer -= Time.deltaTime;
            if (_repathTimer <= 0f)
            {
                _repathTimer = Tuning.CreatureRepathInterval * 4f;
                if (_cornerIndex >= _corners.Length) Repath(_roamTarget);
            }

            Vector3 flat = _roamTarget - transform.position;
            flat.y = 0f;
            // Arrived, at the end of its path, or no path found: pick the next point. Searching, it combs
            // the area around the spot; suspicious, it stands and looks around until it calms down.
            bool pathDone = _corners.Length > 0 && _cornerIndex >= _corners.Length;
            bool noPath = _corners.Length == 0 && _repathTimer > Tuning.CreatureRepathInterval * 3.5f;
            bool arrived = flat.magnitude < 2f || pathDone || noPath;
            if (arrived && _suspicious && !_searching)
            {
                transform.Rotate(0f, Tuning.LookAroundSpeed * Time.deltaTime, 0f);
                return;
            }
            if (arrived)
            {
                _roamTarget = _searching ? SearchPoint() : CityLayout.RandomStreetPoint();
                _corners = new Vector3[0];
                _repathTimer = 0f;
            }

            float pace = _searching || _suspicious ? Tuning.SearchSpeedFactor : 1f;
            float roamSpeed = Tuning.RoamerWanderSpeed * pace * DayNight.CreatureSpeedFactor;
            Vector3 move = NextCornerDirection(Vector3.zero) * roamSpeed;
            if (Unstick(move, out var backoff, out bool again))
            {
                move = backoff * roamSpeed;
                if (again) // stuck twice running: this target is a bad one, pick another
                {
                    _roamTarget = _searching ? SearchPoint() : _suspicious ? _roamTarget : CityLayout.RandomStreetPoint();
                    _corners = new Vector3[0];
                }
            }
            if (move.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(move.normalized),
                    Time.deltaTime * Tuning.CreatureTurnSpeed);
            if (_cc.isGrounded && _verticalVelocity < 0f) _verticalVelocity = -2f;
            _verticalVelocity += Tuning.Gravity * Time.deltaTime;
            move.y = _verticalVelocity;
            _cc.Move(move * Time.deltaTime);
        }

        /// <summary>
        /// One look and feel around: inside its vision cone, within its sight (shorter at night) and with
        /// nothing in between, the hero raises its awareness - fast near the middle of the cone and close,
        /// slowly at the edge and far, half as fast if the hero stands still. Very close it feels you even
        /// from behind. Otherwise awareness fades.
        /// </summary>
        void Sense(PlayerController player, float distance, float dt)
        {
            float gain = 0f;
            if (!player.Invisible && !player.Underground)
            {
                if (distance < Tuning.CreatureFeelDistance) gain = Tuning.FeelAwarenessRate;
                else
                {
                    float night = DayNight.Instance != null ? DayNight.Instance.Night : 0f;
                    float range = SightFor(_kind) * Mathf.Lerp(1f, Tuning.NightSightFactor, night);
                    if (distance < range)
                    {
                        Vector3 to = player.transform.position - transform.position;
                        to.y = 0f;
                        Vector3 fwd = transform.forward;
                        fwd.y = 0f;
                        float half = FovFor(_kind) / 2f;
                        float angle = Vector3.Angle(fwd, to);
                        if (angle <= half && CanSee(player))
                        {
                            float centre = Mathf.Lerp(1f, Tuning.SightEdgeFactor, angle / half);
                            float near = Mathf.Lerp(Tuning.SightNearBoost, 1f, distance / range);
                            gain = Tuning.SightAwarenessRate * centre * near * (player.IsMoving ? 1f : Tuning.SightStillFactor);
                        }
                    }
                }
            }
            if (gain > 0f)
            {
                _stimulus = player.transform.position;
                _awareness = Mathf.Clamp01(_awareness + gain * dt);
                if (_awareness >= 1f) { Notice(distance < Tuning.CreatureFeelDistance ? "відчув тебе поруч" : "помітив тебе"); return; }
                if (_awareness >= Tuning.SuspicionLevel) Investigate(_stimulus);
            }
            else _awareness = Mathf.Max(0f, _awareness - Tuning.AwarenessDecay * dt);
        }

        /// <summary>A point near where it last knew of you, to comb while searching.</summary>
        Vector3 SearchPoint()
        {
            Vector2 o = Random.insideUnitCircle * Tuning.SearchRadius;
            Vector3 p = new Vector3(_lastSeen.x + o.x, 0f, _lastSeen.z + o.y);
            return NavMesh.SamplePosition(p, out var hit, 3f, NavMesh.AllAreas) ? hit.position : _lastSeen;
        }

        static float FovFor(CreatureKind k) => k == CreatureKind.Lunger ? Tuning.LungerFov : k == CreatureKind.Circler ? Tuning.CirclerFov
            : k == CreatureKind.Crawler ? Tuning.CrawlerFov : Tuning.StalkerFov;
        static float SightFor(CreatureKind k) => k == CreatureKind.Lunger ? Tuning.LungerSight : k == CreatureKind.Circler ? Tuning.CirclerSight
            : k == CreatureKind.Crawler ? Tuning.CrawlerSight : Tuning.StalkerSight;
        static float HearingFor(CreatureKind k) => k == CreatureKind.Lunger ? Tuning.LungerHearing : k == CreatureKind.Circler ? Tuning.CirclerHearing
            : k == CreatureKind.Crawler ? Tuning.CrawlerHearing : Tuning.StalkerHearing;

        bool CanSee(PlayerController player)
        {
            Vector3 eye = transform.position + Vector3.up * 1f;
            Vector3 target = player.transform.position + Vector3.up * 1f;
            if (!Physics.Linecast(eye, target, out var hit, ~0, QueryTriggerInteraction.Ignore)) return true;
            return hit.collider.GetComponentInParent<PlayerController>() != null
                   || hit.collider.GetComponentInParent<Creature>() != null; // another creature is no wall
        }

        void Repath(Vector3 target)
        {
            if (_path == null) _path = new NavMeshPath();
            _corners = new Vector3[0];
            _cornerIndex = 0;
            if (!NavMesh.SamplePosition(transform.position, out var from, 2f, NavMesh.AllAreas)) return;
            if (!NavMesh.SamplePosition(target, out var to, 2f, NavMesh.AllAreas)) return;
            if (!NavMesh.CalculatePath(from.position, to.position, NavMesh.AllAreas, _path)) return;
            if (_path.status == NavMeshPathStatus.PathInvalid) return;
            _corners = _path.corners;
            _cornerIndex = 1; // corner 0 is where it stands
        }

        /// <summary>
        /// The boss walks after the player; close enough, it rears up glowing (the moment to hit its core),
        /// slams the street, and a shockwave hits everything around it; then it stands still for a moment.
        /// </summary>
        Vector3 BossMove(PlayerController player, Vector3 chaseDir, float distance)
        {
            _phaseTimer -= Time.deltaTime;
            _slamTimer -= Time.deltaTime;
            switch (_phase)
            {
                case Phase.Windup:
                    if (_phaseTimer <= 0f)
                    {
                        Vfx.Shockwave(transform.position, Tuning.BossSlamRadius);
                        Vector3 d = player.transform.position - transform.position;
                        d.y = 0f;
                        if (d.magnitude < Tuning.BossSlamRadius && !player.Underground) player.TakeDamage(Tuning.BossSlamDamage);
                        Stats.Log("Вартовий б'є об землю");
                        _slamTimer = Tuning.BossSlamInterval;
                        EnterPhase(Phase.Recover, Tuning.BossRecoverTime);
                    }
                    return Vector3.zero;
                case Phase.Recover:
                    if (_phaseTimer <= 0f) EnterPhase(Phase.Move, 0f);
                    return Vector3.zero;
                default:
                    if (_slamTimer <= 0f && distance < Tuning.BossSlamTrigger)
                    {
                        EnterPhase(Phase.Windup, Tuning.BossSlamWindup);
                        return Vector3.zero;
                    }
                    return chaseDir * Tuning.BossSpeed;
            }
        }

        /// <summary>Creep in, freeze and tremble, dash in a straight line, then stand exposed.</summary>
        Vector3 LungerMove(Vector3 toDir, Vector3 chaseDir, float distance)
        {
            _phaseTimer -= Time.deltaTime;
            switch (_phase)
            {
                case Phase.Move:
                    // Only leaps when it sees you: never into a wall.
                    // One leap at a time: while another Lunger winds up or leaps, it keeps creeping.
                    bool otherLeaping = _leaper != null && _leaper != this && (_leaper._phase == Phase.Windup || _leaper._phase == Phase.Dash);
                    if (_canSee && distance < Tuning.LungerTriggerDistance && !otherLeaping)
                    {
                        _leaper = this;
                        EnterPhase(Phase.Windup, Tuning.LungerWindupTime);
                    }
                    return chaseDir * Tuning.LungerApproachSpeed;
                case Phase.Windup:
                    _dashDirection = toDir; // keeps aiming until the moment it leaps
                    if (_phaseTimer <= 0f) EnterPhase(Phase.Dash, Tuning.LungerDashTime);
                    return Vector3.zero;
                case Phase.Dash:
                    if (_phaseTimer <= 0f) EnterPhase(Phase.Recover, Tuning.LungerRecoverTime);
                    return _dashDirection * Tuning.LungerDashSpeed;
                default: // Recover
                    if (_phaseTimer <= 0f) EnterPhase(Phase.Move, 0f);
                    return Vector3.zero;
            }
        }

        /// <summary>Orbit at a distance, closing in slowly; every few seconds dart straight at the player.</summary>
        Vector3 CirclerMove(Vector3 toDir, Vector3 chaseDir, float distance)
        {
            if (_phase == Phase.Windup)
            {
                // Hovering, trembling and glowing before the dart: the moment to shoot it.
                _phaseTimer -= Time.deltaTime;
                if (_phaseTimer <= 0f) EnterPhase(Phase.Dash, Tuning.CirclerDartTime);
                return Vector3.zero;
            }

            if (_phase == Phase.Dash)
            {
                _phaseTimer -= Time.deltaTime;
                if (_phaseTimer <= 0f)
                {
                    EnterPhase(Phase.Move, 0f);
                    _orbitSign = -_orbitSign; // switch direction after each dart
                }
                return toDir * Tuning.CirclerDartSpeed;
            }

            // Behind a building: no orbiting into walls, just come around the corner first.
            if (!_canSee) return chaseDir * Tuning.CirclerSpeed;

            _dartTimer -= Time.deltaTime;
            if (_dartTimer <= 0f && distance < Tuning.CirclerOrbitRadius * 1.8f)
            {
                _dartTimer = Tuning.CirclerDartInterval + Random.Range(-1f, 1f);
                EnterPhase(Phase.Windup, Tuning.CirclerHoverTime);
                return Vector3.zero;
            }

            Vector3 tangent = Vector3.Cross(Vector3.up, toDir) * _orbitSign;
            float radial = Mathf.Clamp((distance - Tuning.CirclerOrbitRadius) / 3f, -1f, 1f);
            return (tangent + toDir * radial).normalized * Tuning.CirclerSpeed;
        }

        void EnterPhase(Phase phase, float duration)
        {
            _phase = phase;
            _phaseTimer = duration;
        }

        void UpdateFlash()
        {
            _flash = Mathf.MoveTowards(_flash, 0f, Time.deltaTime * 6f);
            float windupGlow = _phase == Phase.Windup ? 0.5f + 0.5f * Mathf.Sin(_age * 30f) : 0f;
            if (_materials == null) return;
            for (int i = 0; i < _materials.Length; i++)
                _materials[i].SetColor("_BaseColor", Color.Lerp(_baseColors[i], Color.white, Mathf.Max(_flash, windupGlow * 0.6f)));
        }

        /// <summary>
        /// One Sphere hit, given the arrow's ray. If the ray passes through the weak spot the creature is
        /// knocked down for a moment. Either way it counts as one hit; the last hit shatters it.
        /// </summary>
        public void Hit(Vector3 rayOrigin, Vector3 rayDirection)
        {
            _hits++;
            _flash = 1f;
            if (_hits >= _maxHits)
            {
                Shatter();
                return;
            }

            Vector3 toSpot = _weakSpot.position - rayOrigin;
            float along = Vector3.Dot(toSpot, rayDirection);
            bool crit = along > 0f && (toSpot - rayDirection * along).magnitude <= _weakSpotRadius;
            if (crit)
            {
                LastCritTime = Time.time;
                _stunDuration = Upgrades.StunTime * (_kind == CreatureKind.Boss ? Tuning.BossStunFactor : 1f);
                _stunTimer = _stunDuration;
                _knockDirection = new Vector3(rayDirection.x, 0f, rayDirection.z).normalized;
                _attackCooldown = Mathf.Max(_attackCooldown, 0.5f);
                Stats.Log($"КРИТ: {_kind} відсахнувся");
                Vfx.CritBurst(_weakSpot.position, rayDirection);
            }
            else
            {
                // Where the arrow met the body: the point of its path nearest the body's centre, on the near side.
                Vector3 center = _body.position;
                float alongBody = Vector3.Dot(center - rayOrigin, rayDirection);
                Vector3 point = rayOrigin + rayDirection * alongBody - rayDirection * 0.35f;
                Vfx.HitBurst(point, rayDirection, _glow);
            }
            _jolt = Tuning.HitJoltTime;
        }

        void Shatter(int echoMultiplier = 1, bool silent = false)
        {
            if (!silent) PlayerStress.Add(Tuning.StressPerKill);
            Vector3 center = transform.position + Vector3.up * _body.localPosition.y;
            for (int i = 0; i < 10; i++)
            {
                var shard = Mats.Prim(PrimitiveType.Cube, center + Random.insideUnitSphere * 0.5f,
                    Vector3.one * Random.Range(0.08f, 0.2f), _shardMaterial);
                shard.transform.rotation = Random.rotation;
                var rb = shard.AddComponent<Rigidbody>();
                rb.AddForce(Random.insideUnitSphere * 6f + Vector3.up * 3f, ForceMode.Impulse);
                rb.AddTorque(Random.insideUnitSphere * 10f, ForceMode.Impulse);
                Destroy(shard, 2.5f);
            }
            if (_kind == CreatureKind.Boss)
            {
                // The guardian falls: a big shockwave, a great Echo orb, and its vortex dies down.
                Vfx.Shockwave(transform.position, Tuning.BossSlamRadius * 1.5f);
                EchoOrb.Spawn(center, Tuning.BossEcho);
                EchoPillar.OnBossKilled(center);
                Stats.Log($"Вартовий вихору розбитий! Ехо: {Tuning.BossEcho}");
            }
            else
            {
                EchoOrb.Spawn(center, DayNight.EchoPerKill * echoMultiplier);
                EchoPillar.OnKill(center); // a column of light: shadows nearby are drawn to it
            }
            // Sphere charges, a little beside the Echo: the boss always, the others pseudo-randomly.
            if (_kind == CreatureKind.Boss || AmmoDrop.Draw())
                AmmoDrop.Spawn(center + transform.right * 0.9f, AmmoFor(_kind));
            Stats.CreaturesKilled++;
            Stats.Log($"Істота розбита ({_kind}) — лишилося Ехо");
            Destroy(gameObject);
        }

        /// <summary>Charges a kill may leave: a little less than the hits it takes, so a careful hunter
        /// (weak-spot hits) comes out ahead and a sloppy one does not.</summary>
        static int AmmoFor(CreatureKind kind)
        {
            switch (kind)
            {
                case CreatureKind.Lunger: return Tuning.LungerAmmo;
                case CreatureKind.Circler: return Tuning.CirclerAmmo;
                case CreatureKind.Crawler: return Tuning.CrawlerAmmo;
                case CreatureKind.Boss: return Tuning.BossAmmo;
                default: return Tuning.StalkerAmmo;
            }
        }
    }
}
