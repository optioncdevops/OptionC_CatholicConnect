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
 * A wide banner in the brand colour that introduces a searchable page: the title and one line on the left, a few figures on the right, and a large search box
 * across the whole width (the Community Directory look). The search box is controlled; a clear button appears once something is typed.
 */
export function SearchBanner({ id, title, description, stats, searchId, searchLabel, searchPlaceholder, searchValue, onSearchChange }: SearchBannerProps) {
  return (
    <section id={id} aria-label={title} className="relative overflow-hidden rounded-xl bg-gradient-to-br from-primary-800 to-primary-600 px-5 py-5 text-white shadow-card sm:px-6">
      <span className="pointer-events-none absolute -top-10 right-24 size-40 rounded-full bg-white/5" aria-hidden />
      <span className="pointer-events-none absolute -right-8 -bottom-16 size-48 rounded-full bg-white/5" aria-hidden />
      <div className="relative flex flex-col gap-4 lg:flex-row lg:items-start lg:justify-between">
        <div className="min-w-0">
          <h2 className="font-heading text-xl leading-7 font-bold tracking-tight">{title}</h2>
          {description && <p className="mt-1 text-sm text-white/85">{description}</p>}
        </div>
        {stats && stats.length > 0 && (
          <dl className="flex flex-wrap gap-x-6 gap-y-2">
            {stats.map((stat) => (
              <div key={stat.id} className="flex flex-col items-center text-center">
                <dd id={stat.id} className="font-sans text-2xl leading-8 font-bold tabular-nums">{stat.value}</dd>
                <dt className="text-xs text-white/80">{stat.label}</dt>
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
          className="h-12 w-full rounded-lg border border-transparent bg-surface pr-12 pl-11 text-base text-fg shadow-sm placeholder:text-fg-subtle focus:border-primary-300 focus:ring-4 focus:ring-white/30 focus:outline-none dark:bg-surface-raised [&::-webkit-search-cancel-button]:appearance-none"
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
