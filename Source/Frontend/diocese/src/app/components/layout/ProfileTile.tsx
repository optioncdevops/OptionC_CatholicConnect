import type { ReactNode } from 'react'

export interface ProfileTileFact {
  label: string
  /** The value; an empty one (`undefined`, `null`, `''`) shows `-`. */
  value?: ReactNode
}

export interface ProfileTileProps {
  /** Id of the tile (`cardHolderDiocesanBishop`). */
  id?: string
  name: string
  /** The line under the name (a designation). */
  subtitle?: string
  /** The photo or initials, shown over the band (an `Avatar`). */
  avatar: ReactNode
  /** A status chip under the subtitle (a `Badge`). */
  badge?: ReactNode
  /** The few basic details under a divider. */
  facts?: ProfileTileFact[]
  /** Facts to a row: 1 (label left, value right, the default) or 2 (label over its value, two facts side by side, to use a wide tile). */
  factColumns?: 1 | 2
}

/**
 * A small profile card for one person in a grid: a soft band, the photo over it, the name and designation centered, a status chip and a short list of basic details under a divider. Read only; a
 * smaller sibling of `ProfileHero`, made to be shown several to a row.
 */
export function ProfileTile({ id, name, subtitle, avatar, badge, facts = [], factColumns = 1 }: ProfileTileProps) {
  return (
    <section id={id} aria-label={name} className="flex min-w-0 flex-col overflow-hidden rounded-xl border border-line bg-surface shadow-card dark:bg-surface-raised">
      <div className="h-14 bg-gradient-to-r from-primary-100 via-primary-50 to-gold-400/20 dark:from-primary-900 dark:via-primary-950 dark:to-gold-700/20" aria-hidden />
      <div className="-mt-12 flex flex-col items-center gap-0.5 px-4 text-center">
        <div className="w-fit shrink-0 rounded-full bg-surface p-1 shadow-card dark:bg-surface-raised">{avatar}</div>
        <h3 className="mt-1 font-heading text-base leading-tight font-semibold text-fg [overflow-wrap:anywhere]">{name}</h3>
        {subtitle && <p className="text-sm text-fg-muted">{subtitle}</p>}
        {badge && <div className="mt-1">{badge}</div>}
      </div>
      {facts.length > 0 && (
        <dl className={factColumns === 2 ? 'mt-3 grid grid-cols-2 gap-x-6 gap-y-2 border-t border-line px-4 py-3' : 'mt-3 grid gap-1 border-t border-line px-4 py-3'}>
          {facts.map((fact) => {
            const empty = fact.value === undefined || fact.value === null || fact.value === ''
            return factColumns === 2 ? (
              <div key={fact.label} className="flex min-w-0 flex-col gap-0.5 text-sm">
                <dt className="font-bold text-fg">{fact.label}</dt>
                <dd className="min-w-0 text-fg [overflow-wrap:anywhere]">{empty ? '-' : fact.value}</dd>
              </div>
            ) : (
              <div key={fact.label} className="flex items-baseline justify-between gap-3 text-sm">
                <dt className="shrink-0 font-bold text-fg">{fact.label}</dt>
                <dd className="min-w-0 text-right text-fg [overflow-wrap:anywhere]">{empty ? '-' : fact.value}</dd>
              </div>
            )
          })}
        </dl>
      )}
    </section>
  )
}
