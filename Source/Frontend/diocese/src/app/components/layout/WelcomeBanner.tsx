import type { ReactNode } from 'react'
import { useSession } from '@app/stores/sessionStore'
import { formatLongDate } from '@app/utilities/dateFormat'
import { liturgicalSeasonOf } from '@app/utilities/liturgicalCalendar'
import { Badge } from '@app/components/ui/Badge'

/** The liturgical colour of the season as a hairline across the top of the hero: violet, gold or green. */
const SEASON_COLOR = { primary: '#6b3fa0', gold: '#b08a3e', success: '#2f7d57', neutral: '#8a8f94' } as const

/** Greeting for the time of day, in the visitor's own clock. */
const greeting = (hour: number) => (hour < 12 ? 'Good Morning' : hour < 18 ? 'Good Afternoon' : 'Good Evening')

/**
 * The hero of a dashboard: a ivory card with a faint gothic-arch line drawing and a bronze hairline, the organization's name in small caps, the greeting as the
 * headline, a supporting line, today's date and the liturgical season, and an optional row of quick actions (`children`).
 * It rises into place once; with reduced motion it simply appears.
 */
export function WelcomeBanner({ description, children }: { description: string; children?: ReactNode }) {
  const user = useSession((state) => state.user)
  const firstName = user?.name.split(' ')[0]
  const now = new Date()
  const season = liturgicalSeasonOf(now)
  return (
    <section aria-label="Welcome" className="animate-rise relative overflow-hidden rounded-2xl border border-gold-400/30 bg-gradient-to-br from-gold-400/15 via-surface to-primary-100 px-6 py-6 text-fg shadow-card sm:px-8 sm:py-7 print:hidden">
      <svg className="pointer-events-none absolute -right-10 -top-10 hidden size-72 text-gold-600 opacity-[0.16] md:block" viewBox="0 0 200 200" aria-hidden>
        <g fill="none" stroke="currentColor" strokeWidth="1.2">
          <circle cx="100" cy="100" r="92" />
          <circle cx="100" cy="100" r="70" />
          <circle cx="100" cy="100" r="16" />
          {Array.from({ length: 12 }, (_, i) => <path key={i} d="M100 84V30" transform={`rotate(${String(i * 30)} 100 100)`} />)}
          {Array.from({ length: 12 }, (_, i) => <circle key={i} cx="100" cy="46" r="13" transform={`rotate(${String(i * 30)} 100 100)`} />)}
          <path d="M100 4v18M91 13h18" />
        </g>
      </svg>
      <span className="pointer-events-none absolute inset-x-0 top-0 h-1" style={{ background: `linear-gradient(90deg, ${SEASON_COLOR[season.tone]}, transparent 70%)` }} aria-hidden />
      <div className="relative flex flex-col gap-5 lg:flex-row lg:items-end lg:justify-between">
        <div className="min-w-0">
          {user?.dioceseName && <p className="text-xs font-semibold tracking-[0.18em] text-gold-600 uppercase">{user.dioceseName}</p>}
          <h2 className="mt-1.5 font-heading text-2xl leading-9 font-semibold tracking-tight sm:text-3xl">{greeting(now.getHours())}{firstName ? <>, <em className="text-gold-600 italic">{firstName}</em></> : null}</h2>
          <p className="mt-1 max-w-xl text-sm text-fg-muted sm:text-base">{description}</p>
          {children && <div className="mt-4 flex flex-wrap items-center gap-2">{children}</div>}
        </div>
        <p className="flex flex-wrap items-center gap-2.5 text-sm text-fg-muted lg:justify-end">
          <span>{formatLongDate(now)}</span>
          <Badge tone={season.tone} dot>{season.name}</Badge>
        </p>
      </div>
    </section>
  )
}
