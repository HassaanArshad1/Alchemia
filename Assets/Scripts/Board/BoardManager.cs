using System;
using System.Collections.Generic;
using Alchemia.Data;
using UnityEngine;

namespace Alchemia.Board
{
    public class BoardManager : MonoBehaviour
    {
        [Header("Grid Dimensions")]
        [SerializeField] private int width = 7;
        [SerializeField] private int height = 9;

        [Header("World Layout")]
        [Tooltip("World-space position of the bottom-left cell's center.")]
        [SerializeField] private Vector3 origin = Vector3.zero;

        [Tooltip("Distance in world units between adjacent cell centers.")]
        [SerializeField] private float cellSize = 1f;

        [Header("Data")]
        [SerializeField] private ItemRegistry itemRegistry;
        
        public int Width => width;
        public int Height => height;

        private Cell[,] cells;

        public event Action<int, int, ItemData> OnItemPlaced;

        public event Action<int, int> OnItemRemoved;

        public event Action<int, int, int, int> OnItemMoved;

        public event Action<int, int, ItemData> OnItemsMerged;

        // Raised after OnItemsMerged when the merge produced the top tier of its chain.
        // Hook for celebration feedback (Step 14); no economy logic hangs off it.
        public event Action<int, int, ItemData> OnMaxTierCreated;

        private void Awake()
        {
            BuildGrid();
        }

        private void BuildGrid()
        {
            cells = new Cell[width, height];
            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    cells[x, y] = new Cell(x, y);
                }
            }
        }
        
        public bool InBounds(int x, int y)
        {
            return x >= 0 && x < width && y >= 0 && y < height;
        }

        public Vector3 GridToWorld(int x, int y)
        {
            return origin + new Vector3(x * cellSize, y * cellSize, 0f);
        }

        public bool WorldToGrid(Vector3 worldPos, out int x, out int y)
        {
            Vector3 local = worldPos - origin;
            x = Mathf.RoundToInt(local.x / cellSize);
            y = Mathf.RoundToInt(local.y / cellSize);
            return InBounds(x, y);
        }


        public Cell GetCell(int x, int y)
        {
            return InBounds(x, y) ? cells[x, y] : null;
        }

        public bool IsEmpty(int x, int y)
        {
            Cell c = GetCell(x, y);
            return c != null && c.IsEmpty;
        }

        /// <summary>
        /// Places an item into an EMPTY cell. Rejects out-of-bounds cells, occupied cells
        /// (overwriting would orphan the old view) and items missing from the ItemRegistry
        /// (they would become invisible blockers).
        /// </summary>
        public bool PlaceItem(int x, int y, ItemData item)
        {
            Cell c = GetCell(x, y);
            if (c == null || !c.IsEmpty) return false;
            if (!IsKnownItem(item))
            {
                Debug.LogWarning($"BoardManager: refused to place unknown item '{item.chainId}' T{item.tier} at ({x},{y}).");
                return false;
            }

            c.SetItem(item);
            OnItemPlaced?.Invoke(x, y, item);
            return true;
        }

        public bool RemoveItem(int x, int y)
        {
            Cell c = GetCell(x, y);
            if (c == null || c.IsEmpty) return false;

            c.Clear();
            OnItemRemoved?.Invoke(x, y);
            return true;
        }

        public bool MoveItem(int fromX, int fromY, int toX, int toY)
        {
            Cell from = GetCell(fromX, fromY);
            Cell to = GetCell(toX, toY);
            if (from == null || to == null || from.IsEmpty) return false;

            ItemData moving = from.Item;
            ItemData displaced = to.Item;

            to.SetItem(moving);
            if (displaced.IsValid)
                from.SetItem(displaced);
            else
                from.Clear(); 

            OnItemMoved?.Invoke(fromX, fromY, toX, toY);
            return true;
        }
        
        public bool TryMerge(int fromX, int fromY, int toX, int toY)
        {
            if (fromX == toX && fromY == toY) return false;
            if (!InBounds(fromX, fromY) || !InBounds(toX, toY)) return false;

            Cell fromCell = cells[fromX, fromY];
            Cell toCell   = cells[toX, toY];

            if (fromCell.IsEmpty || toCell.IsEmpty) return false;

            ItemData a = fromCell.Item;
            ItemData b = toCell.Item;

            if (!a.CanMergeWith(b)) return false;

            if (!itemRegistry.TryGetItem(a.chainId, a.tier, out MergeItem current)) return false; // unknown item: never merge
            MergeItem next = itemRegistry.GetNextTier(current);
            if (next == null) return false; // both items are already max tier; nothing to merge into

            ItemData result = new ItemData(next.ChainId, next.Tier); 

            RemoveItem(fromX, fromY);
            RemoveItem(toX, toY);
            PlaceItem(toX, toY, result);

            OnItemsMerged?.Invoke(toX, toY, result);
            if (itemRegistry.IsMaxTier(next))
                OnMaxTierCreated?.Invoke(toX, toY, result);
            return true;
        }

        /// <summary>True if the item is valid and defined in the ItemRegistry (i.e. it can be shown and merged).</summary>
        public bool IsKnownItem(ItemData item)
        {
            return item.IsValid && itemRegistry.TryGetItem(item.chainId, item.tier, out _);
        }

        public int CountEmptyCells()
        {
            int count = 0;
            for (int j = 0; j < height; j++)
                for (int i = 0; i < width; i++)
                    if (cells[i, j].IsEmpty) count++;
            return count;
        }

        public bool TryGetFirstEmptyCell(out int x, out int y)
        {
            for (int j = 0; j < height; j++)
            {
                for (int i = 0; i < width; i++)
                {
                    if (cells[i, j].IsEmpty)
                    {
                        x = i;
                        y = j;
                        return true;
                    }
                }
            }
            x = -1;
            y = -1;
            return false;
        }
        
        public bool TryGetEmptyCells(int count, out List<(int x, int y)> emptyCells)
        {
            emptyCells = new List<(int x, int y)>(count);
            for (int j = 0; j < height && emptyCells.Count < count; j++)
            {
                for (int i = 0; i < width && emptyCells.Count < count; i++)
                {
                    if (cells[i, j].IsEmpty)
                        emptyCells.Add((i, j));
                }
            }
            return emptyCells.Count >= count;
        }

        public bool TryFindItemOfType(string chainId, int tier, out int x, out int y)
        {
            for (int j = 0; j < height; j++)
            {
                for (int i = 0; i < width; i++)
                {
                    if (!cells[i, j].IsEmpty
                        && cells[i, j].Item.chainId == chainId
                        && cells[i, j].Item.tier == tier)
                    {
                        x = i; y = j;
                        return true;
                    }
                }
            }
            x = -1; y = -1;
            return false;
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 1f, 1f, 0.4f);
            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    Vector3 center = origin + new Vector3(x * cellSize, y * cellSize, 0f);
                    Gizmos.DrawWireCube(center, new Vector3(cellSize, cellSize, 0.01f) * 0.95f);
                }
            }

            if (cells == null) return;
            Gizmos.color = new Color(0.3f, 0.8f, 1f, 0.5f);
            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    if (cells[x, y] != null && !cells[x, y].IsEmpty)
                    {
                        Gizmos.DrawCube(GridToWorld(x, y),
                            new Vector3(cellSize, cellSize, 0.01f) * 0.8f);
                    }
                }
            }
        }
    }
}
