// PROTOTYPE - NOT FOR PRODUCTION
// Question: Does "noise -> shadow fear -> creature" create a tense choice between sneaking and hunting?
// Date: 2026-12-03

using UnityEngine;

namespace Ech0Prototype
{
    /// <summary>The counters that answer the hypothesis, plus a timestamped event log in the Console.</summary>
    public static class Stats
    {
        public static int SneakedPast;
        public static int ShadowsFrightened;
        public static int CreaturesKilled;
        public static int CreaturesLost;
        public static int EchoCollected;
        public static int EchoSpent;
        public static int ShotsFired;
        public static int Deaths;
        public static float RunStart;

        /// <summary>Seconds since the run started.</summary>
        public static float Elapsed => Time.time - RunStart;

        /// <summary>Zeroes every counter and restarts the run clock.</summary>
        public static void Reset()
        {
            SneakedPast = ShadowsFrightened = CreaturesKilled = CreaturesLost = 0;
            EchoCollected = EchoSpent = ShotsFired = Deaths = 0;
            RunStart = Time.time;
            Log("Забіг почався");
        }

        /// <summary>Writes one event to the Console with the run time.</summary>
        public static void Log(string message)
        {
            Debug.Log($"[ECH0 {Elapsed:0.0}s] {message}");
        }

        /// <summary>The run summary, also used by the finish screen.</summary>
        public static string Summary()
        {
            bool sneaked = SneakedPast > 0;
            bool hunted = ShadowsFrightened > 0;
            string verdict = sneaked && hunted
                ? "і крався, і полював — обидва вибори з'явилися"
                : sneaked ? "лише крався (полювання не спокусило)"
                : hunted ? "лише шумів (тиша не мала цінності)"
                : "жодного вибору не зроблено";
            return $"Час: {Elapsed:0}s\n" +
                   $"Прокачка: здоров'я {Upgrades.Level(UpgradeKind.Health)}, витривалість {Upgrades.Level(UpgradeKind.Stamina)}, " +
                   $"сфера {Upgrades.Level(UpgradeKind.Sphere)}, тиша {Upgrades.Level(UpgradeKind.Quiet)}\n" +
                   $"Розколів закрито: {YellowCrack.SealedCount}/{YellowCrack.Total}\n" +
                   $"Тіней обійдено тихо: {SneakedPast}\n" +
                   $"Тіней злякано: {ShadowsFrightened}\n" +
                   $"Істот знищено: {CreaturesKilled} (відстали: {CreaturesLost})\n" +
                   $"Ехо зібрано: {EchoCollected} (витрачено {EchoSpent})\n" +
                   $"Пострілів: {ShotsFired}\n" +
                   $"Смертей: {Deaths}\n" +
                   $"Сигнал гіпотези: {verdict}";
        }
    }
}
