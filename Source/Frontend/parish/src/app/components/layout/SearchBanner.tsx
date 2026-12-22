import { Search, X } from '@app/components/icons/fontAwesome'

/** One figure in the corner of a `SearchBanner` ("23 households listed"). */
export interface SearchBannerStat {
  /** Id of the figure (`txtDirectoryStatFamilies`). */
  id: string
  value: string
  label: string
}

export interface SearchBannerProps {
  /** Id of the banner (`secDirectorySearch`). */
  id: string
  title: string
  /** One line under the title (sentence case). */
  description?: string
  /** A few figures on the right of the title; hidden when empty. */
  stats?: readonly SearchBannerStat[]
  /** Id of the search box (`txtSearchDirectory`); the clear button gets `{searchId}Clear`. */
  searchId: string
  /** The accessible name of the search box (Title Case). */
  searchLabel: string
  searchPlaceholder?: string
  searchValue: string
  onSearchChange: (value: string) => void
}

/**
 * A wide banner in a soft light brand tint that introduces a searchable page: the title and one line on the left, a few figures on the right, and a large search box
 * across the whole width (the Community Directory look). The search box is controlled; a clear button appears once something is typed.
 */
export function SearchBanner({ id, title, description, stats, searchId, searchLabel, searchPlaceholder, searchValue, onSearchChange }: SearchBannerProps) {
  return (
    <section id={id} aria-label={title} className="relative overflow-hidden rounded-2xl border border-primary-100 bg-gradient-to-br from-primary-50 to-surface px-5 py-5 text-fg sm:px-6 dark:border-line dark:from-primary-500/10 dark:to-surface-raised">
      <span className="pointer-events-none absolute -top-10 right-24 size-40 rounded-full bg-primary-100/40 dark:bg-primary-500/5" aria-hidden />
      <span className="pointer-events-none absolute -right-8 -bottom-16 size-48 rounded-full bg-primary-100/40 dark:bg-primary-500/5" aria-hidden />
      <div className="relative flex flex-col gap-4 lg:flex-row lg:items-start lg:justify-between">
        <div className="min-w-0">
          <h2 className="font-heading text-xl leading-7 font-bold tracking-tight">{title}</h2>
          {description && <p className="mt-1 text-sm text-fg-muted">{description}</p>}
        </div>
        {stats && stats.length > 0 && (
          <dl className="flex flex-wrap gap-2">
            {stats.map((stat) => (
              <div key={stat.id} className="flex min-w-24 flex-col items-center rounded-xl border border-primary-100 bg-surface px-4 py-2 text-center dark:border-line dark:bg-surface-raised">
                <dd id={stat.id} className="font-sans text-2xl leading-8 font-semibold text-primary-700 tabular-nums dark:text-primary-300">{stat.value}</dd>
                <dt className="text-xs text-fg-muted">{stat.label}</dt>
              </div>
            ))}
          </dl>
        )}
      </div>
      <div className="relative mt-4">
        <Search className="pointer-events-none absolute top-1/2 left-4 size-4 -translate-y-1/2 text-fg-subtle" aria-hidden />
        <input
          id={searchId}
          type="search"
          aria-label={searchLabel}
          placeholder={searchPlaceholder}
          value={searchValue}
          onChange={(event) => { onSearchChange(event.target.value) }}
          className="h-12 w-full rounded-lg border border-field-border bg-surface pr-12 pl-11 text-base text-fg placeholder:text-fg-subtle focus:border-primary-500 focus:ring-2 focus:ring-primary-500/25 focus:outline-none dark:bg-surface-raised [&::-webkit-search-cancel-button]:appearance-none"
        />
        {searchValue && (
          <button
            id={`${searchId}Clear`}
            type="button"
            aria-label="Clear Search"
            onClick={() => { onSearchChange('') }}
            className="absolute top-1/2 right-3 flex size-8 -translate-y-1/2 items-center justify-center rounded-md text-fg-subtle hover:bg-surface-muted hover:text-fg focus-visible:ring-2 focus-visible:ring-primary-500 focus-visible:outline-none"
          >
            <X className="size-4" aria-hidden />
          </button>
        )}
      </div>
    </section>
  )
}
