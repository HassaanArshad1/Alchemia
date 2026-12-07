using System.Collections.Generic;
using UnityEngine;
using Alchemia.Data;

namespace Alchemia.Board
{
    public class BoardView : MonoBehaviour
    {
        [SerializeField] private BoardManager boardManager;
        [SerializeField] private ItemViewPool itemViewPool;
        [SerializeField] private ItemRegistry itemRegistry;

        [Tooltip("Tween timings. If unassigned, views snap instantly.")]
        [SerializeField] private FeelConfig feelConfig;

        [SerializeField] private float itemFillFactor = 0.85f;
        
        private readonly Dictionary<(int x, int y), ItemView> activeViews = new Dictionary<(int x, int y), ItemView>();
        private float cellWorldSize;
        
        private void OnEnable()
        {
            boardManager.OnItemPlaced += HandleItemPlaced;
            boardManager.OnItemRemoved += HandleItemRemoved;
            boardManager.OnItemMoved += HandleItemMoved;
            boardManager.OnItemsMerged += HandleItemsMerged;
            boardManager.OnMaxTierCreated += HandleMaxTierCreated;
        }

        private void OnDisable()
        {
            boardManager.OnItemPlaced -= HandleItemPlaced;
            boardManager.OnItemRemoved -= HandleItemRemoved;
            boardManager.OnItemMoved -= HandleItemMoved;
            boardManager.OnItemsMerged -= HandleItemsMerged;
            boardManager.OnMaxTierCreated -= HandleMaxTierCreated;
        }
        
        private void Awake()
        {
            cellWorldSize = Vector3.Distance(boardManager.GridToWorld(0, 0), boardManager.GridToWorld(1, 0));
        }

        private void HandleItemPlaced(int x, int y, ItemData data)
        {
            MergeItem definition = itemRegistry.GetItem(data.chainId, data.tier);
            if (definition == null) return;

            ItemView view = itemViewPool.Spawn(definition, boardManager.GridToWorld(x, y), cellWorldSize * itemFillFactor);
            activeViews[(x, y)] = view;
        }

        private void HandleItemRemoved(int x, int y)
        {
            if (!activeViews.TryGetValue((x, y), out ItemView view)) return;

            itemViewPool.Despawn(view);
            activeViews.Remove((x, y));
        }

        private void HandleItemMoved(int fromX, int fromY, int toX, int toY)
        {
            bool hadFrom = activeViews.TryGetValue((fromX, fromY), out ItemView fromView);
            bool hadTo = activeViews.TryGetValue((toX, toY), out ItemView toView);

            if (hadFrom) activeViews.Remove((fromX, fromY));
            if (hadTo) activeViews.Remove((toX, toY));

            // The board has already moved; the views ease from where they are now.
            if (hadFrom)
            {
                // The moved item (usually just dropped under the finger) settles into its new cell.
                if (feelConfig != null)
                    fromView.TweenTo(boardManager.GridToWorld(toX, toY), feelConfig.settleDuration, feelConfig.settleEase);
                else
                    fromView.MoveTo(boardManager.GridToWorld(toX, toY));
                activeViews[(toX, toY)] = fromView;
            }

            if (hadTo)
            {
                // Swap: the displaced item slides across to the moved item's old cell.
                if (feelConfig != null)
                    toView.TweenTo(boardManager.GridToWorld(fromX, fromY), feelConfig.swapDuration, feelConfig.swapEase);
                else
                    toView.MoveTo(boardManager.GridToWorld(fromX, fromY));
                activeViews[(fromX, fromY)] = toView;
            }
        }

        // By the time these fire, OnItemPlaced has already spawned the result's view at (x, y).
        private void HandleItemsMerged(int x, int y, ItemData result)
        {
            if (feelConfig == null || !activeViews.TryGetValue((x, y), out ItemView view)) return;
            view.Punch(feelConfig.mergePunch, feelConfig.mergePunchDuration,
                       feelConfig.punchVibrato, feelConfig.punchElasticity);
        }

        // Raised right after OnItemsMerged; the bigger pop replaces the normal one.
        private void HandleMaxTierCreated(int x, int y, ItemData result)
        {
            if (feelConfig == null || !activeViews.TryGetValue((x, y), out ItemView view)) return;
            view.Punch(feelConfig.maxTierPunch, feelConfig.maxTierPunchDuration,
                       feelConfig.punchVibrato, feelConfig.punchElasticity);
        }

        public ItemView GetViewAt(int x, int y)
        {
            activeViews.TryGetValue((x, y), out ItemView view);
            return view;
        }
        
        /// <summary>Returns the view at (x, y) to its cell (snap-back after an off-board drop or a cancelled drag).</summary>
        public void ResyncView(int x, int y)
        {
            if (!activeViews.TryGetValue((x, y), out ItemView view)) return;

            if (feelConfig != null)
                view.TweenTo(boardManager.GridToWorld(x, y), feelConfig.snapBackDuration, feelConfig.snapBackEase);
            else
                view.MoveTo(boardManager.GridToWorld(x, y));
        }
    }
}
