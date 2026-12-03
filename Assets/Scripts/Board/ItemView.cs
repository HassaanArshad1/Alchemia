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
        public MergeItem CurrentItem { get; private set; }

        private void Awake()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
            baseSortingOrder = spriteRenderer.sortingOrder;
        }

        public void SetDragging(bool dragging)
        {
            spriteRenderer.sortingOrder = dragging ? baseSortingOrder + DragSortingBoost : baseSortingOrder;
        }
        
        public void Setup(MergeItem item, Vector3 worldPosition, float targetWorldSize)
        {
            CurrentItem = item;
            spriteRenderer.sprite = item != null ? item.Sprite : null;
            transform.position = worldPosition;

            if (spriteRenderer.sprite != null && targetWorldSize > 0f)
            {
                float nativeSize = Mathf.Max(
                    spriteRenderer.sprite.bounds.size.x,
                    spriteRenderer.sprite.bounds.size.y);
                transform.localScale = nativeSize > 0f
                    ? Vector3.one * (targetWorldSize / nativeSize)
                    : Vector3.one;
            }

            gameObject.SetActive(true);
        }

        public void MoveTo(Vector3 worldPosition)
        {
            transform.position = worldPosition;
        }

        public void ReturnToPool()
        {
            SetDragging(false); // a pooled view must never come back still boosted
            CurrentItem = null;
            gameObject.SetActive(false);
        }
    }
}
