using System;
using System.Collections.Generic;
using UnityEngine;
using Alchemia.Data;

namespace Alchemia.Meta
{
    public enum CurrencyType
    {
        Coins
        // Gems etc. can be added later without changing the wallet API.
    }

    [Serializable]
    public struct CurrencyBalance
    {
        public CurrencyType type;
        public int amount;
    }

    /// <summary>Soft-currency balances. Coins are earned from customers and selling, spent on shop upgrades.</summary>
    // Initialize before HUD views and gameplay systems read from it.
    [DefaultExecutionOrder(-100)]
    public class CurrencyWallet : MonoBehaviour
    {
        [SerializeField] private EconomyConfig config;

        private readonly Dictionary<CurrencyType, int> balances = new Dictionary<CurrencyType, int>();

        public event Action<CurrencyType, int> OnBalanceChanged;

        private void Awake()
        {
            balances[CurrencyType.Coins] = config.startingCoins;
        }

        public int Get(CurrencyType type) => balances.TryGetValue(type, out int amount) ? amount : 0;

        public bool CanAfford(CurrencyType type, int amount) => amount >= 0 && Get(type) >= amount;

        public void Add(CurrencyType type, int amount)
        {
            if (amount <= 0) return;
            balances[type] = Get(type) + amount;
            OnBalanceChanged?.Invoke(type, balances[type]);
        }

        public bool TrySpend(CurrencyType type, int amount)
        {
            if (!CanAfford(type, amount)) return false;
            if (amount == 0) return true;
            balances[type] = Get(type) - amount;
            OnBalanceChanged?.Invoke(type, balances[type]);
            return true;
        }

        public List<CurrencyBalance> CaptureState()
        {
            var state = new List<CurrencyBalance>();
            foreach (var pair in balances)
                state.Add(new CurrencyBalance { type = pair.Key, amount = pair.Value });
            return state;
        }

        public void RestoreState(List<CurrencyBalance> state)
        {
            balances.Clear();
            balances[CurrencyType.Coins] = 0;
            if (state != null)
                foreach (var entry in state)
                    balances[entry.type] = Mathf.Max(0, entry.amount);

            foreach (var pair in balances)
                OnBalanceChanged?.Invoke(pair.Key, pair.Value);
        }
    }
}
