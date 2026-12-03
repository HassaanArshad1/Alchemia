using System;
using UnityEngine;
using Alchemia.Data;

namespace Alchemia.Meta
{
    [Serializable]
    public struct PlayerLevelState
    {
        public int level;
        public int xp; // progress toward the next level
    }

    /// <summary>
    /// XP and player level. XP needed per level comes from EconomyConfig's curve.
    /// Level-ups grant rewards (energy refill to the regen cap, coins scaled by level).
    /// </summary>
    // Initialize before HUD views and gameplay systems read from it.
    [DefaultExecutionOrder(-100)]
    public class PlayerLevel : MonoBehaviour
    {
        [SerializeField] private EconomyConfig config;
        [SerializeField] private EnergySystem energySystem;
        [SerializeField] private CurrencyWallet wallet;

        public int Level { get; private set; } = 1;
        public int Xp { get; private set; }
        public int XpToNextLevel => config.XpToNextLevel(Level);
        public float Progress01 => Mathf.Clamp01((float)Xp / XpToNextLevel);

        /// <summary>(xp toward next level, xp needed for next level)</summary>
        public event Action<int, int> OnXpChanged;
        public event Action<int> OnLevelUp;

        public void AddXp(int amount)
        {
            if (amount <= 0) return;
            Xp += amount;

            // A large XP grant can cross several levels at once.
            while (Xp >= XpToNextLevel)
            {
                Xp -= XpToNextLevel;
                Level++;
                GrantLevelUpRewards();
                OnLevelUp?.Invoke(Level);
            }

            OnXpChanged?.Invoke(Xp, XpToNextLevel);
        }

        private void GrantLevelUpRewards()
        {
            if (config.levelUpRefillsEnergy) energySystem.RefillToCap();

            int coins = config.levelUpCoinsPerLevel * Level;
            if (coins > 0) wallet.Add(CurrencyType.Coins, coins);
        }

        public PlayerLevelState CaptureState() => new PlayerLevelState { level = Level, xp = Xp };

        public void RestoreState(PlayerLevelState state)
        {
            Level = Mathf.Max(1, state.level);
            Xp = Mathf.Clamp(state.xp, 0, XpToNextLevel - 1);
            OnXpChanged?.Invoke(Xp, XpToNextLevel);
        }
    }
}
