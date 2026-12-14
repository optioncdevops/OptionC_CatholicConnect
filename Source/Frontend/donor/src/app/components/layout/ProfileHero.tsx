import type { ReactNode } from 'react'
import { cn } from '@app/utilities/cn'

export interface ProfileHeroFact {
  label: string
  /** The value; an empty one (`undefined`, `null`, `''`) shows `-`. */
  value?: ReactNode
}

export interface ProfileHeroProps {
  /** Id of the card (`sectionFamilySummary`). */
  id?: string
  title: string
  /** The photo or initials, shown large over the band (an `Avatar`). */
  avatar?: ReactNode
  /** The status chips under the title (`Badge`s). */
  badges?: ReactNode
  /** The label of the reference number on the right (`Family Reference Number`). */
  referenceLabel?: string
  /** The reference number on the right; with no value the box is left out. */
  referenceValue?: string | null
  /** Id of the reference number (`txtFamilyReference`). */
  referenceId?: string
  /** Up to four key facts in the strip at the bottom. */
  facts?: ProfileHeroFact[]
}

/**
 * The summary card at the top of a profile page: a soft band, the photo over it, the name with its status chips, the reference number on the right and a
 * strip of key facts under a divider (four columns on a desktop, two on a phone). Read only; it shows what the page already holds.
 */
export function ProfileHero({ id, title, avatar, badges, referenceLabel, referenceValue, referenceId, facts = [] }: ProfileHeroProps) {
  return (
    <section id={id} aria-label={title} className="overflow-hidden rounded-xl border border-line bg-surface shadow-card dark:bg-surface-raised">
      <div className="h-20 bg-gradient-to-r from-primary-100 via-primary-50 to-gold-400/20 dark:from-primary-900 dark:via-primary-950 dark:to-gold-700/20" aria-hidden />
      <div className="-mt-10 flex flex-col gap-4 px-6 pb-5 sm:flex-row sm:items-end">
        {avatar && <div className="w-fit shrink-0 rounded-full bg-surface p-1 shadow-card dark:bg-surface-raised">{avatar}</div>}
        <div className="min-w-0 flex-1">
          <h2 className="font-heading text-2xl leading-tight font-semibold tracking-tight break-words text-fg">{title}</h2>
          {badges && <div className="mt-2 flex flex-wrap gap-2">{badges}</div>}
        </div>
        {referenceValue && (
          <div className="shrink-0 sm:border-l sm:border-line sm:pl-5 sm:text-right">
            <p className="text-sm text-fg-muted">{referenceLabel}</p>
            <p id={referenceId} className="font-heading text-xl font-semibold tracking-wide text-primary-700 dark:text-primary-300">{referenceValue}</p>
          </div>
        )}
      </div>
      {facts.length > 0 && (
        <dl className="grid grid-cols-2 border-t border-line md:grid-cols-4">
          {facts.map((fact, index) => (
            <div key={fact.label} className={cn('min-w-0 border-line px-6 py-3.5 md:border-r md:last:border-r-0', index % 2 === 0 && 'border-r', index < facts.length - 2 && 'border-b md:border-b-0')}>
              <dt className="text-sm text-fg-muted">{fact.label}</dt>
              <dd className="truncate text-sm font-semibold text-fg">{fact.value === undefined || fact.value === null || fact.value === '' ? '-' : fact.value}</dd>
            </div>
          ))}
        </dl>
      )}
    </section>
  )
}
