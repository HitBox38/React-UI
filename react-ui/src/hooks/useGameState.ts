import { useCallback, useEffect, useState } from "react";
import type { GameState, GameStateData } from "../types/game";

type ReactUnityEventParameterType = string | number | undefined;

export type UnityAddEventListener = (
  eventName: string,
  callback: (...parameters: ReactUnityEventParameterType[]) => void
) => void;

export type UnityRemoveEventListener = UnityAddEventListener;

const allowedGameStates: ReadonlySet<GameState> = new Set([
  "MainMenu",
  "Playing",
  "Paused",
  "GameOver",
  "Victory",
]);

function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === "object" && value !== null;
}

function parseGameStateData(json: string): GameStateData | null {
  let raw: unknown;
  try {
    raw = JSON.parse(json);
  } catch (err) {
    console.warn("[useGameState] Failed to parse GameStateUpdate JSON:", err, json);
    return null;
  }

  if (!isRecord(raw)) {
    console.warn("[useGameState] GameStateUpdate is not an object:", raw);
    return null;
  }

  const totalCoins = raw.totalCoins;
  const gameState = raw.gameState;
  const timestamp = raw.timestamp;

  if (typeof totalCoins !== "number" || Number.isFinite(totalCoins) === false) {
    console.warn("[useGameState] Invalid totalCoins:", totalCoins);
    return null;
  }

  if (typeof timestamp !== "number" || Number.isFinite(timestamp) === false) {
    console.warn("[useGameState] Invalid timestamp:", timestamp);
    return null;
  }

  if (typeof gameState !== "string" || allowedGameStates.has(gameState as GameState) === false) {
    console.warn("[useGameState] Invalid gameState:", gameState);
    return null;
  }

  return {
    totalCoins,
    gameState: gameState as GameState,
    timestamp,
  };
}

/**
 * Subscribes to Unity -> React \"GameStateUpdate\" events and returns the latest parsed state.
 */
export function useGameState(
  addEventListener: UnityAddEventListener,
  removeEventListener: UnityRemoveEventListener
): GameStateData | null {
  const [gameState, setGameState] = useState<GameStateData | null>(null);

  const handleGameStateUpdate = useCallback(
    (...parameters: ReactUnityEventParameterType[]) => {
      const [json] = parameters;

      if (typeof json !== "string") {
        // If Unity sent something unexpected, fail loudly in logs but don't break the UI.
        console.warn(
          "[useGameState] GameStateUpdate payload is not a string. Did Unity send JSON?",
          json
        );
        return;
      }

      const parsed = parseGameStateData(json);
      if (parsed == null) return;

      setGameState(parsed);
    },
    []
  );

  useEffect(() => {
    addEventListener("GameStateUpdate", handleGameStateUpdate);
    return () => {
      removeEventListener("GameStateUpdate", handleGameStateUpdate);
    };
  }, [addEventListener, removeEventListener, handleGameStateUpdate]);

  return gameState;
}

