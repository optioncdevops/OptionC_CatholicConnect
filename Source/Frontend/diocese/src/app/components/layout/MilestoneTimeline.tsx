import type { ReactNode } from 'react'
import { cn } from '@app/utilities/cn'

/** The state of a milestone: reached, under way, or not reached. */
export type MilestoneState = 'done' | 'pending' | 'none'

export interface MilestoneItem {
  key: string
  /** Id of the node button (`btnTimelineBaptism`). */
  id?: string
  label: string
  /** The short line under the label (a date, "In Preparation"); empty shows `-`. */
  caption?: string
  state: MilestoneState
  icon: ReactNode
  /** The id of the element the node scrolls to when chosen (the milestone's detail card). */
  targetId?: string
}

export interface MilestoneTimelineProps {
  /** Id of the timeline (`tlSacraments`). */
  id?: string
  /** Names the timeline for a screen reader ("Sacrament History"). */
  ariaLabel: string
  items: MilestoneItem[]
  /** The legend under the timeline: the text of each state that is shown (a state without text is left out). */
  legend?: Partial<Record<MilestoneState, string>>
  /** A hint at the end of the legend ("Select a sacrament to jump to its record."). */
  hint?: string
}

const DOT: Record<MilestoneState, string> = {
  done: 'border-primary-600 bg-primary-600 text-white dark:border-primary-400 dark:bg-primary-400 dark:text-primary-950',
  pending: 'border-dashed border-warning-500 bg-surface text-warning-600 dark:bg-surface-raised',
  none: 'border-line bg-surface text-fg-subtle dark:bg-surface-raised',
}

const KEY: Record<MilestoneState, string> = {
  done: 'bg-primary-600 dark:bg-primary-400',
  pending: 'border-2 border-dashed border-warning-500',
  none: 'bg-line',
}

/**
 * A row of milestones on a line (a life's sacraments, the steps of a process): each node is a round icon with its label and a caption, filled when reached,
 * dashed when under way, grey when not; the line is filled up to the last node reached. A node with `targetId` scrolls that element into view. The row
 * scrolls sideways on a narrow screen. Read only; the page decides the states.
 */
export function MilestoneTimeline({ id, ariaLabel, items, legend, hint }: MilestoneTimelineProps) {
  const count = Math.max(items.length, 1)
  const lastDone = items.reduce((last, item, index) => (item.state === 'done' ? index : last), -1)
  const edge = `${String(50 / count)}%`
  const scrollTo = (targetId: string | undefined) => {
    if (targetId) document.getElementById(targetId)?.scrollIntoView({ behavior: 'smooth', block: 'start' })
  }
  return (
    <div className="flex flex-col gap-3">
      <div className="overflow-x-auto pb-1">
        <ol id={id} aria-label={ariaLabel} className="relative grid pt-1" style={{ gridTemplateColumns: `repeat(${String(count)}, minmax(7rem, 1fr))`, minWidth: `${String(count * 7)}rem` }}>
          <span className="absolute top-8 h-0.5 rounded-full bg-line" style={{ left: edge, right: edge }} aria-hidden />
          {lastDone > 0 && <span className="absolute top-8 h-0.5 rounded-full bg-primary-600 dark:bg-primary-400" style={{ left: edge, width: `${String((lastDone / count) * 100)}%` }} aria-hidden />}
          {items.map((item) => (
            <li key={item.key} className="relative flex justify-center">
              <button
                id={item.id}
                type="button"
                onClick={() => { scrollTo(item.targetId) }}
                className="group flex flex-col items-center gap-1.5 rounded-lg px-1.5 pb-1 text-center focus-visible:outline-2 focus-visible:outline-primary-500"
              >
                <span className={cn('relative z-10 flex size-14 items-center justify-center rounded-full border-[3px] transition-shadow group-hover:ring-4 group-hover:ring-primary-100 dark:group-hover:ring-primary-900 [&>svg]:size-6', DOT[item.state])} aria-hidden>{item.icon}</span>
                <span className="text-sm leading-tight font-semibold text-fg">{item.label}</span>
                <span className={cn('text-xs whitespace-nowrap', item.state === 'done' ? 'text-fg' : 'text-fg-muted')}>{item.caption || '-'}</span>
              </button>
            </li>
          ))}
        </ol>
      </div>
      {(legend || hint) && (
        <p className="flex flex-wrap items-center gap-x-4 gap-y-1 text-xs text-fg-muted">
          {(['done', 'pending', 'none'] as const).filter((state) => legend?.[state]).map((state) => (
            <span key={state} className="inline-flex items-center gap-1.5"><i className={cn('inline-block size-2.5 rounded-full', KEY[state])} aria-hidden />{legend?.[state]}</span>
          ))}
          {hint && <span>{hint}</span>}
        </p>
      )}
    </div>
  )
}
