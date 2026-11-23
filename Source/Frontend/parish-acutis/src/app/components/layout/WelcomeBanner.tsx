import type { ReactNode } from 'react'
import { Cross } from '@app/components/icons/fontAwesome'
import { useSession } from '@app/stores/sessionStore'
import { formatLongDate } from '@app/utilities/dateFormat'
import { liturgicalSeasonOf } from '@app/utilities/liturgicalCalendar'
import { Badge } from '@app/components/ui/Badge'

/** Greeting for the time of day, in the visitor's own clock. */
const greeting = (hour: number) => (hour < 12 ? 'Good Morning' : hour < 18 ? 'Good Afternoon' : 'Good Evening')

/**
 * The welcome strip under the title of a dashboard: a white card with a soft gold cross tile, the greeting and a line about the page on the left, today's
 * date and the liturgical season on the right (stacked on a phone). Light, one row, about 76 px high on a desktop.
 */
export function WelcomeBanner({ description, children }: { description: string; children?: ReactNode }) {
  const user = useSession((state) => state.user)
  const firstName = user?.name.split(' ')[0]
  const now = new Date()
  const season = liturgicalSeasonOf(now)
  return (
    <section aria-label="Welcome" className="flex flex-col gap-3 rounded-xl border border-line bg-surface px-5 py-4 shadow-card sm:flex-row sm:items-center sm:justify-between sm:gap-6 dark:bg-surface-raised">
      <div className="flex min-w-0 items-center gap-3.5">
        <span className="flex size-10 shrink-0 items-center justify-center rounded-full bg-gold-400/20 text-gold-700 dark:bg-gold-500/20 dark:text-gold-400" aria-hidden>
          <Cross className="size-5" />
        </span>
        <div className="min-w-0">
          <h2 className="font-heading text-lg leading-7 font-semibold tracking-tight text-fg">{greeting(now.getHours())}{firstName ? `, ${firstName}` : ''}</h2>
          <p className="text-sm text-fg-muted">{description}</p>
        </div>
      </div>
      <p className="flex flex-wrap items-center gap-2.5 text-sm text-fg-muted sm:justify-end">
        <span>{formatLongDate(now)}</span>
        <Badge tone={season.tone} dot>{season.name}</Badge>
      </p>
      {children}
    </section>
  )
}
