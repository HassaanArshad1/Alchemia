using DG.Tweening;
using UnityEngine;
using Alchemia.Data;

namespace Alchemia.Board
{
    [RequireComponent(typeof(SpriteRenderer))]
    public class ItemView : MonoBehaviour
    {
        // Added to the prefab's sorting order while dragged so the item always renders above the board items.
        private const int DragSortingBoost = 100;
        // While flying in (e.g. from a generator): above board items, below a dragged item.
        private const int FlySortingBoost = 50;

        private SpriteRenderer spriteRenderer;
        private int baseSortingOrder;
        private Tween moveTween;  // position: TweenTo, FlyIn
        private Tween scaleTween; // scale: Punch, FlyIn grow
        private Vector3 baseScale = Vector3.one; // set in Setup from the cell size; scale tweens always return here

        public MergeItem CurrentItem { get; private set; }

        private void Awake()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
            baseSortingOrder = spriteRenderer.sortingOrder;
        }

        public void SetDragging(bool dragging)
        {
            if (dragging) KillMoveTween(); // the finger owns the position now
            spriteRenderer.sortingOrder = dragging ? baseSortingOrder + DragSortingBoost : baseSortingOrder;
        }

        public void Setup(MergeItem item, Vector3 worldPosition, float targetWorldSize)
        {
            // Pooled views must not carry a tween from their previous life.
            KillMoveTween();
            KillScaleTween();
            CurrentItem = item;
            spriteRenderer.sprite = item != null ? item.Sprite : null;
            transform.position = worldPosition;

            if (spriteRenderer.sprite != null && targetWorldSize > 0f)
            {
                float nativeSize = Mathf.Max(
                    spriteRenderer.sprite.bounds.size.x,
                    spriteRenderer.sprite.bounds.size.y);
                baseScale = nativeSize > 0f
                    ? Vector3.one * (targetWorldSize / nativeSize)
                    : Vector3.one;
            }
            else
            {
                baseScale = Vector3.one;
            }
            transform.localScale = baseScale;

            gameObject.SetActive(true);
        }

        /// <summary>Instantly places the view (e.g. following the finger). Cancels any running move tween.</summary>
        public void MoveTo(Vector3 worldPosition)
        {
            KillMoveTween();
            transform.position = worldPosition;
        }

        /// <summary>Eases the view from wherever it is now to the target. Restarts if already tweening.</summary>
        public void TweenTo(Vector3 worldPosition, float duration, Ease ease)
        {
            KillMoveTween();
            if (duration <= 0f)
            {
                transform.position = worldPosition;
                return;
            }
            moveTween = transform.DOMove(worldPosition, duration)
                .SetEase(ease)
                .SetLink(gameObject); // auto-kill if the view is ever destroyed
        }

        /// <summary>
        /// Launches the view from <paramref name="from"/> and arcs it into <paramref name="to"/> while it grows
        /// from <paramref name="startScale"/> to full size. During <paramref name="delay"/> it waits at the start
        /// point, already small. Draws above board items until it lands. Grabbing it mid-flight cancels the arc.
        /// </summary>
        public void FlyIn(Vector3 from, Vector3 to, float duration, float delay, float arcHeight, float startScale, Ease ease)
        {
            KillMoveTween();
            KillScaleTween();
            if (duration <= 0f)
            {
                transform.position = to;
                return;
            }

            transform.position = from;
            transform.localScale = baseScale * startScale;
            spriteRenderer.sortingOrder = baseSortingOrder + FlySortingBoost;

            moveTween = transform.DOJump(to, arcHeight, 1, duration)
                .SetEase(ease)
                .SetDelay(delay)
                .SetLink(gameObject)
                .OnKill(() => spriteRenderer.sortingOrder = baseSortingOrder); // runs on landing and on interruption
            scaleTween = transform.DOScale(baseScale, duration)
                .SetEase(Ease.OutQuad)
                .SetDelay(delay)
                .SetLink(gameObject);
        }

        /// <summary>
        /// Scale pop around the base scale (merge feedback). Independent of movement, so
        /// grabbing or moving the item does not cut it short. Restarts if already popping.
        /// </summary>
        public void Punch(float amount, float duration, int vibrato, float elasticity)
        {
            KillScaleTween();
            if (amount <= 0f || duration <= 0f) return;
            scaleTween = transform.DOPunchScale(baseScale * amount, duration, vibrato, elasticity)
                .SetLink(gameObject);
        }

        public void ReturnToPool()
        {
            KillMoveTween();
            KillScaleTween();
            SetDragging(false); // a pooled view must never come back still boosted
            CurrentItem = null;
            gameObject.SetActive(false);
        }

        private void KillMoveTween()
        {
            if (moveTween == null) return;
            Tween tween = moveTween;
            moveTween = null;
            tween.Kill(); // stops where it is; does not jump to the end
        }

        private void KillScaleTween()
        {
            if (scaleTween == null) return;
            Tween tween = scaleTween;
            scaleTween = null;
            tween.Kill();
            transform.localScale = baseScale; // an interrupted pop or grow must not leave the item mis-sized
        }
    }
}
