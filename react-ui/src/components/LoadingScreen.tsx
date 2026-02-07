type LoadingScreenProps = {
  /**
   * Value from react-unity-webgl: 0.0 to 1.0
   */
  loadingProgression: number;
};

function clamp01(value: number): number {
  if (Number.isFinite(value) === false) return 0;
  if (value < 0) return 0;
  if (value > 1) return 1;
  return value;
}

export function LoadingScreen({ loadingProgression }: LoadingScreenProps) {
  const percentage = Math.round(clamp01(loadingProgression) * 100);

  return (
    <div className="loading-overlay" role="status" aria-live="polite">
      <div className="loading-card">
        <div className="loading-title">Loading Unity…</div>
        <div className="loading-bar" aria-hidden="true">
          <div
            className="loading-barFill"
            style={{ width: `${percentage}%` }}
          />
        </div>
        <div className="loading-percent">{percentage}%</div>
      </div>
    </div>
  );
}

