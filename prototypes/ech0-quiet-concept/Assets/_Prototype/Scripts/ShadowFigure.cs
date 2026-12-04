// PROTOTYPE - NOT FOR PRODUCTION
// Question: Do quiet rewards (secret passages, hidden artifacts, invisibility) make the player choose silence to explore and noise only deliberately?
// Date: 2026-12-04

using UnityEngine;

namespace Ech0Prototype
{
    /// <summary>
    /// A wandering human shadow, one of a small group (ShadowGroup). Noise and the player's closeness
    /// raise its fear; full fear makes it tremble and give birth to a creature, and passes fear on to
    /// the rest of its group.
    /// Colour shows the state: near-black calm, violet alert, red panic.
    /// </summary>
    public class ShadowFigure : MonoBehaviour
    {
        enum State { Wandering, Panicking, Gone }

        static readonly Color CalmColor = new Color(0.02f, 0.02f, 0.03f);
        static readonly Color AlertColor = new Color(0.35f, 0.05f, 0.45f);
        static readonly Color PanicColor = new Color(0.9f, 0.08f, 0.08f);

        State _state = State.Wandering;
        float _fear;
        float _timer;
        FearCause _lastCause = FearCause.Step;
        Vector3 _home;
        Vector3 _target;
        Renderer _renderer;
        Material _material;
        bool _inEncounter;
        bool _scaredDuringEncounter;
        ShadowGroup _group;
        float _alarmTimer = -1f;   // counting down to fear passed on by a panicking group member
        float _alarmAmount;
        FearCause _alarmCause;

        public bool IsWandering => _state == State.Wandering;
        public bool IsGone => _state == State.Gone;

        /// <summary>Called by the bootstrap with the shadow's body renderer and the group it walks with.</summary>
        public void Init(Renderer body, ShadowGroup group)
        {
            _group = group;
            group.Members.Add(this);
            _renderer = body;
            _material = body.material;
            _home = transform.position;
            PickTarget();
        }

        void OnEnable() { NoiseBus.Emitted += OnNoise; }
        void OnDisable() { NoiseBus.Emitted -= OnNoise; }

        /// <summary>Invisibility switched on: every shadow this close forgets its fear, a panicking one
        /// included (no creature is born from it). Returns how many were calmed.</summary>
        public static int CalmAround(Vector3 point, float radius)
        {
            int n = 0;
            foreach (var s in Object.FindObjectsByType<ShadowFigure>(FindObjectsSortMode.None))
            {
                if (s._state == State.Gone) continue;
                Vector3 d = s.transform.position - point;
                d.y = 0f;
                if (d.magnitude > radius) continue;
                bool had = s._fear > 0.01f || s._state == State.Panicking || s._alarmTimer >= 0f;
                s._fear = 0f;
                s._alarmTimer = -1f;
                if (s._state == State.Panicking)
                {
                    s._state = State.Wandering;
                    s.transform.position = s._home;
                }
                s._material.SetColor("_BaseColor", CalmColor);
                if (had) n++;
            }
            return n;
        }

        void OnNoise(Vector3 position, float radius, float strength, FearCause cause)
        {
            if (_state != State.Wandering) return;
            // Invisible: steps and running go unnoticed (a shot still does not).
            var player = PlayerController.Instance;
            if (player != null && player.Invisible && (cause == FearCause.Step || cause == FearCause.Sprint)) return;
            Vector3 d = position - transform.position;
            d.y = 0f;
            float distance = d.magnitude;
            if (distance > radius) return;
            AddFear(strength * (1f - distance / radius), cause);
        }

        /// <summary>A group member panicked: this shadow gets a jolt of the same fear after a short delay.</summary>
        public void Alarm(float amount, FearCause cause, float delay)
        {
            // Alarms add up: in a chain of panics a shadow can be jolted more than once.
            _alarmAmount = _alarmTimer >= 0f ? _alarmAmount + amount : amount;
            _alarmCause = cause;
            _alarmTimer = _alarmTimer >= 0f ? Mathf.Min(_alarmTimer, delay) : delay;
        }

        void AddFear(float amount, FearCause cause)
        {
            if (amount <= 0f) return;
            _fear += amount * YellowCrack.FearFactor(transform.position) * PlayerStress.FearFactor; // calmer near a sealed crack's light, jumpier near a stressed hero
            _lastCause = cause;
            if (_fear >= 1f) StartPanic();
        }

        void Update()
        {
            var player = PlayerController.Instance;
            if (player == null) return;
            _group.Tick();

            if (_alarmTimer >= 0f)
            {
                _alarmTimer -= Time.deltaTime;
                if (_alarmTimer < 0f && _state == State.Wandering) AddFear(_alarmAmount, _alarmCause);
            }

            switch (_state)
            {
                case State.Gone:
                    _timer -= Time.deltaTime;
                    if (_timer <= 0f) Reappear(player.transform.position);
                    return;

                case State.Panicking:
                    _timer -= Time.deltaTime;
                    transform.position = _home + new Vector3(Random.Range(-0.06f, 0.06f), 0f, Random.Range(-0.06f, 0.06f));
                    _material.SetColor("_BaseColor", Random.value > 0.5f ? PanicColor : CalmColor);
                    if (_timer <= 0f) BirthCreature();
                    break;

                case State.Wandering:
                    _fear = Mathf.Max(0f, _fear - Tuning.ShadowFearDecay * Time.deltaTime);
                    if (!player.Finished) FeelPresence(player);
                    if (_state == State.Wandering && PlayerStress.Touches(transform.position))
                        AddFear(Tuning.StressZoneFearRate * Time.deltaTime, FearCause.Presence); // the stressed hero's zone alarms it
                    if (_state != State.Wandering) break;
                    float alert = Mathf.InverseLerp(0f, Tuning.ShadowAlertThreshold, _fear);
                    _material.SetColor("_BaseColor", Color.Lerp(CalmColor, AlertColor, alert));
                    if (_fear < Tuning.ShadowAlertThreshold) Wander();
                    break;
            }

            FacePlayer(player.transform.position);
            if (!player.Finished) TrackEncounter(player.transform.position);
        }

        /// <summary>Being close frightens a shadow even in silence; the closer, the faster.</summary>
        void FeelPresence(PlayerController player)
        {
            if (player.Invisible) return; // walk right through it: it does not feel you
            Vector3 d = player.transform.position - transform.position;
            d.y = 0f;
            float distance = d.magnitude;
            if (distance > Tuning.ShadowPresenceRadius) return;
            float closeness = 1f - distance / Tuning.ShadowPresenceRadius;
            float factor = player.IsMoving ? 1f : Tuning.ShadowPresenceStillFactor;
            // The decay above is undone first, so presence is a net gain at any distance inside the radius.
            AddFear((Tuning.ShadowPresenceFearRate * closeness * factor + Tuning.ShadowFearDecay) * Time.deltaTime, FearCause.Presence);
        }

        void Wander()
        {
            Vector3 to = _target - transform.position;
            to.y = 0f;
            if (to.magnitude < 0.3f)
            {
                PickTarget();
                return;
            }
            // Drawn to an Echo pillar, the group hurries; otherwise it strolls.
            float speed = _group.Attracted ? Tuning.ShadowAttractSpeed * 1.3f : Tuning.ShadowWanderSpeed;
            transform.position += to.normalized * speed * Time.deltaTime;
            if (_group.Attracted && (_target - _group.Anchor).magnitude > Tuning.ShadowGroupSpread * 1.5f) PickTarget();
            _home = transform.position;
        }

        void PickTarget()
        {
            // Drift around the group's anchor, staying on the streets (shadows may still slide through a wall corner: they are shadows).
            var p = _group.PointNearAnchor();
            _target = new Vector3(p.x, transform.position.y, p.z);
        }

        void FacePlayer(Vector3 playerPosition)
        {
            Vector3 look = playerPosition - transform.position;
            look.y = 0f;
            if (look.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(-look);
        }

        void TrackEncounter(Vector3 playerPosition)
        {
            if (_state == State.Gone) return;
            float distance = Vector3.Distance(playerPosition, transform.position);
            if (!_inEncounter && distance < Tuning.EncounterEnterDistance)
            {
                _inEncounter = true;
                _scaredDuringEncounter = false;
            }
            else if (_inEncounter && distance > Tuning.EncounterExitDistance)
            {
                _inEncounter = false;
                if (!_scaredDuringEncounter)
                {
                    Stats.SneakedPast++;
                    Stats.Log("Тінь обійдено тихо");
                }
            }
        }

        void StartPanic()
        {
            _state = State.Panicking;
            _timer = Tuning.ShadowPanicTime;
            _scaredDuringEncounter = true;
            _inEncounter = false;
            Stats.ShadowsFrightened++;
            Stats.Log($"Тінь злякалася ({CauseName(_lastCause)})");
            _group.SpreadPanic(this, _lastCause);
        }

        void BirthCreature()
        {
            Creature.Spawn(_home, Creature.KindFor(_lastCause));

            // Sometimes the fear is too big for one nightmare: a second one climbs out beside it
            // (more often at night). Its kind is drawn separately.
            float night = DayNight.Instance != null ? DayNight.Instance.Night : 0f;
            if (Random.value < Mathf.Lerp(Tuning.TwinBirthChanceDay, Tuning.TwinBirthChanceNight, night))
            {
                Vector3 beside = _home;
                for (int i = 0; i < 8; i++)
                {
                    Vector2 offset = Random.insideUnitCircle.normalized * Tuning.TwinBirthOffset;
                    var candidate = _home + new Vector3(offset.x, 0f, offset.y);
                    if (CityLayout.IsOnStreet(candidate, 1f)) { beside = candidate; break; }
                }
                Creature.Spawn(beside, Creature.KindFor(_lastCause));
                Stats.Log("Із цієї тіні вилізло двоє");
            }
            _state = State.Gone;
            _timer = Tuning.ShadowRespawnDelay;
            _renderer.enabled = false;
        }

        void Reappear(Vector3 playerPosition)
        {
            if (!_group.TryRejoinPoint(playerPosition, out var point))
            {
                _timer = 3f; // the player stands by the group: try again a bit later
                return;
            }
            transform.position = point;
            _alarmTimer = -1f;
            _home = transform.position;
            _fear = 0f;
            _state = State.Wandering;
            _renderer.enabled = true;
            PickTarget();
        }

        static string CauseName(FearCause cause)
        {
            switch (cause)
            {
                case FearCause.Sprint: return "біг";
                case FearCause.Shot: return "постріл";
                case FearCause.Presence: return "підійшов надто близько";
                default: return "крок поруч";
            }
        }
    }
}
