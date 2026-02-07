import { Unity, useUnityContext } from "react-unity-webgl";
import { GameControls } from "./components/GameControls.tsx";
import { HUD } from "./components/HUD.tsx";
import { LoadingScreen } from "./components/LoadingScreen.tsx";
import { useGameState } from "./hooks/useGameState.ts";

/**
 * Unity WebGL build location (served by Vite from /public).
 *
 * Expected directory layout after building Unity WebGL to:
 *   react-ui/public/unity-build/
 *
 * Example (Unity default):
 *   public/unity-build/
 *     - Build/
 *         - Build.loader.js
 *         - Build.data
 *         - Build.framework.js
 *         - Build.wasm
 *
 * If your build outputs different filenames, update UNITY_BUILD_NAME and/or UNITY_BUILD_DIR.
 */
const UNITY_BUILD_DIR = "/unity-build/Build";
const UNITY_BUILD_NAME = "unity-build";

export default function App() {
  const {
    unityProvider,
    isLoaded,
    loadingProgression,
    addEventListener,
    removeEventListener,
    sendMessage,
  } = useUnityContext({
    loaderUrl: `${UNITY_BUILD_DIR}/${UNITY_BUILD_NAME}.loader.js`,
    dataUrl: `${UNITY_BUILD_DIR}/${UNITY_BUILD_NAME}.data`,
    frameworkUrl: `${UNITY_BUILD_DIR}/${UNITY_BUILD_NAME}.framework.js`,
    codeUrl: `${UNITY_BUILD_DIR}/${UNITY_BUILD_NAME}.wasm`,
  });

  const gameState = useGameState(addEventListener, removeEventListener);

  return (
    <div className="game-container">
      {isLoaded === false && (
        <LoadingScreen loadingProgression={loadingProgression} />
      )}

      <Unity className="unity-canvas" unityProvider={unityProvider} />

      <div className="hud-overlay">
        <HUD gameState={gameState} />
      </div>

      <div className="controls-overlay controls">
        <GameControls sendMessage={sendMessage} isUnityLoaded={isLoaded} />
      </div>
    </div>
  );
}
