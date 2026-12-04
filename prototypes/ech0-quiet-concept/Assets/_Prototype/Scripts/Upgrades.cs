// PROTOTYPE - NOT FOR PRODUCTION
// Question: Do quiet rewards (secret passages, hidden artifacts, invisibility) make the player choose silence to explore and noise only deliberately?
// Date: 2026-12-04

namespace Ech0Prototype
{
    /// <summary>What Echo can be spent on at the base station.</summary>
    public enum UpgradeKind { Health, Stamina, Sphere, Quiet }

    /// <summary>
    /// The Echo wallet and the hero's upgrades. Echo is earned from shattered creatures and spent at the
    /// base station; upgrades are kept through deaths and reset only by a new run (R).
    /// Every value the game reads from here is the Tuning base plus the bought levels.
    /// </summary>
    public static class Upgrades
    {
        static readonly int[] Levels = new int[4];

        /// <summary>Echo carried and not spent yet.</summary>
        public static int Echo;

        public static int Level(UpgradeKind kind) => Levels[(int)kind];
        public static bool IsMaxed(UpgradeKind kind) => Level(kind) >= Tuning.UpgradeMaxLevel;
        public static int Cost(UpgradeKind kind) => Tuning.UpgradeBaseCost + Level(kind) * Tuning.UpgradeCostStep;

        /// <summary>Buys the next level if there is one and Echo is enough. Returns whether it was bought.</summary>
        public static bool TryBuy(UpgradeKind kind)
        {
            int price = Cost(kind);
            if (IsMaxed(kind) || Echo < price) return false;
            Echo -= price;
            Levels[(int)kind]++;
            Stats.EchoSpent += price;
            Stats.Log($"Прокачка: {Name(kind)} → рівень {Level(kind)} (Ехо лишилось {Echo})");
            return true;
        }

        /// <summary>A new run: no Echo, no upgrades.</summary>
        public static void Reset()
        {
            Echo = 0;
            for (int i = 0; i < Levels.Length; i++) Levels[i] = 0;
        }

        public static string Name(UpgradeKind kind)
        {
            switch (kind)
            {
                case UpgradeKind.Health: return "Здоров'я";
                case UpgradeKind.Stamina: return "Витривалість";
                case UpgradeKind.Sphere: return "Сфера";
                default: return "Тиша кроків";
            }
        }

        public static string Effect(UpgradeKind kind)
        {
            switch (kind)
            {
                case UpgradeKind.Health: return $"+{Tuning.UpgradeHealthPerLevel:0} здоров'я";
                case UpgradeKind.Stamina: return $"+{Tuning.UpgradeStaminaPerLevel:0.#} с бігу, швидше дихання";
                case UpgradeKind.Sphere: return $"+{Tuning.UpgradeChargesPerLevel} заряди, швидша зарядка, довше оглушення";
                default: return "кроки й біг чути на 25% ближче";
            }
        }

        public static float MaxHealth => Tuning.PlayerMaxHealth + Level(UpgradeKind.Health) * Tuning.UpgradeHealthPerLevel;
        public static float StaminaMax => Tuning.StaminaMax + Level(UpgradeKind.Stamina) * Tuning.UpgradeStaminaPerLevel;
        public static float StaminaRegen => Tuning.StaminaRegen + Level(UpgradeKind.Stamina) * Tuning.UpgradeStaminaRegenPerLevel;
        public static int SphereCharges => Tuning.SphereMaxCharges + Level(UpgradeKind.Sphere) * Tuning.UpgradeChargesPerLevel;
        public static float SphereRechargeTime => Tuning.SphereRechargeTime * UnityEngine.Mathf.Pow(Tuning.UpgradeRechargeFactor, Level(UpgradeKind.Sphere));
        public static float StunTime => Tuning.StunTime + Level(UpgradeKind.Sphere) * Tuning.UpgradeStunPerLevel;
        /// <summary>Multiplier on the radius of footstep and sprint noise.</summary>
        public static float StepNoiseFactor => UnityEngine.Mathf.Pow(Tuning.UpgradeQuietFactor, Level(UpgradeKind.Quiet));
    }
}
