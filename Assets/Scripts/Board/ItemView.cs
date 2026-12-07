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

        private SpriteRenderer spriteRenderer;
        private int baseSortingOrder;
        private Tween moveTween;
        private Tween punchTween;
        private Vector3 baseScale = Vector3.one; // set in Setup from the cell size; punches always return here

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
            KillPunchTween();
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
        /// Scale pop around the base scale (merge feedback). Independent of movement, so
        /// grabbing or moving the item does not cut it short. Restarts if already popping.
        /// </summary>
        public void Punch(float amount, float duration, int vibrato, float elasticity)
        {
            KillPunchTween();
            if (amount <= 0f || duration <= 0f) return;
            punchTween = transform.DOPunchScale(baseScale * amount, duration, vibrato, elasticity)
                .SetLink(gameObject);
        }

        public void ReturnToPool()
        {
            KillMoveTween();
            KillPunchTween();
            SetDragging(false); // a pooled view must never come back still boosted
            CurrentItem = null;
            gameObject.SetActive(false);
        }

        private void KillMoveTween()
        {
            if (moveTween == null) return;
            moveTween.Kill(); // stops where it is; does not jump to the end
            moveTween = null;
        }

        private void KillPunchTween()
        {
            if (punchTween == null) return;
            punchTween.Kill();
            punchTween = null;
            transform.localScale = baseScale; // an interrupted pop must not leave the item oversized
        }
    }
}
