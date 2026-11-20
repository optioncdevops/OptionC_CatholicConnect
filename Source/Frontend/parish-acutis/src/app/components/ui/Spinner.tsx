import { cn } from '@app/utilities/cn'

/** The common loader, small: a thin arc that turns (the `loader-ring` rule in `base.css`) in the brand colour. Used inline (an image preview, a card) while something loads. */
export function Spinner({ label = 'Loading', className }: { label?: string; className?: string }) {
  return (
    <span role="status" className={cn('inline-flex items-center', className)}>
      <span className="loader-ring size-5 text-primary-600 dark:text-primary-300" aria-hidden />
      <span className="sr-only">{label}</span>
    </span>
  )
}

/** The common loader for a page or a card: the brand mark inside a turning ring, no text, faded in after 250 ms so a quick load shows nothing. It fills its parent and centres. */
export function PageSpinner() {
  return (
    <div role="status" className="loader-delay flex min-h-48 items-center justify-center">
      <span className="relative flex size-16 items-center justify-center" aria-hidden>
        <span className="loader-ring absolute inset-0 text-primary-600 dark:text-primary-300" />
        <img src="/favicon.svg" alt="" width={28} height={28} className="loader-pulse size-7" />
      </span>
      <span className="sr-only">Loading</span>
    </div>
  )
}
