import { Check } from '@app/components/icons/fontAwesome'
import { cn } from '@app/utilities/cn'

export interface StepperProps {
  steps: string[]
  /** Zero-based index of the current step. */
  current: number
  /** When set, each step other than the current one is a button that opens it (the caller decides what a jump checks). */
  onStepClick?: (index: number) => void
  /** Prefix of the step button ids: `{idPrefix}{index + 1}` (rule F-20). */
  idPrefix?: string
  /** Which steps show the completed tick, by index (the caller decides what complete means); without it every step before the current one does. */
  completed?: readonly boolean[]
}

/** Horizontal progress through a multi-step form or workflow; the steps can be clickable. */
export function Stepper({ steps, current, onStepClick, idPrefix = 'btnStep', completed }: StepperProps) {
  return (
    <ol className="flex items-center gap-2" aria-label="Progress">
      {steps.map((step, index) => {
        const active = index === current
        const done = !active && (completed ? completed[index] === true : index < current)
        const marker = (
          <>
            <span
              className={cn(
                'flex size-7 shrink-0 items-center justify-center rounded-full text-xs font-semibold',
                done && 'bg-primary-600 text-white',
                active && 'bg-primary-100 text-primary-700 ring-2 ring-primary-600 dark:bg-primary-950 dark:text-primary-200',
                !done && !active && 'bg-surface-muted text-fg-subtle',
              )}
            >
              {done ? <Check className="size-4" aria-hidden /> : index + 1}
            </span>
            <span className={cn('hidden text-sm sm:block', active ? 'font-semibold text-fg' : 'text-fg-muted')}>{step}</span>
          </>
        )
        return (
          <li key={step} className="flex flex-1 items-center gap-2 last:flex-none" aria-current={active ? 'step' : undefined}>
            {onStepClick && !active ? (
              <button
                type="button"
                id={`${idPrefix}${String(index + 1)}`}
                className="flex items-center gap-2 rounded-md hover:opacity-80 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring/80"
                onClick={() => { onStepClick(index) }}
              >
                {marker}
              </button>
            ) : (
              marker
            )}
            {index < steps.length - 1 && <span className={cn('h-px flex-1', done ? 'bg-primary-600' : 'bg-line')} aria-hidden />}
          </li>
        )
      })}
    </ol>
  )
}
