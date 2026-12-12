import { useId, type ReactNode } from 'react'

export interface CandlePanelProps {
  /** Bold line on the panel (`Light a candle`, `Your candle is lit`). */
  title: string
  /** The line under it. */
  subtitle?: string
  /** The label of the button on the right of the caption. */
  actionLabel?: string
  actionIcon?: ReactNode
  actionDisabled?: boolean
  onAction?: () => void
}

/** A dark violet panel with a votive candle whose flame breathes, a caption and one action: the right half of the Today hero. */
export function CandlePanel({ title, subtitle, actionLabel, actionIcon, actionDisabled, onAction }: CandlePanelProps) {
  const uid = useId().replace(/:/g, '')
  const glowId = `candleGlow${uid}`
  const glassId = `candleGlass${uid}`
  return (
    <div role="img" aria-label="A lit votive candle" className="relative min-h-[17.5rem] bg-[radial-gradient(circle_at_50%_38%,#4b2a7a_0,#2a1840_55%,#160c24_100%)] max-lg:min-h-[13.75rem]">
      <svg viewBox="0 0 400 280" preserveAspectRatio="xMidYMid slice" className="absolute inset-0 size-full" aria-hidden>
        <defs>
          <radialGradient id={glowId} cx=".5" cy=".42" r=".35">
            <stop offset="0" stopColor="#ffd56b" stopOpacity=".55" />
            <stop offset="1" stopColor="#ffd56b" stopOpacity="0" />
          </radialGradient>
          <linearGradient id={glassId} x1="0" x2="1">
            <stop offset="0" stopColor="#7a3fb8" stopOpacity=".85" />
            <stop offset=".5" stopColor="#b48ae6" stopOpacity=".7" />
            <stop offset="1" stopColor="#6a33a8" stopOpacity=".85" />
          </linearGradient>
        </defs>
        <circle cx="200" cy="118" r="130" fill={`url(#${glowId})`} className="candle-glow" />
        <ellipse cx="200" cy="236" rx="70" ry="10" fill="#000" opacity=".35" />
        <path d="M150 140h100l-6 96h-88z" fill={`url(#${glassId})`} />
        <path d="M150 140h100" stroke="#e4d2fb" strokeWidth="3" opacity=".7" />
        <rect x="166" y="150" width="68" height="70" rx="4" fill="#fdf8ee" opacity=".92" />
        <rect x="198" y="118" width="4" height="34" fill="#3a2a1a" />
        <g className="candle-flame">
          <path d="M200 70c-16 18-16 38 0 48 16-10 16-30 0-48z" fill="#ffc53d" />
          <path d="M200 88c-7 9-7 19 0 24 7-5 7-15 0-24z" fill="#fff4cf" />
        </g>
      </svg>
      <div className="absolute inset-x-4 bottom-3.5 flex flex-wrap items-end justify-between gap-2.5 text-sm text-[#efe6ff]">
        <span>
          <b className="block text-base text-white">{title}</b>
          {subtitle}
        </span>
        {actionLabel ? (
          <button id="btnLightCandle" type="button" disabled={actionDisabled} onClick={onAction} className="inline-flex min-h-[2.375rem] items-center gap-2 rounded-md border border-white/30 bg-white/15 px-3 font-semibold text-white hover:bg-white/25 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-white disabled:cursor-default disabled:opacity-80 disabled:hover:bg-white/15 [&>svg]:size-4">
            {actionIcon}
            {actionLabel}
          </button>
        ) : null}
      </div>
    </div>
  )
}
