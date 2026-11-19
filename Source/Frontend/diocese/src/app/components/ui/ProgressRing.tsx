export interface ProgressRingProps {
  value: number
  max: number
  /** Diameter in px. */
  size?: number
  /** Short text in the centre (for example "2/4"). */
  label: string
  /** Accessible name of the ring ("Setup Progress"). */
  name: string
}

/** A circular progress meter: a quiet track, a bronze arc that fills clockwise and a short label in the centre. */
export function ProgressRing({ value, max, size = 72, label, name }: ProgressRingProps) {
  const stroke = 7
  const radius = (size - stroke) / 2
  const circumference = 2 * Math.PI * radius
  const fraction = max > 0 ? Math.min(1, Math.max(0, value / max)) : 0
  return (
    <div role="progressbar" aria-label={name} aria-valuemin={0} aria-valuemax={max} aria-valuenow={value} className="relative shrink-0" style={{ width: size, height: size }}>
      <svg width={size} height={size} viewBox={`0 0 ${size} ${size}`} className="-rotate-90" aria-hidden>
        <circle cx={size / 2} cy={size / 2} r={radius} fill="none" strokeWidth={stroke} className="stroke-surface-muted" />
        <circle cx={size / 2} cy={size / 2} r={radius} fill="none" strokeWidth={stroke} strokeLinecap="round" strokeDasharray={circumference} strokeDashoffset={circumference * (1 - fraction)} className="stroke-gold-500 transition-[stroke-dashoffset] duration-700" />
      </svg>
      <span className="absolute inset-0 flex items-center justify-center font-heading text-lg font-medium text-fg tabular-nums">{label}</span>
    </div>
  )
}
