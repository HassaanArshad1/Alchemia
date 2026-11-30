using UnityEngine;
using UnityEngine.UI;

namespace Alchemia.Systems
{
    public class EnergyDisplayView : MonoBehaviour
    {
        [SerializeField] private MetaManager metaManager;
        [SerializeField] private Text energyText;

        private void OnEnable()
        {
            metaManager.OnEnergyChanged += HandleEnergyChanged;
            HandleEnergyChanged(metaManager.Energy);
        }

        private void OnDisable()
        {
            metaManager.OnEnergyChanged -= HandleEnergyChanged;
        }

        private void HandleEnergyChanged(int energy)
        {
            energyText.text = energy.ToString();
        }
    }
}