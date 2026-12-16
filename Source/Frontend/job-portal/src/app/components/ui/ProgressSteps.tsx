import { AlertCircle, Check } from '@app/components/icons/fontAwesome'
import { cn } from '@app/utilities/cn'

/** The state of one line of a `ProgressSteps` list. */
export type ProgressStepState = 'pending' | 'active' | 'done' | 'failed'

export interface ProgressStepItem {
  key: string
  /** Name of the step ("Organization Registered"). */
  label: string
  state: ProgressStepState
  /** The count shown at the right of the name ("3 / 12"); empty shows none. */
  count?: string
  /** The word of the state ("In Progress"); the page writes it. */
  stateText: string
  /** 0 to 100 share of the step done; `null` shows a pulsing bar (under way, total not known); `undefined` shows no bar. */
  percent?: number | null
  /** The line under the bar while the step is active ("Now syncing - Mary Beck"). */
  detail?: string
  /** A red line under the step ("2 failed"). */
  problem?: string
}

export interface ProgressStepsProps {
  /** Id of the list (`stepsCfrSync`); a step's bar gets `{id}{Key}`. */
  id?: string
  /** Names the list for a screen reader. */
  ariaLabel: string
  steps: ProgressStepItem[]
}

const CIRCLE: Record<ProgressStepState, string> = {
  pending: 'border-line bg-surface text-fg-subtle',
  active: 'border-primary-600 bg-primary-50 text-primary-700 shadow-[0_0_0_4px_rgba(37,99,235,0.12)] dark:bg-primary-950 dark:text-primary-200',
  done: 'border-success-600 bg-success-600 text-white',
  failed: 'border-danger-600 bg-danger-600 text-white',
}

const BAR: Record<ProgressStepState, string> = { pending: 'bg-line', active: 'bg-primary-600', done: 'bg-success-600', failed: 'bg-danger-600' }

const STATE_TEXT: Record<ProgressStepState, string> = { pending: 'text-fg-subtle', active: 'text-primary-700 dark:text-primary-200', done: 'text-success-700 dark:text-success-400', failed: 'text-danger-600' }

const CARD: Record<ProgressStepState, string> = {
  pending: 'border-line bg-surface opacity-70',
  active: 'border-primary-200 bg-primary-50/60 dark:border-primary-900 dark:bg-primary-950/30',
  done: 'border-success-200 bg-success-50/40 dark:border-success-900 dark:bg-success-950/20',
  failed: 'border-danger-200 bg-danger-50/60 dark:border-danger-900 dark:bg-danger-950/30',
}

/**
 * The steps of a process that runs one after another (a sync, an import), top to bottom: a round marker on a connector (its number while waiting, a turning ring while under way, a check when done, an alert
 * when failed), and beside it a card with the step name, its count and state word, its own progress bar, the item being worked on now and a red problem line. Read only; the page decides every state and text.
 */
export function ProgressSteps({ id, ariaLabel, steps }: ProgressStepsProps) {
  return (
    <ol id={id} aria-label={ariaLabel} className="m-0 list-none p-0">
      {steps.map((step, index) => {
        const showBar = step.percent !== undefined && (step.state === 'active' || step.state === 'failed' || step.state === 'done')
        return (
          <li key={step.key} className="relative flex gap-4">
            {index < steps.length - 1 && <span aria-hidden className={cn('absolute top-9 left-[17px] h-[calc(100%-1.25rem)] w-0.5 rounded-full', step.state === 'done' ? 'bg-success-600' : 'bg-line')} />}
            <span aria-hidden className={cn('relative z-10 mt-1 flex size-9 shrink-0 items-center justify-center rounded-full border-2 text-sm font-bold transition-colors duration-300', CIRCLE[step.state])}>
              {step.state === 'done' && <Check className="size-4" />}
              {step.state === 'failed' && <AlertCircle className="size-4" />}
              {step.state === 'active' && <span className="loader-ring size-5" />}
              {step.state === 'pending' && index + 1}
            </span>
            <div className={cn('mb-3 min-w-0 flex-1 rounded-xl border px-4 py-3 transition-colors duration-300', CARD[step.state])}>
              <div className="flex flex-wrap items-center justify-between gap-x-3 gap-y-1">
                <p className="text-sm font-semibold text-fg">{step.label}</p>
                <div className="flex items-center gap-3">
                  {step.count && <span className="text-sm font-bold tabular-nums text-fg">{step.count}</span>}
                  <span className={cn('text-xs font-semibold tracking-wide uppercase', STATE_TEXT[step.state])}>{step.stateText}</span>
                </div>
              </div>
              {showBar && (
                <div className="mt-2.5 flex items-center gap-3">
                  <div id={id && `${id}${step.key}`} role="progressbar" aria-label={`${step.label} progress`} aria-valuemin={0} aria-valuemax={100} aria-valuenow={step.percent ?? undefined} className="h-2 flex-1 overflow-hidden rounded-full bg-surface-muted">
                    <div className={cn('h-full rounded-full transition-all duration-500', BAR[step.state], step.percent === null && 'w-2/5 animate-pulse')} style={step.percent === null ? undefined : { width: `${String(step.percent)}%` }} />
                  </div>
                  {step.percent !== null && step.percent !== undefined && <span className="w-10 text-right text-xs font-semibold tabular-nums text-fg-muted">{`${String(step.percent)}%`}</span>}
                </div>
              )}
              {step.detail && <p className="mt-1.5 truncate text-xs text-fg-muted">{step.detail}</p>}
              {step.problem && <p className="mt-1.5 text-xs font-medium text-danger-600">{step.problem}</p>}
            </div>
          </li>
        )
      })}
    </ol>
  )
}
