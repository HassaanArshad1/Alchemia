using UnityEngine;
using UnityEngine.UI;
using Alchemia.Meta;

namespace Alchemia.Systems
{
    public class CoinDisplayView : MonoBehaviour
    {
        [SerializeField] private CurrencyWallet wallet;
        [SerializeField] private Text coinText;

        private void OnEnable()
        {
            wallet.OnBalanceChanged += HandleBalanceChanged;
            Show(wallet.Get(CurrencyType.Coins));
        }

        // Safety net: re-read once every Awake has run, whatever the script execution order.
        private void Start() => Show(wallet.Get(CurrencyType.Coins));

        private void OnDisable()
        {
            wallet.OnBalanceChanged -= HandleBalanceChanged;
        }

        private void HandleBalanceChanged(CurrencyType type, int amount)
        {
            if (type == CurrencyType.Coins) Show(amount);
        }

        private void Show(int amount) => coinText.text = amount.ToString("N0");
    }
}
