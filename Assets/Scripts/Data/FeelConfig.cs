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

        [Header("Merge pop")]
        [Tooltip("Extra scale at the peak of the pop on a merged item (0.25 = 25% bigger).")]
        [Min(0f)] public float mergePunch = 0.25f;
        [Min(0f)] public float mergePunchDuration = 0.25f;

        [Tooltip("Bigger pop when the merge produced the top tier of its chain.")]
        [Min(0f)] public float maxTierPunch = 0.45f;
        [Min(0f)] public float maxTierPunchDuration = 0.4f;

        [Tooltip("Oscillations in the pop. 1-2 reads as a single bouncy pop; higher wobbles.")]
        [Min(0)] public int punchVibrato = 2;
        [Tooltip("How far the pop swings back below the base scale (0 = no undershoot, 1 = full).")]
        [Range(0f, 1f)] public float punchElasticity = 0.5f;

        [Header("Generator spawn")]
        [Tooltip("Time for a spawned item to arc from the generator into its cell.")]
        [Min(0f)] public float spawnFlyDuration = 0.35f;
        public Ease spawnFlyEase = Ease.OutQuad;

        [Tooltip("Height of the arc in world units (1 = one cell).")]
        [Min(0f)] public float spawnArcHeight = 0.8f;

        [Tooltip("Delay between items when one tap spawns several.")]
        [Min(0f)] public float spawnStagger = 0.06f;

        [Tooltip("Scale the item starts at when it leaves the generator (1 = full size).")]
        [Range(0.05f, 1f)] public float spawnStartScale = 0.4f;

        [Tooltip("Press pop on the generator button for each successful tap.")]
        [Min(0f)] public float generatorPunch = 0.12f;
        [Min(0f)] public float generatorPunchDuration = 0.2f;
    }
}
