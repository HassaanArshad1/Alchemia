using UnityEngine;
using UnityEngine.UI;
using Alchemia.Data;

namespace Alchemia.Generator
{
    [RequireComponent(typeof(Button))]
    public class GeneratorSlot : MonoBehaviour
    {
        [SerializeField] private GeneratorData generator;
        [SerializeField] private GeneratorManager generatorManager;
        [SerializeField] private ItemRegistry itemRegistry;

        [Header("Optional visuals")]
        [SerializeField] private Image cooldownOverlay;
        [SerializeField] private Image icon;

        private Button _button;

        private void Awake()
        {
            _button = GetComponent<Button>();
            _button.onClick.AddListener(OnTapped);
            SetIconFromGeneratorOutput();
        }

        private void SetIconFromGeneratorOutput()
        {
            if (icon == null || itemRegistry == null || generator == null) return;
            if (generator.possibleChainIds == null || generator.possibleChainIds.Count == 0) return;

            MergeItem definition = itemRegistry.GetItem(generator.possibleChainIds[0], 1);
            if (definition != null) icon.sprite = definition.Sprite;
        }

        private void OnDestroy()
        {
            if (_button != null) _button.onClick.RemoveListener(OnTapped);
        }

        private void Update()
        {
            if (cooldownOverlay != null)
                cooldownOverlay.fillAmount =
                    generatorManager.CooldownFraction(generator.generatorId, generator.cooldownSeconds);
        }

        private void OnTapped()
        {
            generatorManager.TryGenerate(generator);
        }
    }
}