using DG.Tweening;
using UnityEngine;
using Alchemia.Board;
using Alchemia.Data;

namespace Alchemia.Generator
{
    /// <summary>
    /// Visual feedback for a successful generator tap: each spawned item flies from the
    /// generator button into its cell, and the button gives a small press pop.
    /// Purely visual: the items are already on the board (and in BoardView) when this runs.
    /// Lives on the generator side, so Board never needs to know generators exist.
    /// </summary>
    public class GeneratorSpawnFx : MonoBehaviour
    {
        [SerializeField] private GeneratorManager generatorManager;
        [SerializeField] private BoardManager boardManager;
        [SerializeField] private BoardView boardView;
        [SerializeField] private Camera boardCamera;
        [SerializeField] private FeelConfig feelConfig;

        [Tooltip("The generator button. Items launch from its center, and it pops on each successful tap.")]
        [SerializeField] private RectTransform spawnOrigin;

        private int spawnIndexInTap; // staggers several items from one tap
        private Vector3 originBaseScale = Vector3.one;
        private Tween originPunch;

        private void Awake()
        {
            if (spawnOrigin != null) originBaseScale = spawnOrigin.localScale;
        }

        private void OnEnable()
        {
            generatorManager.OnItemGenerated += HandleItemGenerated;
            generatorManager.OnGenerationComplete += HandleGenerationComplete;
        }

        private void OnDisable()
        {
            generatorManager.OnItemGenerated -= HandleItemGenerated;
            generatorManager.OnGenerationComplete -= HandleGenerationComplete;
            KillOriginPunch();
        }

        // Raised once per tile, after BoardManager.PlaceItem has already made BoardView spawn the view.
        private void HandleItemGenerated(int x, int y, ItemData item)
        {
            int index = spawnIndexInTap++;
            if (feelConfig == null) return;

            ItemView view = boardView.GetViewAt(x, y);
            if (view == null || !TryGetOriginOnBoardPlane(out Vector3 from)) return;

            view.FlyIn(from, boardManager.GridToWorld(x, y),
                       feelConfig.spawnFlyDuration, index * feelConfig.spawnStagger,
                       feelConfig.spawnArcHeight, feelConfig.spawnStartScale, feelConfig.spawnFlyEase);
        }

        // Raised once per successful tap, after all its tiles.
        private void HandleGenerationComplete(int count)
        {
            spawnIndexInTap = 0;
            if (feelConfig == null || spawnOrigin == null) return;

            KillOriginPunch();
            if (feelConfig.generatorPunch <= 0f || feelConfig.generatorPunchDuration <= 0f) return;
            originPunch = spawnOrigin
                .DOPunchScale(originBaseScale * feelConfig.generatorPunch, feelConfig.generatorPunchDuration, 2, 0.5f)
                .SetLink(spawnOrigin.gameObject);
        }

        private void KillOriginPunch()
        {
            if (originPunch == null) return;
            Tween tween = originPunch;
            originPunch = null;
            tween.Kill();
            if (spawnOrigin != null) spawnOrigin.localScale = originBaseScale; // rapid taps never ratchet the size
        }

        // The button lives on a Screen Space Overlay canvas, so its world position is in screen pixels.
        // Project it onto the board's plane to get a world-space launch point.
        private bool TryGetOriginOnBoardPlane(out Vector3 world)
        {
            world = default;
            if (spawnOrigin == null || boardCamera == null) return false;

            Vector2 screen = RectTransformUtility.WorldToScreenPoint(null, spawnOrigin.position);
            var boardPlane = new Plane(Vector3.forward, boardManager.GridToWorld(0, 0));
            Ray ray = boardCamera.ScreenPointToRay(screen);
            if (!boardPlane.Raycast(ray, out float distance)) return false;

            world = ray.GetPoint(distance);
            return true;
        }
    }
}
