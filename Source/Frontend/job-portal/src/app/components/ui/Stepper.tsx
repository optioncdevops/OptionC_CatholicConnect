import { Check } from '@app/components/icons/fontAwesome'
import { cn } from '@app/utilities/cn'

export interface StepperProps {
  steps: string[]
  /** Zero-based index of the current step. */
  current: number
}

/** Horizontal progress through a multi-step form or workflow. */
export function Stepper({ steps, current }: StepperProps) {
  return (
    <ol className="flex items-center gap-2" aria-label="Progress">
      {steps.map((step, index) => {
        const done = index < current
        const active = index === current
        return (
          <li key={step} className="flex flex-1 items-center gap-2 last:flex-none" aria-current={active ? 'step' : undefined}>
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
            {index < steps.length - 1 && <span className={cn('h-px flex-1', done ? 'bg-primary-600' : 'bg-line')} aria-hidden />}
          </li>
        )
      })}
    </ol>
  )
}
