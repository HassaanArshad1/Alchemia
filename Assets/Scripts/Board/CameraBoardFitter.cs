using UnityEngine;

namespace Alchemia.Board
{
    [ExecuteAlways]
    [RequireComponent(typeof(Camera))]
    public class CameraBoardFitter : MonoBehaviour
    {
        [SerializeField] private BoardManager boardManager;

        [Range(0f, 0.45f)]
        [Tooltip("Fraction of screen kept as margin around the board on all sides.")]
        [SerializeField] private float viewportPadding = 0.08f;

        [SerializeField] private int bisectionIterations = 30;

        private Camera cam;
        private int lastScreenWidth = -1, lastScreenHeight = -1;
        private Vector3 boardCenter;
        private float boardHalfWidth, boardHalfHeight;

        private void Awake()
        {
            cam = GetComponent<Camera>();
        }

        private void Start()
        {
            Fit();
        }

        private void Update()
        {
            if (Screen.width != lastScreenWidth || Screen.height != lastScreenHeight)
                Fit();
        }

        [ContextMenu("Refit Camera To Board")]
        public void Fit()
        {
            if (cam == null) cam = GetComponent<Camera>();
            if (boardManager == null || cam == null) return;

            lastScreenWidth = Screen.width;
            lastScreenHeight = Screen.height;

            ComputeBoardBounds();

            Vector3[] corners =
            {
                boardCenter + new Vector3(-boardHalfWidth, -boardHalfHeight, 0f),
                boardCenter + new Vector3(-boardHalfWidth,  boardHalfHeight, 0f),
                boardCenter + new Vector3( boardHalfWidth, -boardHalfHeight, 0f),
                boardCenter + new Vector3( boardHalfWidth,  boardHalfHeight, 0f),
            };

            Vector3 forward = transform.forward;
            float minViewport = viewportPadding;
            float maxViewport = 1f - viewportPadding;

            float low = 0.1f;   // guaranteed too close
            float high = 500f;  // starting guess for "definitely fits"

            int expandGuard = 0;
            while (!FitsAtDistance(high, forward, corners, minViewport, maxViewport) && expandGuard < 10)
            {
                high *= 2f;
                expandGuard++;
            }

            for (int i = 0; i < bisectionIterations; i++)
            {
                float mid = (low + high) / 2f;
                if (FitsAtDistance(mid, forward, corners, minViewport, maxViewport))
                    high = mid;
                else
                    low = mid;
            }

            transform.position = boardCenter - forward * high;
        }

        private bool FitsAtDistance(float distance, Vector3 forward, Vector3[] corners, float minViewport, float maxViewport)
        {
            Vector3 savedPos = transform.position;
            transform.position = boardCenter - forward * distance;

            bool fits = true;
            foreach (var corner in corners)
            {
                Vector3 vp = cam.WorldToViewportPoint(corner);
                if (vp.z <= 0f || vp.x < minViewport || vp.x > maxViewport || vp.y < minViewport || vp.y > maxViewport)
                {
                    fits = false;
                    break;
                }
            }

            transform.position = savedPos;
            return fits;
        }

        private void ComputeBoardBounds()
        {
            Vector3 corner00 = boardManager.GridToWorld(0, 0);
            Vector3 corner10 = boardManager.GridToWorld(1, 0);
            Vector3 cornerMax = boardManager.GridToWorld(boardManager.Width - 1, boardManager.Height - 1);
            float cellWorldSize = Vector3.Distance(corner00, corner10);

            Vector3 min = new Vector3(corner00.x - cellWorldSize / 2f, corner00.y - cellWorldSize / 2f, corner00.z);
            Vector3 max = new Vector3(cornerMax.x + cellWorldSize / 2f, cornerMax.y + cellWorldSize / 2f, cornerMax.z);

            boardCenter = (min + max) / 2f;
            boardHalfWidth = (max.x - min.x) / 2f;
            boardHalfHeight = (max.y - min.y) / 2f;
        }
    }
}