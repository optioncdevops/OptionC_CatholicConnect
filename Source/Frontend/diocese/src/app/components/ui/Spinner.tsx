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

/** A block that fills its parent while a page or a card loads: a short brand-coloured bar and a quiet label, faded in after 250 ms so a quick load shows nothing. */
export function PageSpinner() {
  return (
    <div role="status" className="loader-delay flex min-h-48 flex-col items-center justify-center gap-3 text-sm text-fg-muted">
      <span className="h-1 w-32 overflow-hidden rounded-full bg-primary-100 dark:bg-primary-900" aria-hidden>
        <span className="loader-slide block h-full w-2/5 rounded-full bg-primary-600 dark:bg-primary-400" />
      </span>
      <span>Loading…</span>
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
