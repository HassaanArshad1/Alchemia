using UnityEngine;
using UnityEngine.UI;
using Alchemia.Meta;

namespace Alchemia.Systems
{
    public class XpBarView : MonoBehaviour
    {
        [SerializeField] private PlayerLevel playerLevel;
        [SerializeField] private Text levelText;

        [Tooltip("Image with Type = Filled (Horizontal). fillAmount shows progress to the next level.")]
        [SerializeField] private Image fillImage;

        [Tooltip("Optional. Shows \"xp/needed\".")]
        [SerializeField] private Text xpText;

        private void OnEnable()
        {
            playerLevel.OnXpChanged += HandleXpChanged;
            playerLevel.OnLevelUp += HandleLevelUp;
            Refresh();
        }

        // Safety net: re-read once every Awake has run, whatever the script execution order.
        private void Start() => Refresh();

        private void OnDisable()
        {
            playerLevel.OnXpChanged -= HandleXpChanged;
            playerLevel.OnLevelUp -= HandleLevelUp;
        }

        private void HandleXpChanged(int xp, int needed) => Refresh();
        private void HandleLevelUp(int level) => Refresh();

        private void Refresh()
        {
            levelText.text = playerLevel.Level.ToString();
            fillImage.fillAmount = playerLevel.Progress01;
            if (xpText != null) xpText.text = $"{playerLevel.Xp}/{playerLevel.XpToNextLevel}";
        }
    }
}
