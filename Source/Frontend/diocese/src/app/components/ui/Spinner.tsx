import { Loader2 } from '@app/components/icons/fontAwesome'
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
