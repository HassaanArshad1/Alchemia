using System;
using UnityEngine;
using Alchemia.Core;
using Alchemia.Data;

namespace Alchemia.Meta
{
    [Serializable]
    public struct EnergyState
    {
        public int energy;
        public double regenAnchorUnix; // when the current regen interval started (UTC unix seconds)
    }

    /// <summary>
    /// Energy with a regen cap and real-time regeneration (including time spent offline).
    /// Regen is timestamp-based: no ticking counters, so a resumed or reloaded game catches up
    /// by comparing "now" with the anchor. Rewards may push energy above the regen cap.
    /// </summary>
    // Initialize before HUD views and gameplay systems read from it.
    [DefaultExecutionOrder(-100)]
    public class EnergySystem : MonoBehaviour
    {
        [SerializeField] private EconomyConfig config;

        private int energy;
        private double regenAnchor;

        public int Current => energy;
        public int RegenCap => config.energyRegenCap;
        public bool IsRegenFull => energy >= config.energyRegenCap;

        public event Action<int> OnEnergyChanged;

        private void Awake()
        {
            energy = config.startingEnergy;
            regenAnchor = GameClock.UnixSecondsNow;
        }

        private void Update() => ApplyRegen();

        // Catch up immediately when returning from background instead of waiting a frame.
        private void OnApplicationPause(bool paused) { if (!paused) ApplyRegen(); }
        private void OnApplicationFocus(bool focused) { if (focused) ApplyRegen(); }

        public bool HasEnergy(int amount)
        {
            ApplyRegen();
            return energy >= amount;
        }

        public bool TrySpend(int amount)
        {
            if (amount < 0) return false;
            ApplyRegen();
            if (energy < amount) return false;

            bool wasFull = IsRegenFull;
            energy -= amount;
            if (wasFull && !IsRegenFull)
                regenAnchor = GameClock.UnixSecondsNow; // regen timer starts when dropping below the cap

            Notify();
            return true;
        }

        /// <summary>Rewards. Not limited by the regen cap.</summary>
        public void Add(int amount)
        {
            if (amount <= 0) return;
            ApplyRegen();
            energy += amount;
            Notify();
        }

        /// <summary>Raises energy to the regen cap if below it (never lowers it).</summary>
        public void RefillToCap()
        {
            ApplyRegen();
            if (IsRegenFull) return;
            energy = config.energyRegenCap;
            regenAnchor = GameClock.UnixSecondsNow;
            Notify();
        }

        /// <summary>Seconds until the next regenerated point, or 0 when at/above the cap.</summary>
        public float SecondsUntilNextPoint()
        {
            if (IsRegenFull) return 0f;
            double remaining = regenAnchor + config.energyRegenIntervalSeconds - GameClock.UnixSecondsNow;
            return Mathf.Max(0f, (float)remaining);
        }

        public EnergyState CaptureState() => new EnergyState { energy = energy, regenAnchorUnix = regenAnchor };

        public void RestoreState(EnergyState state)
        {
            energy = Mathf.Max(0, state.energy);
            regenAnchor = state.regenAnchorUnix;
            ApplyRegen();
            Notify();
        }

        private void ApplyRegen()
        {
            double now = GameClock.UnixSecondsNow;
            int cap = config.energyRegenCap;

            if (energy >= cap)
            {
                regenAnchor = now; // nothing to regenerate; keep the anchor fresh
                return;
            }

            double elapsed = now - regenAnchor;
            if (elapsed < 0)
            {
                regenAnchor = now; // device clock moved backwards: restart the interval, grant nothing
                return;
            }

            double interval = config.energyRegenIntervalSeconds;
            int points = (int)Math.Floor(elapsed / interval);
            if (points <= 0) return;

            energy += Math.Min(points, cap - energy);
            // Keep partial progress toward the next point unless we hit the cap.
            regenAnchor = energy >= cap ? now : regenAnchor + points * interval;
            Notify();
        }

        private void Notify() => OnEnergyChanged?.Invoke(energy);
    }
}
