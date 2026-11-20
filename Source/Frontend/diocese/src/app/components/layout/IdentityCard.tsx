import type { ReactNode } from 'react'

export interface IdentityFact {
  label: string
  /** A fact with no value is left out. */
  value?: string | null
}

export interface IdentityCardProps {
  /** Id of the card (`cardDioceseIdentity`). */
  id?: string
  title: string
  /** A short line under the title in the display serif, italic (a motto, a tagline). */
  subtitle?: string
  /** The glyph in the coloured tile at the left. */
  icon: ReactNode
  facts?: IdentityFact[]
  /** Something that belongs to the record and sits at the far end of the row (a completeness meter), set apart by a rule. */
  aside?: ReactNode
}

/**
 * Who or what this record is, in one row: a purple tile with a gold ring, the name, an italic line and up to four label/value facts. It reads the values
 * the page already holds, so it follows the form while the person types.
 */
export function IdentityCard({ id, title, subtitle, icon, facts = [], aside }: IdentityCardProps) {
  const shown = facts.filter((fact) => fact.value)
  return (
    <section id={id} aria-label={title} className="flex flex-wrap items-center gap-x-5 gap-y-3 rounded-xl border border-line border-t-2 border-t-gold-400 bg-surface px-5 py-3.5 shadow-card animate-rise dark:bg-surface-raised">
      <span className="flex size-12 shrink-0 items-center justify-center rounded-xl bg-gradient-to-br from-primary-600 to-primary-800 text-white ring-4 ring-gold-400/25" aria-hidden>{icon}</span>
      <div className="min-w-0 flex-1 basis-56">
        <h2 className="truncate font-heading text-lg leading-6 font-semibold tracking-tight text-fg">{title}</h2>
        {subtitle && <p className="truncate font-display text-sm text-fg-muted italic">{subtitle}</p>}
      </div>
      {shown.length > 0 && (
        <dl className="flex flex-wrap gap-x-7 gap-y-1">
          {shown.map((fact) => (
            <div key={fact.label} className="min-w-0">
              <dt className="text-xs font-medium text-fg-muted">{fact.label}</dt>
              <dd className="truncate text-sm font-medium text-fg">{fact.value}</dd>
            </div>
          ))}
        </dl>
      )}
      {aside && <div className="flex items-center border-line sm:border-l sm:pl-5">{aside}</div>}
    </section>
  )
}
