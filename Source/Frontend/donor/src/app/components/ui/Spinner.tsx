import { Loader2 } from 'lucide-react'
import { cn } from '@app/utilities/cn'

export function Spinner({ label = 'Loading', className }: { label?: string; className?: string }) {
  return (
    <span role="status" className={cn('inline-flex items-center gap-2 text-sm text-fg-muted', className)}>
      <Loader2 className="size-5 animate-spin text-primary-600 dark:text-primary-300" aria-hidden />
      <span className="sr-only">{label}</span>
    </span>
  )
}

/** A block that fills its parent and centres a spinner (a page or a card while its data loads). */
export function PageSpinner() {
  return (
    <div className="flex min-h-48 items-center justify-center">
      <Spinner />
    </div>
  )
}

/** A loader that covers the whole page and blocks clicks while a long call runs (for example sending an organization to CFR); the label is read aloud and shown under the spinner. */
export function BlockingLoader({ label = 'Please Wait' }: { label?: string }) {
  return (
    <div role="status" aria-live="polite" className="fixed inset-0 z-[60] flex flex-col items-center justify-center gap-3 bg-black/40 backdrop-blur-[2px] print:hidden">
      <Loader2 className="size-10 animate-spin text-white" aria-hidden />
      <span className="text-sm font-medium text-white">{label}</span>
    </div>
  )
}
