import type { GameStateData } from "../types/game";

type HUDProps = {
  gameState: GameStateData | null;
};

function formatTimestamp(ms: number): string {
  // Keep it human-friendly without pulling in date libraries.
  const date = new Date(ms);
  if (Number.isNaN(date.getTime())) return "—";
  return date.toLocaleTimeString();
}

export function HUD({ gameState }: HUDProps) {
  const coins = gameState?.totalCoins ?? null;
  const state = gameState?.gameState ?? null;
  const timestamp = gameState?.timestamp ?? null;

  return (
    <div className="panel hud-panel">
      <div className="hud-title">React Overlay</div>

      <div className="hud-row">
        <span className="hud-label">Coins</span>
        <span className="hud-value">{coins ?? "—"}</span>
      </div>

      <div className="hud-row">
        <span className="hud-label">State</span>
        <span className="hud-value">{state ?? "—"}</span>
      </div>

      <div className="hud-row">
        <span className="hud-label">Updated</span>
        <span className="hud-value">
          {timestamp != null ? formatTimestamp(timestamp) : "—"}
        </span>
      </div>

      {gameState == null && (
        <div className="hud-hint">
          Waiting for Unity to dispatch <code>GameStateUpdate</code>…
        </div>
      )}
    </div>
  );
}

