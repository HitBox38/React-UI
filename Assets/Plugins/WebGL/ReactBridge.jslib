/*
 * ReactBridge.jslib
 *
 * Unity WebGL -> React communication bridge.
 *
 * This file is used by Unity's WebGL builds to call JavaScript functions.
 * We forward Unity state updates into React via react-unity-webgl's global
 * event dispatch function: window.dispatchReactUnityEvent(eventName, ...params)
 *
 * IMPORTANT:
 * - This code only executes in WebGL builds.
 * - In the Unity Editor / Standalone builds, the C# code logs instead.
 */

mergeInto(LibraryManager.library, {
  /**
   * Send a JSON-encoded game state payload to the React overlay.
   *
   * @param {number} jsonPtr - Pointer to a UTF8 string in WASM memory.
   */
  SendGameStateToReact: function (jsonPtr) {
    var json = "";
    try {
      json = UTF8ToString(jsonPtr);
    } catch (e) {
      console.warn("[ReactBridge] Failed to decode UTF8 string:", e);
      return;
    }

    try {
      if (typeof window !== "undefined" && typeof window.dispatchReactUnityEvent === "function") {
        window.dispatchReactUnityEvent("GameStateUpdate", json);
        return;
      }

      console.warn(
        "[ReactBridge] window.dispatchReactUnityEvent is not available yet. Dropping GameStateUpdate payload.",
        json
      );
    } catch (e2) {
      console.warn("[ReactBridge] Failed to dispatch GameStateUpdate:", e2, json);
    }
  },
});

