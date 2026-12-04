// PROTOTYPE - NOT FOR PRODUCTION
// Question: Do quiet rewards (secret passages, hidden artifacts, invisibility) make the player choose silence to explore and noise only deliberately?
// Date: 2026-12-04

using System.Collections.Generic;
using UnityEngine;

namespace Ech0Prototype
{
    /// <summary>
    /// The clock and the day/night cycle (game-concept: by day the world is neutral, by night nightmares
    /// and more creatures, a higher risk for a bigger reward). Drives the light, fog and street lamps,
    /// and tells the rest of the game how much "night" it is: 0 = full day, 1 = full night.
    /// </summary>
    public class DayNight : MonoBehaviour
    {
        static readonly Color DayAmbient = new Color(0.42f, 0.43f, 0.46f);
        static readonly Color NightAmbient = new Color(0.06f, 0.07f, 0.1f);
        static readonly Color DayFog = new Color(0.42f, 0.44f, 0.47f);   // a washed-out, faded city
        static readonly Color NightFog = new Color(0.03f, 0.035f, 0.05f);
        static readonly Color SunColor = new Color(1f, 0.93f, 0.82f);
        static readonly Color MoonColor = new Color(0.6f, 0.7f, 1f);

        public static DayNight Instance { get; private set; }

        /// <summary>Time of day in hours, 0..24.</summary>
        public float Hour { get; private set; } = Tuning.StartHour;
        /// <summary>0 = full day, 1 = full night, in between at dusk and dawn.</summary>
        public float Night { get; private set; }

        Light _sky;
        List<Light> _lamps;
        float[] _lampIntensity;
        string _lastPhase;

        /// <summary>How many roamers walk the streets right now.</summary>
        public static int RoamerTarget =>
            Instance == null ? Tuning.RoamersDay : Mathf.RoundToInt(Mathf.Lerp(Tuning.RoamersDay, Tuning.RoamersNight, Instance.Night));

        /// <summary>Multiplier on every creature's speed: faster at night.</summary>
        public static float CreatureSpeedFactor => 1f + (Instance == null ? 0f : Instance.Night * Tuning.NightCreatureSpeedBonus);

        /// <summary>Echo a shattered creature leaves: more at night.</summary>
        public static int EchoPerKill => Instance != null && Instance.Night >= 0.5f ? Tuning.EchoPerKillNight : Tuning.EchoPerKillDay;

        /// <summary>Called by the bootstrap with the sun/moon light and the street lamps.</summary>
        public void Init(Light sky, List<Light> lamps)
        {
            Instance = this;
            _sky = sky;
            _lamps = lamps;
            _lampIntensity = new float[lamps.Count];
            for (int i = 0; i < lamps.Count; i++) _lampIntensity[i] = lamps[i].intensity;
            Apply();
            _lastPhase = PhaseName;
        }

        /// <summary>The phase name for the HUD.</summary>
        public string PhaseName
        {
            get
            {
                if (Night >= 0.99f) return "Ніч";
                if (Night <= 0.01f) return "День";
                return Hour > 12f ? "Сутінки" : "Світанок";
            }
        }

        /// <summary>The clock as HH:MM.</summary>
        public string ClockText
        {
            get
            {
                int minutes = Mathf.FloorToInt(Hour * 60f) % (24 * 60);
                return $"{minutes / 60:00}:{minutes % 60:00}";
            }
        }

        /// <summary>True from dusk until dawn: the hours a hero can sleep through at a station.</summary>
        public bool CanSleep => Hour >= Tuning.DuskStartHour || Hour < Tuning.DawnEndHour - 1f;

        /// <summary>Sleeping at a station: the night passes, the hero wakes in the morning.</summary>
        public void SleepUntilMorning()
        {
            Hour = Tuning.WakeHour;
            Apply();
            Stats.Log($"Проспав ніч на станції. Ранок, {ClockText}");
            _lastPhase = PhaseName;
        }

        /// <summary>A new run starts at the start hour.</summary>
        public void ResetClock()
        {
            Hour = Tuning.StartHour;
            Apply();
            _lastPhase = PhaseName;
        }

        void Update()
        {
            Hour += Time.deltaTime * 24f / Tuning.DayLengthSeconds;
            if (Hour >= 24f) Hour -= 24f;
            Apply();

            string phase = PhaseName;
            if (phase != _lastPhase)
            {
                _lastPhase = phase;
                switch (phase)
                {
                    case "Сутінки": Stats.Log($"{ClockText} — сутеніє. Ліхтарі вмикаються"); break;
                    case "Ніч": Stats.Log($"{ClockText} — настала ніч. Кошмари сильнішають, Ехо вдвічі цінніше"); break;
                    case "Світанок": Stats.Log($"{ClockText} — світає"); break;
                    default: Stats.Log($"{ClockText} — день. Місто затихло"); break;
                }
            }
        }

        void Apply()
        {
            Night = NightAmount(Hour);
            float n = Night;
            RenderSettings.ambientLight = Color.Lerp(DayAmbient, NightAmbient, n);
            RenderSettings.fogColor = Color.Lerp(DayFog, NightFog, n);
            RenderSettings.fogDensity = Mathf.Lerp(Tuning.DayFogDensity, Tuning.NightFogDensity, n);
            if (_sky != null)
            {
                _sky.color = Color.Lerp(SunColor, MoonColor, n);
                _sky.intensity = Mathf.Lerp(Tuning.SunIntensity, Tuning.MoonIntensity, n);
            }
            if (_lamps != null)
                for (int i = 0; i < _lamps.Count; i++)
                    if (_lamps[i] != null) _lamps[i].intensity = _lampIntensity[i] * Mathf.SmoothStep(0f, 1f, n);
            var cam = Camera.main;
            if (cam != null) cam.backgroundColor = RenderSettings.fogColor;
        }

        /// <summary>0 by day, 1 by night, smooth ramps at dusk (19-21) and dawn (5-7).</summary>
        static float NightAmount(float hour)
        {
            if (hour >= Tuning.NightStartHour || hour < Tuning.NightEndHour) return 1f;
            if (hour >= Tuning.DuskStartHour)
                return Mathf.SmoothStep(0f, 1f, (hour - Tuning.DuskStartHour) / (Tuning.NightStartHour - Tuning.DuskStartHour));
            if (hour < Tuning.DawnEndHour)
                return 1f - Mathf.SmoothStep(0f, 1f, (hour - Tuning.NightEndHour) / (Tuning.DawnEndHour - Tuning.NightEndHour));
            return 0f;
        }
    }
}
