// PROTOTYPE - NOT FOR PRODUCTION
// Question: Do quiet rewards (secret passages, hidden artifacts, invisibility) make the player choose silence to explore and noise only deliberately?
// Date: 2026-12-04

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
        // Prototype 2
        public static int SprintStarts;
        public static int InvisibilityUses;
        public static int Takedowns;
        public static float MaxStress;
        public static int CrowdCalled;
        public static int NotesRead;
        public static int InteriorsEntered;
        public static int ArtifactsFound;
        public static int TunnelTrips;
        public static bool RoofReached;

        /// <summary>Seconds since the run started.</summary>
        public static float Elapsed => Time.time - RunStart;

        /// <summary>Zeroes every counter and restarts the run clock.</summary>
        public static void Reset()
        {
            SneakedPast = ShadowsFrightened = CreaturesKilled = CreaturesLost = 0;
            EchoCollected = EchoSpent = ShotsFired = Deaths = 0;
            SprintStarts = InvisibilityUses = CrowdCalled = NotesRead = InteriorsEntered = ArtifactsFound = TunnelTrips = 0;
            Takedowns = 0;
            MaxStress = 0f;
            RoofReached = false;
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
            // Prototype 2: in 15 minutes, 3+ notes or interiors, 3+ shadows passed quietly, noise at least once.
            bool explored = NotesRead + InteriorsEntered >= 3;
            bool quiet = SneakedPast >= 3;
            bool noisy = ShotsFired + SprintStarts > 0;
            string verdict = explored && quiet && noisy ? "досліджував, крався і свідомо шумів — гіпотеза тримається"
                : !quiet && noisy ? "шумів, але не крався (тихі нагороди не потягнули)"
                : quiet && !noisy ? "лише тиша (шум не мав сенсу)"
                : !explored ? "мало дослідження (менше 3 записок чи інтер'єрів)"
                : "ще немає сигналу";
            return $"Час: {Elapsed:0}s ({Elapsed / 60f:0.0} хв, ціль — 15)\n" +
                   $"Записки: {NotesRead}/{Note.Total}   Інтер'єри: {InteriorsEntered}/{QuietWorld.InteriorCount}   Дах: {(RoofReached ? "так" : "ні")}   Тунель: {TunnelTrips}\n" +
                   $"Ключі таємної кінцівки: {ArtifactsFound}/{HiddenArtifact.Total}   Невидимість: {InvisibilityUses} раз\n" +
                   $"Шум: пострілів {ShotsFired}, ривків бігом {SprintStarts}, покликано блукачів {CrowdCalled}\n" +
                   $"Прокачка: здоров'я {Upgrades.Level(UpgradeKind.Health)}, витривалість {Upgrades.Level(UpgradeKind.Stamina)}, " +
                   $"сфера {Upgrades.Level(UpgradeKind.Sphere)}, тиша {Upgrades.Level(UpgradeKind.Quiet)}\n" +
                   $"Розколів закрито: {YellowCrack.SealedCount}/{YellowCrack.Total}\n" +
                   $"Тіней обійдено тихо: {SneakedPast}\n" +
                   $"Тіней злякано: {ShadowsFrightened}   Тихих вбивств: {Takedowns}   Найвищий стрес: {MaxStress * 100f:0}%\n" +
                   $"Істот знищено: {CreaturesKilled} (відстали: {CreaturesLost})\n" +
                   $"Ехо зібрано: {EchoCollected} (витрачено {EchoSpent})\n" +
                   $"Пострілів: {ShotsFired}\n" +
                   $"Смертей: {Deaths}\n" +
                   $"Сигнал гіпотези: {verdict}";
        }
    }
}
