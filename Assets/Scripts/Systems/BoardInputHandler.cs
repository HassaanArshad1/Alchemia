using UnityEngine;
using Alchemia.Board;

namespace Alchemia.Systems
{
    /// <summary>
    /// Drag & drop on the board. Lifecycle:
    ///   press (pointer down on an item) -> drag (moved past the threshold) -> drop
    ///   press -> release without dragging = tap (reserved for item selection, Step 12)
    /// A press/drag is cancelled (item snaps back) if the board changes the pressed cell
    /// underneath it (e.g. an order consumes the item) or the app loses focus.
    /// Knows nothing about generators or orders.
    /// </summary>
    public class BoardInputHandler : MonoBehaviour
    {
        [SerializeField] private InputReader inputReader;
        [SerializeField] private BoardManager boardManager;
        [SerializeField] private BoardView boardView;
        [SerializeField] private Camera boardCamera;

        [Tooltip("Screen pixels the pointer must move before a press becomes a drag (EventSystem default is 10).")]
        [SerializeField] private float dragThresholdPixels = 10f;

        private enum State { Idle, Pressed, Dragging }

        private State state = State.Idle;
        private int pressX, pressY;
        private Vector2 pressScreenPos;
        private ItemView pressedView;

        private void OnEnable()
        {
            inputReader.OnPointerDown += HandlePointerDown;
            inputReader.OnPointerMoved += HandlePointerMoved;
            inputReader.OnPointerUp += HandlePointerUp;
            boardManager.OnItemRemoved += HandleCellRemoved;
            boardManager.OnItemMoved += HandleCellMoved;
        }

        private void OnDisable()
        {
            inputReader.OnPointerDown -= HandlePointerDown;
            inputReader.OnPointerMoved -= HandlePointerMoved;
            inputReader.OnPointerUp -= HandlePointerUp;
            boardManager.OnItemRemoved -= HandleCellRemoved;
            boardManager.OnItemMoved -= HandleCellMoved;
            Cancel();
        }

        // Losing focus mid-drag (notification, app switch) must not drop the item at a stale pointer position.
        private void OnApplicationFocus(bool hasFocus) { if (!hasFocus) Cancel(); }
        private void OnApplicationPause(bool paused) { if (paused) Cancel(); }

        // ---------- pointer ----------

        private void HandlePointerDown(Vector2 screenPos)
        {
            Cancel(); // never carry a stale press into a new one
            if (!TryScreenToGrid(screenPos, out int x, out int y)) return;
            if (boardManager.IsEmpty(x, y)) return;

            ItemView view = boardView.GetViewAt(x, y);
            if (view == null) return;

            state = State.Pressed;
            pressX = x;
            pressY = y;
            pressScreenPos = screenPos;
            pressedView = view;
        }

        private void HandlePointerMoved(Vector2 screenPos)
        {
            if (state == State.Idle) return;

            if (state == State.Pressed)
            {
                if ((screenPos - pressScreenPos).sqrMagnitude < dragThresholdPixels * dragThresholdPixels) return;
                state = State.Dragging;
                pressedView.SetDragging(true);
            }

            if (TryScreenToBoardPlane(screenPos, out Vector3 world))
                pressedView.MoveTo(world);
        }

        private void HandlePointerUp(Vector2 screenPos)
        {
            State released = state;
            int fromX = pressX, fromY = pressY;
            ItemView view = pressedView;
            Reset();

            if (released == State.Pressed)
            {
                // Tap on an item. Reserved for item selection (Step 12); not a rejected merge.
                return;
            }
            if (released != State.Dragging) return;

            view.SetDragging(false);

            if (!TryScreenToGrid(screenPos, out int toX, out int toY) || (toX == fromX && toY == fromY))
            {
                boardView.ResyncView(fromX, fromY); // dropped off-board or back on itself: just snap back
                return;
            }

            if (boardManager.IsEmpty(toX, toY))
                boardManager.MoveItem(fromX, fromY, toX, toY);
            else if (!boardManager.TryMerge(fromX, fromY, toX, toY))
                boardManager.MoveItem(fromX, fromY, toX, toY); // not mergeable (different item, or both max tier): swap
        }

        // ---------- board changed under the pointer ----------

        private void HandleCellRemoved(int x, int y)
        {
            if (state != State.Idle && x == pressX && y == pressY) Cancel();
        }

        private void HandleCellMoved(int fromX, int fromY, int toX, int toY)
        {
            if (state == State.Idle) return;
            bool touchesPressedCell = (fromX == pressX && fromY == pressY) || (toX == pressX && toY == pressY);
            if (touchesPressedCell) Cancel();
        }

        // ---------- helpers ----------

        /// <summary>Abort any press/drag and put the item's view back on its cell.</summary>
        private void Cancel()
        {
            if (state == State.Idle) return;

            int x = pressX, y = pressY;
            ItemView view = pressedView;
            Reset();

            // The view may already be pooled (item removed); SetDragging(false) is safe either way.
            if (view != null) view.SetDragging(false);
            boardView.ResyncView(x, y);
        }

        private void Reset()
        {
            state = State.Idle;
            pressedView = null;
        }

        private bool TryScreenToBoardPlane(Vector2 screenPos, out Vector3 world)
        {
            // Plane through the board's actual origin, so it stays correct if the board is moved in z.
            var boardPlane = new Plane(Vector3.forward, boardManager.GridToWorld(0, 0));
            Ray ray = boardCamera.ScreenPointToRay(screenPos);
            if (boardPlane.Raycast(ray, out float distance))
            {
                world = ray.GetPoint(distance);
                return true;
            }
            world = default;
            return false;
        }

        private bool TryScreenToGrid(Vector2 screenPos, out int x, out int y)
        {
            if (TryScreenToBoardPlane(screenPos, out Vector3 world))
                return boardManager.WorldToGrid(world, out x, out y);

            x = -1;
            y = -1;
            return false;
        }
    }
}
