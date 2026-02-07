type SendMessage = (
  gameObjectName: string,
  methodName: string,
  parameter?: string | number
) => void;

type GameControlsProps = {
  sendMessage: SendMessage;
  isUnityLoaded: boolean;
};

function safeSend(sendMessage: SendMessage, methodName: string) {
  try {
    sendMessage("ReactBridge", methodName);
  } catch (err) {
    console.warn(`[GameControls] Failed to send ${methodName} to Unity:`, err);
  }
}

export function GameControls({ sendMessage, isUnityLoaded }: GameControlsProps) {
  return (
    <div className="panel controls-panel">
      <div className="controls-title">Controls</div>

      <div className="controls-buttons">
        <button
          type="button"
          className="btn"
          onClick={() => safeSend(sendMessage, "OnPauseCommand")}
          disabled={!isUnityLoaded}
        >
          Pause
        </button>

        <button
          type="button"
          className="btn"
          onClick={() => safeSend(sendMessage, "OnResumeCommand")}
          disabled={!isUnityLoaded}
        >
          Resume
        </button>

        <button
          type="button"
          className="btn btn-danger"
          onClick={() => safeSend(sendMessage, "OnRestartCommand")}
          disabled={!isUnityLoaded}
        >
          Restart
        </button>
      </div>

      {!isUnityLoaded && (
        <div className="controls-hint">Unity not loaded yet.</div>
      )}
    </div>
  );
}

