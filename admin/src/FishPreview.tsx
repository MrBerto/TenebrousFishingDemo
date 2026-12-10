import { FishSize } from './fish.ts'

/** A fish outline in the chosen tint, drawn at its smallest and largest size (W4: preview on the edit form). */
export function FishPreview({ tint, minSize, maxSize }: { tint: string; minSize: number; maxSize: number }) {
  const scale = (size: number) => Math.min(Math.max(size, FishSize.smallest), FishSize.largest) / FishSize.largest
  return (
    <div className="preview" aria-label={`Preview: ${tint}, ${minSize} to ${maxSize} times normal size`}>
      <FishShape tint={tint} scale={scale(minSize)} />
      <FishShape tint={tint} scale={scale(maxSize)} />
    </div>
  )
}

function FishShape({ tint, scale }: { tint: string; scale: number }) {
  return (
    <svg viewBox="0 0 120 60" width={120 * scale} height={60 * scale} role="img" aria-hidden="true">
      <path
        d="M10 30 C30 5, 75 5, 95 30 C75 55, 30 55, 10 30 Z M95 30 L118 12 L112 30 L118 48 Z"
        fill={tint}
        stroke="currentColor"
        strokeWidth={2 / Math.max(scale, 0.3)}
      />
      <circle cx="28" cy="26" r="3" fill="currentColor" />
    </svg>
  )
}
