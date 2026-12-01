import type { ReactNode } from 'react'
import { Link } from 'react-router-dom'
import { ChevronRight } from '@app/components/icons/fontAwesome'
import { cn } from '@app/utilities/cn'

export interface StatPanelItem {
  /** Id of the row's link (`lnkStatParishes`); required with `to`. */
  id?: string
  label: string
  value: string
  icon?: ReactNode
  /** Route of the module behind the figure; the row becomes a link. */
  to?: string
  /** The figure is zero or unknown: drawn in the quiet colour so a real figure stands out. */
  muted?: boolean
}

export interface StatPanelGroup {
  title: string
  items: StatPanelItem[]
}

export interface StatPanelProps {
  id?: string
  title: string
  description?: string
  groups: StatPanelGroup[]
}

/**
 * Many figures on one surface instead of one box each: groups side by side (stacked on a narrow screen) split by hairlines, every figure a quiet row of icon,
 * label and a large serif number, a row that opens a module is a link with a chevron on hover. Lighter and denser than a grid of cards.
 */
export function StatPanel({ id, title, description, groups }: StatPanelProps) {
  return (
    <section id={id} className="animate-rise rounded-xl border border-line bg-surface shadow-card dark:bg-surface-raised">
      <header className="px-5 pt-4 pb-1">
        <h2 className="font-heading text-lg text-fg">{title}</h2>
        {description && <p className="text-sm text-fg-muted">{description}</p>}
      </header>
      <div className="grid divide-y divide-line md:grid-cols-2 md:divide-x md:divide-y-0">
        {groups.map((group) => (
          <div key={group.title} className="min-w-0 px-5 py-4">
            <h3 className="mb-1 text-xs font-semibold tracking-[0.14em] text-gold-600 uppercase dark:text-gold-400">{group.title}</h3>
            <ul>
              {group.items.map((item) => {
                const body = (
                  <>
                    {item.icon && <span className="hidden size-8 2xl:flex shrink-0 items-center justify-center rounded-lg bg-primary-50 text-primary-700 dark:bg-primary-950 dark:text-primary-300">{item.icon}</span>}
                    <span className="min-w-0 flex-1 text-sm leading-tight font-medium text-fg-muted">{item.label}</span>
                    <span className={cn('font-heading text-2xl leading-8 font-medium tabular-nums', item.muted ? 'text-fg-subtle' : 'text-fg')}>{item.value}</span>
                    <ChevronRight className={cn('size-4 shrink-0 text-fg-subtle transition-transform group-hover:translate-x-0.5 group-hover:text-primary-700', !item.to && 'invisible')} aria-hidden />
                  </>
                )
                const row = 'group flex items-center gap-3 rounded-lg px-2 py-1.5'
                return (
                  <li key={item.label}>
                    {item.to ? <Link id={item.id} to={item.to} className={cn(row, 'transition-colors hover:bg-primary-50')}>{body}</Link> : <div className={row}>{body}</div>}
                  </li>
                )
              })}
            </ul>
          </div>
        ))}
      </div>
    </section>
  )
}
