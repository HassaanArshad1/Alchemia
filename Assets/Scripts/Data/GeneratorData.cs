using System.Collections.Generic;
using UnityEngine;

namespace Alchemia.Data
{
    [CreateAssetMenu(fileName = "GeneratorData", menuName = "Alchemia/Generator Data")]
    public class GeneratorData : ScriptableObject
    {
        [Tooltip("Unique key for this generator. Used for cooldown tracking.")]
        public string generatorId;

        [Header("Output")]
        [Tooltip("Chains this generator can spawn from. One is picked with equal probability per tile.")]
        public List<string> possibleChainIds;

        [Tooltip("Minimum tiles spawned per activation (inclusive). A tap fails only if fewer free cells than this exist.")]
        [Min(1)] public int minSpawnCount = 1;

        [Tooltip("Maximum tiles spawned per activation (inclusive). The roll is capped to the free cells available.")]
        [Min(1)] public int maxSpawnCount = 3;

        [Range(0f, 1f)]
        [Tooltip("Per-tile chance of spawning at tier 2 instead of tier 1.")]
        public float secondTierChance = 0.15f;

        [Header("Cost & Timing")]
        [Tooltip("Energy spent per activation — flat, regardless of how many tiles roll.")]
        [Min(0)] public int energyCost = 1;

        [Tooltip("Seconds before this generator can fire again. 0 = every tap works (energy is the only limit).")]
        [Min(0f)] public float cooldownSeconds = 0f;

        /// <summary>Checks everything TryGenerate relies on. Returns false with a reason if the config is unusable.</summary>
        public bool Validate(out string error)
        {
            if (string.IsNullOrEmpty(generatorId)) { error = "generatorId is empty"; return false; }
            if (possibleChainIds == null || possibleChainIds.Count == 0) { error = "possibleChainIds is empty"; return false; }
            foreach (string chainId in possibleChainIds)
                if (string.IsNullOrEmpty(chainId)) { error = "possibleChainIds contains an empty entry"; return false; }
            if (minSpawnCount < 1) { error = "minSpawnCount must be at least 1"; return false; }
            if (maxSpawnCount < minSpawnCount) { error = "maxSpawnCount is smaller than minSpawnCount"; return false; }
            if (energyCost < 0) { error = "energyCost is negative"; return false; }

            error = null;
            return true;
        }

        private void OnValidate()
        {
            // Keep the range sane while editing in the Inspector.
            if (maxSpawnCount < minSpawnCount) maxSpawnCount = minSpawnCount;
        }
    }
}
