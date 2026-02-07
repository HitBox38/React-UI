using System;
using UnityEngine;
using ReactUI.Bridge;

namespace ReactUI
{
    /// <summary>
    /// Singleton GameManager that tracks global game state.
    /// Acts as the central hub for game data that will later be synced to the React UI.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        #region Singleton

        private static GameManager instance;

        /// <summary>
        /// The singleton instance of GameManager.
        /// </summary>
        public static GameManager Instance
        {
            get
            {
                if (instance == null)
                {
                    instance = FindFirstObjectByType<GameManager>();

                    if (instance == null)
                    {
                        GameObject go = new GameObject("GameManager");
                        instance = go.AddComponent<GameManager>();
                    }
                }
                return instance;
            }
        }

        #endregion

        #region Events

        /// <summary>
        /// Fired when the total coin count changes. Passes the new total.
        /// </summary>
        public static event Action<int> OnTotalCoinsChanged;

        /// <summary>
        /// Fired when the game state changes. For future React UI integration.
        /// </summary>
        public static event Action<GameState> OnGameStateChanged;

        #endregion

        #region Game State

        [Header("Game State")]
        [SerializeField] private int totalCoins = 0;
        [SerializeField] private GameState currentState = GameState.Playing;

        [Header("Diagnostics")]
        [SerializeField] private bool enablePerformanceLogging = true;

        [Header("React Overlay (WebGL)")]
        [SerializeField] private bool enableReactBridge = true;

        private ReactBridge reactBridge;

        /// <summary>
        /// The total number of coins collected in the game.
        /// </summary>
        public int TotalCoins => totalCoins;

        /// <summary>
        /// The current game state.
        /// </summary>
        public GameState CurrentState => currentState;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            // Implement singleton pattern
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
            DontDestroyOnLoad(gameObject);

            Initialize();
        }

        private void OnDestroy()
        {
            if (instance == this)
            {
                instance = null;
            }
        }

        #endregion

        #region Initialization

        private void Initialize()
        {
            totalCoins = 0;
            currentState = GameState.Playing;

            if (enablePerformanceLogging)
            {
                PerformanceLogger.EnsureExists();
            }

            if (enableReactBridge)
            {
                // Cache the bridge reference so we don't do repeated scene searches.
                // This also reduces setup footguns by auto-creating the bridge when missing.
                reactBridge = ReactBridge.EnsureExists();
            }

            Debug.Log("[GameManager] Initialized. Ready for React UI connection.");
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// Adds coins to the total count.
        /// </summary>
        /// <param name="amount">Number of coins to add.</param>
        public void AddCoins(int amount)
        {
            if (amount <= 0) return;

            totalCoins += amount;

            Debug.Log($"[GameManager] Total Coins: {totalCoins}");

            OnTotalCoinsChanged?.Invoke(totalCoins);

            // Future: Send to React UI via WebSocket
            BroadcastStateToUI();
        }

        /// <summary>
        /// Resets all coins to zero.
        /// </summary>
        public void ResetCoins()
        {
            totalCoins = 0;

            Debug.Log($"[GameManager] Coins reset. Total: {totalCoins}");

            OnTotalCoinsChanged?.Invoke(totalCoins);
            BroadcastStateToUI();
        }

        /// <summary>
        /// Changes the game state.
        /// </summary>
        /// <param name="newState">The new game state.</param>
        public void SetGameState(GameState newState)
        {
            if (currentState == newState) return;

            GameState oldState = currentState;
            currentState = newState;

            Debug.Log($"[GameManager] State changed: {oldState} -> {newState}");

            OnGameStateChanged?.Invoke(newState);
            BroadcastStateToUI();
        }

        /// <summary>
        /// Gets the current game state as a serializable object for React UI.
        /// </summary>
        /// <returns>A GameStateData object containing the current state.</returns>
        public GameStateData GetStateForUI()
        {
            return new GameStateData
            {
                totalCoins = totalCoins,
                gameState = currentState.ToString(),
                timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
            };
        }

        #endregion

        #region React UI Bridge (Future Implementation)

        /// <summary>
        /// Broadcasts the current game state to the React UI.
        /// This is a placeholder for the future WebSocket implementation.
        /// </summary>
        private void BroadcastStateToUI()
        {
            if (!enableReactBridge) return;

            if (reactBridge == null)
            {
                reactBridge = ReactBridge.EnsureExists();
            }

            reactBridge.BroadcastState(GetStateForUI());
        }

        #endregion
    }

    #region Data Structures

    /// <summary>
    /// Enum representing possible game states.
    /// </summary>
    public enum GameState
    {
        MainMenu,
        Playing,
        Paused,
        GameOver,
        Victory
    }

    /// <summary>
    /// Serializable data structure for sending game state to React UI.
    /// </summary>
    [Serializable]
    public struct GameStateData
    {
        public int totalCoins;
        public string gameState;
        public long timestamp;
    }

    #endregion
}
