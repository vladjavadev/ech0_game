// PROTOTYPE - NOT FOR PRODUCTION
// Question: Do quiet rewards (secret passages, hidden artifacts, invisibility) make the player choose silence to explore and noise only deliberately?
// Date: 2026-12-04

using UnityEngine;
using UnityEngine.InputSystem;

namespace Ech0Prototype
{
    /// <summary>First-person movement and look. Walking is quiet, sprinting is loud.</summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        public static PlayerController Instance { get; private set; }

        public Transform CameraTransform { get; private set; }
        public float Health { get; private set; }
        public bool IsSprinting { get; private set; }
        public bool IsMoving { get; private set; }
        public bool Finished { get; set; }
        public float LastDamageTime { get; private set; } = -10f;
        /// <summary>Frame in which the cursor got locked; that click must not fire.</summary>
        public int LockFrame { get; private set; } = -1;
        public CharacterController Controller => _cc;
        public float Stamina { get; private set; } = Tuning.StaminaMax;
        public bool Exhausted { get; private set; }
        /// <summary>True while the hero is down in the metro hall (safe, out of the district).</summary>
        public bool Underground { get; set; }
        /// <summary>Time of the last stairs trip or respawn, for the HUD's fade.</summary>
        public float LastTeleportTime { get; private set; } = -10f;
        /// <summary>Seconds of invisibility left, from hidden artifacts. Drains only while invisible.</summary>
        public float InvisibilitySeconds { get; set; }
        /// <summary>Q is on: creatures neither see nor hear the hero, shadows do not feel them.</summary>
        public bool Invisible { get; private set; }

        CharacterController _cc;
        float _pitch;
        float _verticalVelocity;
        float _stepTimer;
        float _staminaDelay;
        Vector3 _startPosition;
        Quaternion _startRotation;
        Vector3 _spawnPosition;   // the metro hall, where the run starts
        Quaternion _spawnRotation;

        /// <summary>Called once by the bootstrap after the camera is created.</summary>
        public void Init(Transform cameraTransform)
        {
            CameraTransform = cameraTransform;
        }

        void Awake()
        {
            Instance = this;
            _cc = GetComponent<CharacterController>();
            Health = Upgrades.MaxHealth;
            _spawnPosition = _startPosition = transform.position;
            _spawnRotation = _startRotation = transform.rotation;
        }

        /// <summary>Makes a metro station the place the player comes back to after dying.</summary>
        public void SetCheckpoint(Vector3 position)
        {
            _spawnPosition = position;
            _spawnRotation = transform.rotation;
        }

        /// <summary>Inside a metro station: health and breath come back.</summary>
        public void RestAtStation()
        {
            RefillSphere();
            Health = Upgrades.MaxHealth;
            Stamina = Upgrades.StaminaMax;
            Exhausted = false;
        }

        void Start()
        {
            LockCursor();
        }

        void Update()
        {
            if (GameInput.EscapePressed)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            if (GameInput.ClickPressed && Cursor.lockState != CursorLockMode.Locked)
                LockCursor();

            if (Finished)
            {
                if (GameInput.RestartPressed) RestartRun();
                return;
            }

            // Look
            if (GameInput.Looking && YellowCrack.Active == null) // the mouse (or right thumb) steers the crack's ring instead
            {
                Vector2 delta = GameInput.LookDegrees;
                transform.Rotate(0f, delta.x, 0f);
                _pitch = Mathf.Clamp(_pitch - delta.y, -85f, 85f);
                CameraTransform.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
            }

            // Move
            Vector2 input = GameInput.Move;
            bool moving = input.sqrMagnitude > 0.01f;
            IsMoving = moving;
            bool wasSprinting = IsSprinting;
            IsSprinting = moving && GameInput.SprintHeld && !Exhausted && Stamina > 0f;
            if (IsSprinting && !wasSprinting) Stats.SprintStarts++;

            // Silent takedown: E behind a creature that has not noticed you.
            var takedown = Creature.TakedownTarget(this);
            if (takedown != null && GameInput.UsePressed) takedown.Takedown();

            // Invisibility from hidden artifacts: Q switches it on and off; the pool drains only while on.
            if (GameInput.InvisibilityPressed)
            {
                if (Invisible) SetInvisible(false);
                else if (InvisibilitySeconds > 0f && !Underground) SetInvisible(true);
            }
            if (Invisible && (Underground || Finished)) SetInvisible(false); // the metro is safe anyway: keep the seconds
            if (Invisible)
            {
                InvisibilitySeconds = Mathf.Max(0f, InvisibilitySeconds - Time.deltaTime);
                if (InvisibilitySeconds <= 0f) SetInvisible(false);
            }
            UpdateStamina();
            float speed = IsSprinting ? Tuning.SprintSpeed : Exhausted ? Tuning.ExhaustedWalkSpeed : Tuning.WalkSpeed;
            Vector3 move = transform.TransformDirection(new Vector3(input.x, 0f, input.y).normalized) * speed;

            if (_cc.isGrounded && _verticalVelocity < 0f) _verticalVelocity = -2f;
            // Jump (quiet): up the crate stairs to the roofs
            if (_cc.isGrounded && GameInput.JumpPressed && YellowCrack.Active == null)
                _verticalVelocity = Mathf.Sqrt(2f * Tuning.JumpHeight * -Tuning.Gravity);
            _verticalVelocity += Tuning.Gravity * Time.deltaTime;
            move.y = _verticalVelocity;
            _cc.Move(move * Time.deltaTime);

            // Footstep noise
            if (moving)
            {
                _stepTimer -= Time.deltaTime;
                if (_stepTimer <= 0f)
                {
                    _stepTimer = Tuning.StepInterval;
                    if (IsSprinting) NoiseBus.Emit(transform.position, Tuning.SprintNoiseRadius * Upgrades.StepNoiseFactor, Tuning.SprintNoiseStrength, FearCause.Sprint);
                    else NoiseBus.Emit(transform.position, Tuning.WalkNoiseRadius * Upgrades.StepNoiseFactor, Tuning.WalkNoiseStrength, FearCause.Step);
                }
            }
            else
            {
                _stepTimer = 0f;
            }
        }

        void UpdateStamina()
        {
            if (IsSprinting)
            {
                Stamina -= Time.deltaTime;
                _staminaDelay = Tuning.StaminaRegenDelay;
                if (Stamina <= 0f)
                {
                    Stamina = 0f;
                    Exhausted = true;
                    Stats.Log("Задишка — бігти більше не можна");
                }
                return;
            }
            _staminaDelay -= Time.deltaTime;
            if (_staminaDelay <= 0f) Stamina = Mathf.Min(Upgrades.StaminaMax, Stamina + Upgrades.StaminaRegen * Time.deltaTime);
            if (Exhausted && Stamina >= Tuning.ExhaustedRecoverLevel) Exhausted = false;
        }

        /// <summary>Takes damage from a creature; dying respawns at the last checkpoint.</summary>
        public void TakeDamage(float amount)
        {
            if (Finished) return;
            amount *= Tuning.CreatureDamageMultiplier;
            PlayerStress.Add(Tuning.StressPerHit);
            Health -= amount;
            LastDamageTime = Time.time;
            Stats.Log($"Удар істоти: -{amount}, здоров'я {Health}");
            if (Health <= 0f)
            {
                Stats.Deaths++;
                Stats.Log("СМЕРТЬ — повернення на останню контрольну точку");
                Respawn();
            }
        }

        /// <summary>Restores health, capped at the maximum.</summary>
        public void Heal(float amount)
        {
            Health = Mathf.Min(Upgrades.MaxHealth, Health + amount);
        }

        /// <summary>Moves the hero at once (stairs into or out of the metro, respawn), looking straight ahead.</summary>
        public void Teleport(Vector3 position, Quaternion rotation)
        {
            _cc.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            _cc.enabled = true;
            _pitch = 0f;
            CameraTransform.localRotation = Quaternion.identity;
            _verticalVelocity = 0f;
            LastTeleportTime = Time.time;
        }

        /// <summary>Just the black fade, with no move (falling asleep).</summary>
        public void Blink() { LastTeleportTime = Time.time; }

        void Respawn()
        {
            Creature.DespawnAll();
            Underground = true; // the start and the respawn point are down in the metro hall
            Teleport(_spawnPosition, _spawnRotation);
            RefillSphere();
            Health = Upgrades.MaxHealth;
            Stamina = Upgrades.StaminaMax;
            Exhausted = false;
        }

        void SetInvisible(bool on)
        {
            if (on == Invisible) return;
            Invisible = on;
            if (!on)
            {
                Stats.Log($"Невидимість вимкнено (лишилося {InvisibilitySeconds:0.0} с)");
                return;
            }
            Stats.InvisibilityUses++;
            int calmed = ShadowFigure.CalmAround(transform.position, Tuning.InvisibilityCalmRadius);
            Stats.Log($"Невидимість увімкнено ({InvisibilitySeconds:0.0} с), заспокоєно тіней: {calmed}");
        }

        void RefillSphere()
        {
            var weapon = GetComponent<SphereWeapon>();
            if (weapon != null) weapon.Refill();
        }

        void RestartRun()
        {
            _spawnPosition = _startPosition;
            _spawnRotation = _startRotation;
            Respawn();
            Upgrades.Reset();
            var weapon = GetComponent<SphereWeapon>();
            if (weapon != null) weapon.ResetCharges();
            AmmoDrop.ResetDeck();
            var stress = GetComponent<PlayerStress>();
            if (stress != null) stress.ResetStress();
            SetInvisible(false);
            InvisibilitySeconds = 0f;
            if (DayNight.Instance != null) DayNight.Instance.ResetClock();
            Finished = false;
            Stats.Reset();
        }

        void LockCursor()
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            LockFrame = Time.frameCount;
        }
    }
}
