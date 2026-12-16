using System;
using UnityEngine;

namespace TheDescent.Core
{
    /// <summary>
    /// The high-level states the game can be in. Other systems read this to decide
    /// whether they should react to input (e.g. the player cannot walk during dialogue).
    /// </summary>
    public enum GameState
    {
        Playing,
        Dialogue,
        Paused,
        Cutscene,   // elevator ride, scripted moments
        GameOver,
        Ending,
        MainMenu    // title screen over the live scene
    }

    /// <summary>
    /// Single source of truth for the current game state.
    /// Handles cursor locking and time scale so no other script has to.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class GameStateManager : MonoBehaviour
    {
        public static GameStateManager Instance { get; private set; }

        [SerializeField] private GameState startState = GameState.Playing;

        public GameState State { get; private set; }
        public GameState PreviousState { get; private set; }

        /// <summary>Raised with (previous, current) every time the state changes.</summary>
        public event Action<GameState, GameState> StateChanged;

        public bool IsPlaying => State == GameState.Playing;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            State = startState;
            ApplyStateSideEffects(State);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void SetState(GameState newState)
        {
            if (newState == State) return;
            PreviousState = State;
            State = newState;
            ApplyStateSideEffects(newState);
            StateChanged?.Invoke(PreviousState, newState);
        }

        /// <summary>Return to whatever state we were in before (used when closing pause).</summary>
        public void RestorePreviousState() => SetState(PreviousState);

        private static void ApplyStateSideEffects(GameState state)
        {
            // Only Paused / GameOver freeze time. Dialogue keeps the world alive (NPCs breathe, lights flicker).
            Time.timeScale = state == GameState.Paused || state == GameState.GameOver ? 0f : 1f;

            // In free-roam the mouse drives the camera, so the cursor is hidden and locked.
            bool needsCursor = state != GameState.Playing && state != GameState.Cutscene;
            Cursor.lockState = needsCursor ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = needsCursor;
        }
    }
}
