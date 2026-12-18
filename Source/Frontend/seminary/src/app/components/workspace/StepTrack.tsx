import type { ReactNode } from 'react'
import { Check } from '@app/components/icons/fontAwesome'
import { cn } from '@app/utilities/cn'

export type StepState = 'done' | 'next' | 'todo'

export interface StepTrackItem {
  key: string
  label: string
  state: StepState
  /** What to do for an open step (a small Add button). */
  action?: ReactNode
}

export interface StepTrackProps {
  id?: string
  /** Accessible name of the list ("Diocese Setup Steps"). */
  label: string
  steps: StepTrackItem[]
}

/**
 * A horizontal step tracker: circles joined by a rounded line (a done step a green tick, the next one a solid violet circle with a soft halo, the rest grey), the label
 * under each and an optional action for an open step. The line after a done step is green.
 */
export function StepTrack({ id, label, steps }: StepTrackProps) {
  return (
    <ol id={id} aria-label={label} className="mt-4 grid grid-cols-1 gap-y-5 border-t border-line pt-5 sm:grid-cols-2 lg:grid-cols-4">
      {steps.map((step, index) => (
        <li key={step.key} className="relative flex min-w-0 flex-col gap-3">
          <div className="flex items-center">
            <span
              className={cn(
                'relative z-10 flex size-9 shrink-0 items-center justify-center rounded-full text-sm font-semibold',
                step.state === 'done' && 'bg-success-600 text-white shadow-[0_0_0_4px] shadow-success-500/15',
                step.state === 'next' && 'bg-primary-600 text-white shadow-[0_0_0_5px] shadow-primary-500/20',
                step.state === 'todo' && 'bg-surface-muted text-fg-muted ring-1 ring-line',
              )}
              aria-hidden
            >
              {step.state === 'done' ? <Check className="size-4" /> : String(index + 1)}
            </span>
            {index < steps.length - 1 && <span className={cn('mx-3 hidden h-0.5 flex-1 rounded-full lg:block', step.state === 'done' ? 'bg-success-600' : 'bg-line')} aria-hidden />}
          </div>
          <div className="flex min-w-0 flex-col gap-0.5 pr-4">
            <p className={cn('text-sm font-semibold leading-5', step.state === 'todo' ? 'text-fg-muted' : 'text-fg')}>
              {step.label}
              <span className="sr-only">{step.state === 'done' ? ', done' : step.state === 'next' ? ', next step' : ', to do'}</span>
            </p>
            <p className={cn('text-xs leading-4', step.state === 'done' ? 'text-success-600' : step.state === 'next' ? 'text-primary-600' : 'text-fg-muted')} aria-hidden>
              {step.state === 'done' ? 'Completed' : step.state === 'next' ? 'Next step' : 'Pending'}
            </p>
          </div>
          {step.action && <div className="pr-4">{step.action}</div>}
        </li>
      ))}
    </ol>
  )
}
