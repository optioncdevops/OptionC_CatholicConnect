import { useState, type ReactNode } from 'react'
import { Link } from 'react-router-dom'
import { cn } from '@app/utilities/cn'

/** The four series colours of the donut, in the brand palette (each is at least 3:1 on the card in its own theme). */
export type DonutTone = 1 | 2 | 3 | 4

const STROKE: Record<DonutTone, string> = { 1: 'stroke-primary-700 dark:stroke-primary-200', 2: 'stroke-primary-500 dark:stroke-primary-400', 3: 'stroke-primary-300 dark:stroke-primary-600', 4: 'stroke-fg-subtle' }
const MARK: Record<DonutTone, string> = { 1: 'bg-primary-700 dark:bg-primary-200', 2: 'bg-primary-500 dark:bg-primary-400', 3: 'bg-primary-300 dark:bg-primary-600', 4: 'bg-fg-subtle' }

export interface DonutSegment {
  key: string
  label: string
  value: number
  /** The count as text and the share as text ("96", "48%"), already formatted. */
  display: string
  percentLabel: string
  tone: DonutTone
  /** Route of the page behind the category, when the app has one. */
  to?: string
  /** Id of the legend link (`lnkStatPastors`). */
  id?: string
}

export interface DonutChartProps {
  id?: string
  /** The total as text, shown in the middle. */
  totalDisplay: string
  totalLabel: string
  segments: DonutSegment[]
  /** One sentence that says the same as the chart, for people who cannot see it. */
  description: string
}

const GAP = 0.7

/**
 * A donut with the total in the middle and its own legend in one composition: a row per category with its colour, name, count and share. A category of zero stays in the
 * legend (quiet) and has no arc. Hovering or focusing a row dims the other arcs. The chart is an image with a text equivalent; the legend rows are the accessible data.
 */
export function DonutChart({ id, totalDisplay, totalLabel, segments, description }: DonutChartProps) {
  const [active, setActive] = useState<string>()
  const total = segments.reduce((sum, segment) => sum + segment.value, 0)
  const gap = segments.filter((segment) => segment.value > 0).length > 1 ? GAP : 0
  let offset = 25
  const arcs: ReactNode[] = []
  for (const segment of segments) {
    if (segment.value <= 0 || total <= 0) continue
    const share = (segment.value / total) * 100
    const length = Math.max(share - gap, 0.1)
    arcs.push(
      <circle
        key={segment.key}
        cx="18" cy="18" r="15.9155" fill="none" strokeWidth="3.6"
        strokeDasharray={`${String(Math.round(length * 100) / 100)} ${String(Math.round((100 - length) * 100) / 100)}`}
        strokeDashoffset={Math.round(offset * 100) / 100}
        className={cn(STROKE[segment.tone], 'transition-opacity motion-reduce:transition-none', active !== undefined && active !== segment.key && 'opacity-25')}
      />,
    )
    offset -= share
  }
  return (
    <div id={id} className="grid grid-cols-1 items-center gap-5 sm:grid-cols-[10.5rem_1fr]">
      <div className="relative mx-auto size-42">
        <svg viewBox="-1.5 -1.5 39 39" role="img" aria-label={description} className="size-full -rotate-90">{arcs}</svg>
        <div className="absolute inset-0 flex flex-col items-center justify-center text-center">
          <span className="font-sans text-[2.5rem] leading-none font-semibold tracking-tight text-fg tabular-nums">{totalDisplay}</span>
          <span className="mt-1.5 text-xs font-medium tracking-wider text-fg-muted uppercase">{totalLabel}</span>
        </div>
      </div>
      <ul className="min-w-0">
        {segments.map((segment) => (
          <li
            key={segment.key}
            onMouseEnter={() => { setActive(segment.key) }}
            onMouseLeave={() => { setActive(undefined) }}
            onFocus={() => { setActive(segment.key) }}
            onBlur={() => { setActive(undefined) }}
            className="grid grid-cols-[0.625rem_1fr_3.5rem_3rem] items-center gap-3 rounded-sm border-t border-line px-1.5 py-0.5 first:border-t-0 hover:bg-surface-muted"
          >
            <span className={cn('size-2.5 rounded-full', MARK[segment.tone])} aria-hidden />
            {segment.to ? (
              <Link id={segment.id} to={segment.to} className="inline-flex min-h-9 items-center rounded-sm text-base font-medium text-fg underline-offset-4 hover:text-primary-700 hover:underline dark:hover:text-primary-300">{segment.label}</Link>
            ) : (
              <span className={cn('inline-flex min-h-9 items-center text-base font-medium', segment.value === 0 ? 'text-fg-muted' : 'text-fg')}>{segment.label}</span>
            )}
            <span className={cn('text-right font-sans text-lg font-semibold tabular-nums', segment.value === 0 ? 'font-medium text-fg-muted' : 'text-fg')}>{segment.display}</span>
            <span className="text-right text-sm tabular-nums text-fg-muted">{segment.percentLabel}</span>
          </li>
        ))}
      </ul>
    </div>
  )
}