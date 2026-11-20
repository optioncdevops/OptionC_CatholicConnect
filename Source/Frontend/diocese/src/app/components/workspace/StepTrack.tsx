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
    <ol id={id} aria-label={label} className="grid grid-cols-2 gap-y-6 lg:grid-cols-4">
      {steps.map((step, index) => (
        <li key={step.key} className="relative flex min-w-0 flex-col gap-2.5 pr-4">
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
            {index < steps.length - 1 && <span className={cn('mx-2 hidden h-0.5 flex-1 rounded-full lg:block', step.state === 'done' ? 'bg-success-600' : 'bg-line')} aria-hidden />}
          </div>
          <p className={cn('text-base leading-5', step.state === 'done' ? 'text-fg-muted' : 'font-semibold text-fg')}>
            {step.label}
            <span className="sr-only">{step.state === 'done' ? ', done' : step.state === 'next' ? ', next step' : ', to do'}</span>
          </p>
          {step.action && <div>{step.action}</div>}
        </li>
      ))}
    </ol>
  )
}
