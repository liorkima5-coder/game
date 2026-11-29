using System;
using UnityEngine;

namespace SquadRush.Core
{
    public enum GameState
    {
        Boot,
        Home,
        Playing,
        Paused,
        Victory,
        Defeat
    }

    /// <summary>
    /// Global game-flow state machine. Other systems react via <see cref="StateChanged"/>
    /// instead of polling, which keeps gameplay code decoupled from UI / services.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    [DisallowMultipleComponent]
    public sealed class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        /// <summary>(previousState, newState)</summary>
        public static event Action<GameState, GameState> StateChanged;

        [Header("Performance")]
        [SerializeField] private int targetFrameRate = 60;

        [Header("Flow (Phase 1 test helpers — UI replaces these in Phase 4)")]
        [Tooltip("Start the run automatically when the scene loads.")]
        [SerializeField] private bool autoStart = false;
        [Tooltip("In Home state, the first tap/click starts the run.")]
        [SerializeField] private bool tapToStart = true;
        [Tooltip("In Victory/Defeat state, a tap returns to Home (resets the squad).")]
        [SerializeField] private bool tapToReturnHome = true;
        [Tooltip("Ignore taps for this long after a Victory/Defeat so the run-ending drag doesn't instantly skip.")]
        [SerializeField] private float endScreenInputDelay = 0.6f;

        public GameState State { get; private set; } = GameState.Boot;
        public bool IsPlaying => State == GameState.Playing;

        private float _stateEnteredTime;

        // Static events survive "Enter Play Mode Options" (domain reload disabled). Reset them explicitly.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
            StateChanged = null;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = targetFrameRate;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
        }

        private void Start()
        {
            ChangeState(GameState.Home);
            if (autoStart) StartRun();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            switch (State)
            {
                case GameState.Home:
                    if (tapToStart && PointerInput.WasPressedThisFrame) StartRun();
                    break;

                case GameState.Victory:
                case GameState.Defeat:
                    if (tapToReturnHome &&
                        Time.unscaledTime - _stateEnteredTime > endScreenInputDelay &&
                        PointerInput.WasPressedThisFrame)
                    {
                        ReturnToHome();
                    }
                    break;
            }
        }

        // Mobile: auto-pause when the app goes to background.
        private void OnApplicationPause(bool paused)
        {
            if (paused && State == GameState.Playing) PauseGame();
        }

        // ───────────────────────── Public API ─────────────────────────

        public void StartRun()
        {
            if (State != GameState.Home) return;
            ChangeState(GameState.Playing);
        }

        public void PauseGame()
        {
            if (State != GameState.Playing) return;
            ChangeState(GameState.Paused);
        }

        public void ResumeGame()
        {
            if (State != GameState.Paused) return;
            ChangeState(GameState.Playing);
        }

        public void CompleteLevel()
        {
            if (State != GameState.Playing) return;
            ChangeState(GameState.Victory);
        }

        public void FailLevel()
        {
            if (State != GameState.Playing) return;
            ChangeState(GameState.Defeat);
        }

        /// <summary>Used by Revive (Phase 4/5): Defeat → Playing without resetting the level.</summary>
        public void Revive()
        {
            if (State != GameState.Defeat) return;
            ChangeState(GameState.Playing);
        }

        public void ReturnToHome()
        {
            if (State == GameState.Home) return;
            ChangeState(GameState.Home);
        }

        // ───────────────────────── Internals ─────────────────────────

        private void ChangeState(GameState next)
        {
            if (State == next) return;

            GameState previous = State;
            State = next;
            _stateEnteredTime = Time.unscaledTime;

            Time.timeScale = next == GameState.Paused ? 0f : 1f;

            StateChanged?.Invoke(previous, next);

#if UNITY_EDITOR
            Debug.Log($"[GameManager] {previous} → {next}");
#endif
        }
    }
}
