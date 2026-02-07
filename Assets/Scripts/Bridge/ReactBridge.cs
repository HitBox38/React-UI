using System.Runtime.InteropServices;
using UnityEngine;

namespace ReactUI.Bridge
{
    /// <summary>
    /// WebGL bridge between Unity and a React overlay hosted in the same browser tab.
    ///
    /// Direction 1 (Unity -> React):
    /// - Unity calls <see cref="BroadcastState"/> with a serializable payload.
    /// - In WebGL builds, the payload is forwarded into JavaScript via a .jslib plugin
    ///   function (<c>SendGameStateToReact</c>), which dispatches a React event.
    ///
    /// Direction 2 (React -> Unity):
    /// - React calls Unity via react-unity-webgl's <c>sendMessage</c>.
    /// - Those messages target a GameObject named "ReactBridge" and invoke the public
    ///   methods on this component (e.g. <see cref="OnPauseCommand"/>).
    ///
    /// This is intentionally small, explicit, and defensive. It is glue code, not a framework.
    /// </summary>
    public sealed class ReactBridge : MonoBehaviour
    {
        public const string BridgeObjectName = "ReactBridge";

        private static ReactBridge instance;

        /// <summary>
        /// Singleton instance of the ReactBridge.
        /// </summary>
        public static ReactBridge Instance => instance;

        [Header("Diagnostics")]
        [SerializeField] private bool logPayloadInEditor = true;

        [DllImport("__Internal")]
        private static extern void SendGameStateToReact(string json);

        /// <summary>
        /// Ensures there is a <see cref="ReactBridge"/> in the scene. Safe to call anytime.
        /// </summary>
        public static ReactBridge EnsureExists()
        {
            if (instance != null) return instance;

            instance = FindFirstObjectByType<ReactBridge>();
            if (instance != null) return instance;

            GameObject go = new GameObject(BridgeObjectName);
            instance = go.AddComponent<ReactBridge>();
            return instance;
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
            DontDestroyOnLoad(gameObject);

            // react-unity-webgl targets by GameObject name for sendMessage().
            // Enforce the correct name at runtime to reduce setup footguns.
            if (gameObject.name != BridgeObjectName)
            {
                gameObject.name = BridgeObjectName;
            }
        }

        private void OnDestroy()
        {
            if (instance == this)
            {
                instance = null;
            }
        }

        /// <summary>
        /// Broadcasts the current game state to the React overlay.
        /// </summary>
        public void BroadcastState(GameStateData state)
        {
            string json = JsonUtility.ToJson(state);

#if UNITY_WEBGL && !UNITY_EDITOR
            // In WebGL builds, the .jslib implementation will dispatch a React event.
            SendGameStateToReact(json);
#else
            if (logPayloadInEditor)
            {
                Debug.Log($"[ReactBridge] Would send GameStateUpdate payload: {json}");
            }
#endif
        }

        // ---- React -> Unity commands ---------------------------------------------------------

        /// <summary>
        /// React calls this via sendMessage(\"ReactBridge\", \"OnPauseCommand\").
        /// </summary>
        public void OnPauseCommand()
        {
            GameManager.Instance.SetGameState(GameState.Paused);
        }

        /// <summary>
        /// React calls this via sendMessage(\"ReactBridge\", \"OnResumeCommand\").
        /// </summary>
        public void OnResumeCommand()
        {
            GameManager.Instance.SetGameState(GameState.Playing);
        }

        /// <summary>
        /// React calls this via sendMessage(\"ReactBridge\", \"OnRestartCommand\").
        /// </summary>
        public void OnRestartCommand()
        {
            GameManager.Instance.ResetCoins();
            GameManager.Instance.SetGameState(GameState.Playing);
        }
    }
}

