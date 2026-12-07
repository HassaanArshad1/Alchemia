using DG.Tweening;
using UnityEngine;

namespace Alchemia.Data
{
    /// <summary>
    /// Timings and easing for board feel (tweens, punches, fly-outs).
    /// Visual only: the board logic is always instant and views catch up, so none of
    /// these values ever block input. A duration of 0 means "snap instantly".
    /// </summary>
    [CreateAssetMenu(fileName = "FeelConfig", menuName = "Alchemia/Feel Config")]
    public class FeelConfig : ScriptableObject
    {
        [Header("Item movement")]
        [Tooltip("Dropped item easing from the release point into its new cell's center.")]
        [Min(0f)] public float settleDuration = 0.1f;
        public Ease settleEase = Ease.OutCubic;

        [Tooltip("Displaced item sliding to the dragged item's old cell during a swap.")]
        [Min(0f)] public float swapDuration = 0.18f;
        public Ease swapEase = Ease.OutQuad;

        [Tooltip("Item returning to its cell after an off-board drop or a cancelled drag.")]
        [Min(0f)] public float snapBackDuration = 0.2f;
        public Ease snapBackEase = Ease.OutBack;
    }
}
