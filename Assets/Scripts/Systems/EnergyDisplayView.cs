using UnityEngine;
using UnityEngine.UI;
using Alchemia.Meta;

namespace Alchemia.Systems
{
    public class EnergyDisplayView : MonoBehaviour
    {
        [SerializeField] private EnergySystem energySystem;
        [SerializeField] private Text energyText;

        [Tooltip("Optional. Shows time until the next regenerated point (hidden when at the cap).")]
        [SerializeField] private Text regenTimerText;

        private int lastShownSeconds = -1;

        private void OnEnable()
        {
            energySystem.OnEnergyChanged += HandleEnergyChanged;
            HandleEnergyChanged(energySystem.Current);
        }

        // Safety net: re-read once every Awake has run, whatever the script execution order.
        private void Start() => HandleEnergyChanged(energySystem.Current);

        private void OnDisable()
        {
            energySystem.OnEnergyChanged -= HandleEnergyChanged;
        }

        private void Update()
        {
            if (regenTimerText == null) return;

            int seconds = energySystem.IsRegenFull ? 0 : Mathf.CeilToInt(energySystem.SecondsUntilNextPoint());
            if (seconds == lastShownSeconds) return; // only rebuild text when the shown value changes
            lastShownSeconds = seconds;

            regenTimerText.text = seconds > 0 ? $"{seconds / 60}:{seconds % 60:00}" : string.Empty;
        }

        private void HandleEnergyChanged(int energy)
        {
            energyText.text = energy.ToString();
        }
    }
}
