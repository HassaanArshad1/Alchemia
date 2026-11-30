using System.Collections.Generic;
using UnityEngine;
using Alchemia.Board;
using Alchemia.Data;
using Alchemia.Meta;

namespace Alchemia.Order
{
    public class OrderManager : MonoBehaviour
    {
        [SerializeField] private BoardManager boardManager;
        [SerializeField] private EnergySystem energySystem;
        [SerializeField] private OrderGenerationConfig config;
        [SerializeField] private int maxActiveOrders = 3;

        private readonly List<Order> _activeOrders = new List<Order>();
        private int _nextOrderId;

        public IReadOnlyList<Order> ActiveOrders => _activeOrders;

        public event System.Action<Order> OnOrderCreated;
        public event System.Action<Order> OnOrderFulfilled;
        public event System.Action<Order> OnFulfillFailed;

        private void Start()
        {
            FillQueue();
        }

        private void FillQueue()
        {
            while (_activeOrders.Count < maxActiveOrders)
            {
                Order order = GenerateOrder();
                _activeOrders.Add(order);
                OnOrderCreated?.Invoke(order);
            }
        }

        private Order GenerateOrder()
        {
            string chainId = config.possibleChainIds[Random.Range(0, config.possibleChainIds.Count)];
            int tier = Random.Range(config.minTier, config.maxTier + 1);
            int reward = tier * config.rewardPerTier;
            return new Order(_nextOrderId++, chainId, tier, reward);
        }

        public bool TryFulfillOrder(int orderId)
        {
            Order order = _activeOrders.Find(o => o.OrderId == orderId);
            if (order == null) return false;

            if (!boardManager.TryFindItemOfType(order.ChainId, order.Tier, out int x, out int y))
            {
                OnFulfillFailed?.Invoke(order);
                return false;
            }

            boardManager.RemoveItem(x, y);
            energySystem.Add(order.RewardEnergy); // Step 11: orders pay coins + XP instead

            _activeOrders.Remove(order);
            OnOrderFulfilled?.Invoke(order);

            Order replacement = GenerateOrder();
            _activeOrders.Add(replacement);
            OnOrderCreated?.Invoke(replacement);

            return true;
        }
    }
}