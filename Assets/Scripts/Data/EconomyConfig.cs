using UnityEngine;

namespace Alchemia.Data
{
    [CreateAssetMenu(fileName = "EconomyConfig", menuName = "Alchemia/Economy Config")]
    public class EconomyConfig : ScriptableObject
    {
        [Header("Energy")]
        [Tooltip("Timed regen stops at this value. Rewards may push energy above it.")]
        [Min(1)] public int energyRegenCap = 50;

        [Tooltip("Real-time seconds per regenerated energy point (also applies while the app is closed).")]
        [Min(1f)] public float energyRegenIntervalSeconds = 120f;

        [Min(0)] public int startingEnergy = 50;

        [Header("Coins")]
        [Min(0)] public int startingCoins = 0;

        [Header("Player Level")]
        [Tooltip("XP needed to go from level L to L+1 = base * L^exponent (rounded).")]
        [Min(1f)] public float xpCurveBase = 20f;
        [Min(0f)] public float xpCurveExponent = 1.5f;

        [Tooltip("On level-up, energy is raised to the regen cap if it is below it.")]
        public bool levelUpRefillsEnergy = true;

        [Tooltip("Coins granted on level-up = this * the new level.")]
        [Min(0)] public int levelUpCoinsPerLevel = 5;

        public int XpToNextLevel(int level)
        {
            return Mathf.Max(1, Mathf.RoundToInt(xpCurveBase * Mathf.Pow(Mathf.Max(1, level), xpCurveExponent)));
        }
    }
}
