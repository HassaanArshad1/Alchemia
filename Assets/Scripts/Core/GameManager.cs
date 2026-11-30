using System;
using UnityEngine;

namespace Alchemia.Core
{
    public enum GameState
    {
        Menu,
        Playing
    }
    
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public static event Action<GameState> OnStateChanged;

        // The game boots straight into the board (no menu screen yet), so it starts in Playing.
        public GameState CurrentState { get; private set; } = GameState.Playing;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;

            // DontDestroyOnLoad only works on root objects. Detach so the scene can keep
            // GameManager grouped under "Managers" for organization without breaking persistence.
            if (transform.parent != null)
                transform.SetParent(null);
            DontDestroyOnLoad(gameObject);
        }

        public void SetState(GameState newState)
        {
            if (CurrentState == newState) return;

            CurrentState = newState;
            OnStateChanged?.Invoke(newState);
        }

        public void StartGame()
        {
            SetState(GameState.Playing);
        }

        public void ReturnToMenu()
        {
            SetState(GameState.Menu);
        }
    }
}
