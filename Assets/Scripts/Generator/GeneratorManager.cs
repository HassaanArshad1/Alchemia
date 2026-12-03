using System.Collections.Generic;
using UnityEngine;
using Alchemia.Board;
using Alchemia.Data;
using Alchemia.Meta;

namespace Alchemia.Generator
{
    public enum GenerateFailReason
    {
        OnCooldown,
        NoEnergy,
        BoardFull,
        InvalidConfig
    }

    public class GeneratorManager : MonoBehaviour
    {
        [SerializeField] private BoardManager boardManager;
        [SerializeField] private EnergySystem energySystem;

        private readonly Dictionary<string, float> _readyAt = new Dictionary<string, float>();

        public event System.Action<int, int, ItemData> OnItemGenerated;
        public event System.Action<GenerateFailReason> OnGenerateFailed;
        public event System.Action<int> OnGenerationComplete;

        public bool IsReady(string generatorId)
        {
            if (!_readyAt.TryGetValue(generatorId, out float readyAt))
                return true;
            return Time.time >= readyAt;
        }

        public float RemainingCooldown(string generatorId)
        {
            if (!_readyAt.TryGetValue(generatorId, out float readyAt))
                return 0f;
            return Mathf.Max(0f, readyAt - Time.time);
        }

        public float CooldownFraction(string generatorId, float cooldownSeconds)
        {
            if (cooldownSeconds <= 0f) return 0f;
            return Mathf.Clamp01(RemainingCooldown(generatorId) / cooldownSeconds);
        }

        /// <summary>
        /// Gates run cheapest-fail-first, and nothing is spent until every gate passes:
        /// config -> cooldown -> energy -> space. Space check happens BEFORE the roll:
        /// the tap fails only if fewer than minSpawnCount cells are free; otherwise the
        /// rolled count is capped to the free cells, so a tap with any room always spawns.
        /// </summary>
        public bool TryGenerate(GeneratorData gen)
        {
            // 0. Config (never spend energy on a broken generator)
            if (!IsUsable(gen, out string error))
            {
                Debug.LogError($"GeneratorManager: cannot generate from '{(gen != null ? gen.name : "null")}': {error}");
                OnGenerateFailed?.Invoke(GenerateFailReason.InvalidConfig);
                return false;
            }

            // 1. Cooldown
            if (!IsReady(gen.generatorId))
            {
                OnGenerateFailed?.Invoke(GenerateFailReason.OnCooldown);
                return false;
            }

            // 2. Energy availability
            if (!energySystem.HasEnergy(gen.energyCost))
            {
                OnGenerateFailed?.Invoke(GenerateFailReason.NoEnergy);
                return false;
            }

            // 3. Space first, then roll within what fits
            int free = boardManager.CountEmptyCells();
            if (free < gen.minSpawnCount)
            {
                OnGenerateFailed?.Invoke(GenerateFailReason.BoardFull);
                return false;
            }

            int rolled = Random.Range(gen.minSpawnCount, gen.maxSpawnCount + 1);
            int count = Mathf.Min(rolled, free);
            boardManager.TryGetEmptyCells(count, out List<(int x, int y)> cellsToFill);

            // Commit
            energySystem.TrySpend(gen.energyCost);
            foreach (var (x, y) in cellsToFill)
            {
                string chainId = gen.possibleChainIds[Random.Range(0, gen.possibleChainIds.Count)];
                int tier = Random.value < gen.secondTierChance ? 2 : 1;

                ItemData item = new ItemData(chainId, tier);
                boardManager.PlaceItem(x, y, item);
                OnItemGenerated?.Invoke(x, y, item);
            }

            if (gen.cooldownSeconds > 0f)
                _readyAt[gen.generatorId] = Time.time + gen.cooldownSeconds;
            OnGenerationComplete?.Invoke(cellsToFill.Count);
            return true;
        }

        // Config is valid and every item it can roll exists in the registry.
        private bool IsUsable(GeneratorData gen, out string error)
        {
            if (gen == null) { error = "no GeneratorData assigned"; return false; }
            if (!gen.Validate(out error)) return false;

            foreach (string chainId in gen.possibleChainIds)
            {
                if (!boardManager.IsKnownItem(new ItemData(chainId, 1)))
                { error = $"chain '{chainId}' has no tier 1 in the ItemRegistry"; return false; }
                if (gen.secondTierChance > 0f && !boardManager.IsKnownItem(new ItemData(chainId, 2)))
                { error = $"chain '{chainId}' has no tier 2 in the ItemRegistry (secondTierChance > 0)"; return false; }
            }

            error = null;
            return true;
        }
    }
}
