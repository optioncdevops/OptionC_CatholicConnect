import { cn } from '@app/utilities/cn'

export interface ProgressRingProps {
  value: number
  max: number
  /** The text in the middle ("2/4"). */
  label: string
  /** What the ring says to a screen reader ("2 of 4 setup steps done"). */
  description: string
}

const RADIUS = 20
const CIRCUMFERENCE = 2 * Math.PI * RADIUS

/** A compact circular progress indicator (48 px) with a short text in the middle. A ring with nothing done shows only its track and a dot. */
export function ProgressRing({ value, max, label, description }: ProgressRingProps) {
  const done = max > 0 ? Math.min(Math.max(value, 0), max) / max : 0
  return (
    <svg viewBox="0 0 48 48" role="img" aria-label={description} className="size-12 shrink-0">
      <circle cx="24" cy="24" r={RADIUS} fill="none" strokeWidth="6" className="stroke-primary-100 dark:stroke-primary-900" />
      <circle
        cx="24" cy="24" r={RADIUS} fill="none" strokeWidth="6" strokeLinecap="round"
        strokeDasharray={`${String(Math.round(CIRCUMFERENCE * done * 10) / 10)} ${String(Math.round(CIRCUMFERENCE * 10) / 10)}`}
        transform="rotate(-90 24 24)"
        className={cn('stroke-primary-600 dark:stroke-primary-300')}
      />
      <text x="24" y="28.5" textAnchor="middle" className="fill-fg font-sans text-[13px] font-bold">{label}</text>
    </svg>
  )
}