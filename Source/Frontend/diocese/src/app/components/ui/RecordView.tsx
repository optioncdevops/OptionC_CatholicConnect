import { useState, type ReactNode } from 'react'
import { ChevronDown, type AppIconComponent } from '@app/components/icons/fontAwesome'
import { dateTileParts } from '@app/utilities/dateFormat'
import { cn } from '@app/utilities/cn'
import { CARD_SPACING, CARD_SURFACE } from './Card'
import { Icon } from './Icon'

/*
 * The view-page layout of the Diocese portal's Communication pages (owner request 2026-12-21, model: the Event Details design): a hero card with a date tile,
 * badges, title and subtitle, a row of icon facts, titled sections, and collapsible cards. Diocese app only (owner decision 2026-12-21, an F-15 exception).
 */

export interface RecordHeroProps {
  /** Id of the card (`cardEventView`). */
  id?: string
  /** The date the tile shows (ISO text); no tile when it is empty. */
  date?: string | null
  /** The badges above the title (status, category). */
  badges?: ReactNode
  title: ReactNode
  /** One muted line under the title. */
  subtitle?: ReactNode
  /** The row of `IconFact`s under the header. */
  facts?: ReactNode
  /** The sections under the facts (`RecordSection`). */
  children?: ReactNode
}

/** The top card of a view page: the date tile, the badges, the title and subtitle, then the icon facts and the sections, each block divided by a line. */
export function RecordHero({ id, date, badges, title, subtitle, facts, children }: RecordHeroProps) {
  const tile = dateTileParts(date)
  return (
    <section id={id} className={cn('min-w-0 divide-y divide-line', CARD_SURFACE.primary)}>
      <div className="flex items-start gap-4 px-5 py-4">
        {tile && (
          <div className="flex w-16 shrink-0 flex-col items-center rounded-lg bg-primary-100 px-2 py-2 text-primary-700 dark:bg-primary-900/40 dark:text-primary-200" aria-hidden="true">
            <span className="text-xs font-semibold">{tile.month}</span>
            <span className="text-xs font-semibold">{tile.year}</span>
            <span className="text-2xl leading-tight font-bold">{tile.day}</span>
            <span className="text-xs">{tile.weekday}</span>
          </div>
        )}
        <div className="flex min-w-0 flex-col gap-1">
          {badges && <div className="flex flex-wrap items-center gap-2">{badges}</div>}
          <h2 className="font-sans text-xl font-bold break-words text-fg">{title}</h2>
          {subtitle && <p className="text-sm break-words text-fg-muted">{subtitle}</p>}
        </div>
      </div>
      {facts && <div className="grid grid-cols-1 gap-4 px-5 py-4 sm:grid-cols-2 lg:grid-cols-3">{facts}</div>}
      {children && <div className="flex flex-col gap-4 px-5 py-4">{children}</div>}
    </section>
  )
}

export interface IconFactProps {
  /** Id of the value (`txtEventTime`). */
  id?: string
  icon: AppIconComponent
  label: string
  /** The value; an empty one shows `-`. */
  value?: ReactNode
  /** A muted second line (the city under a location). */
  hint?: ReactNode
}

/** One fact of the hero row: a small icon and a muted label, the value bold under them, an optional muted line. */
export function IconFact({ id, icon, label, value, hint }: IconFactProps) {
  const empty = value === undefined || value === null || value === ''
  return (
    <div className="flex min-w-0 flex-col gap-1">
      <span className="flex items-center gap-2 text-sm text-fg-muted"><Icon as={icon} className="text-primary-600 dark:text-primary-300" />{label}</span>
      <span id={id} className="text-sm font-bold break-words text-fg">{empty ? '-' : value}</span>
      {hint && <span className="text-sm text-fg-muted">{hint}</span>}
    </div>
  )
}

export interface RecordSectionProps {
  /** Id of the section (`sectionEventAbout`). */
  id?: string
  title: string
  children?: ReactNode
}

/** A titled block inside the hero card ("About The Event"). */
export function RecordSection({ id, title, children }: RecordSectionProps) {
  return (
    <div id={id} className="flex min-w-0 flex-col gap-2">
      <h3 className="font-sans text-base font-bold text-fg">{title}</h3>
      {children}
    </div>
  )
}

export interface CollapsibleCardProps {
  /** Id of the card; the header button gets `btn{id}Toggle`. */
  id: string
  title: string
  icon?: AppIconComponent
  /** Open on first render (default true). */
  defaultOpen?: boolean
  children?: ReactNode
}

/** A card whose body opens and closes from its header ("Publishing And Audience"); keyboard reachable, `aria-expanded` on the header button. */
export function CollapsibleCard({ id, title, icon, defaultOpen = true, children }: CollapsibleCardProps) {
  const [open, setOpen] = useState(defaultOpen)
  const space = CARD_SPACING.primary
  return (
    <section id={id} className={cn('min-w-0', CARD_SURFACE.primary)}>
      <button
        id={`btn${id}Toggle`}
        type="button"
        aria-expanded={open}
        aria-controls={`${id}Body`}
        onClick={() => { setOpen((current) => !current) }}
        className={cn('flex w-full items-center justify-between gap-3 text-left focus-visible:outline-2 focus-visible:outline-primary-500', space.header, open && 'border-b border-line')}
      >
        <span className={cn('flex items-center gap-2', space.title)}>{icon && <Icon as={icon} className="text-primary-600 dark:text-primary-300" />}{title}</span>
        <Icon as={ChevronDown} className={cn('text-fg-muted transition-transform', open && 'rotate-180')} />
      </button>
      {open && <div id={`${id}Body`} className={space.body}>{children}</div>}
    </section>
  )
}
