export type GameState = "MainMenu" | "Playing" | "Paused" | "GameOver" | "Victory";

/**
 * Mirrors Unity's ReactUI.GameStateData struct:
 * - Assets/Scripts/GameManager.cs
 */
export interface GameStateData {
  totalCoins: number;
  gameState: GameState;
  timestamp: number;
}

