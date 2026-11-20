import { CalendarCheck } from 'lucide-react'
import { Show, Stack, Text } from '@app/components/layout'
import { EmptyState, Icon, PrimaryCard } from '@app/components/ui'
import type { DashboardCard } from '../../types/Dashboard.types'
import { CARDS_PER_COLUMN } from '../../utils/dashboardUtils'
import { DashboardEventCard } from './DashboardEventCard'
import { DashboardLink } from './DashboardLink'

export interface DashboardEventCardsSectionProps {
  /** Id of the section (`sectionOngoingEvents`). */
  id: string
  /** The title of the column (`Ongoing Events`). */
  title: string
  /** The cards of the column, at most `CARDS_PER_COLUMN`. */
  cards: DashboardCard[]
  /** How many events the parish has in this phase; more than the cards shown adds View More. */
  total: number
  /** The events list opened by View More (`/events?tab=ongoing`). */
  viewMoreTo: string
  emptyTitle: string
  emptyDescription: string
}

/** One column of event cards of the dashboard (Ongoing Events or Upcoming Events), with the empty state and View More when the parish has more events than the column shows. */
export function DashboardEventCardsSection({ id, title, cards, total, viewMoreTo, emptyTitle, emptyDescription }: DashboardEventCardsSectionProps) {
  //#region Render
  return (
    <PrimaryCard id={id} title={title}>
      {cards.length === 0
        ? <EmptyState compact icon={<Icon as={CalendarCheck} size="lg" />} title={emptyTitle} description={emptyDescription} />
        : (
            <Stack gap={4}>
              {cards.slice(0, CARDS_PER_COLUMN).map((card) => <DashboardEventCard key={card.id} card={card} />)}
              <Show when={total > CARDS_PER_COLUMN}>
                <DashboardLink id={`${id}ViewAll`} feature="/events" to={viewMoreTo}><Text weight="semibold">View All</Text></DashboardLink>
              </Show>
            </Stack>
          )}
    </PrimaryCard>
  )
  //#endregion
}
