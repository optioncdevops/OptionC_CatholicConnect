import { CalendarX } from '@app/components/icons/fontAwesome'
import { Divider, Row, Show, Stack, Text } from '@app/components/layout'
import { Badge, EmptyState, Icon } from '@app/components/ui'
import { Card } from '@app/components/workspace'
import { formatDateTimeMedium } from '@app/utilities/dateFormat'
import { joinFilled } from '@app/utilities/valueConvert'
import type { DashboardCard } from '../../types/Dashboard.types'
import { CARD_PHASES, checklistText } from '../../utils/dashboardUtils'
import { DashboardCardLink } from './DashboardCardLink'
import { DashboardLink } from './DashboardLink'

export interface DashboardScheduleProps {
  /** The events of the schedule, ongoing first (see `scheduleCards`). */
  cards: readonly DashboardCard[]
}

/** The event schedule card: the ongoing and upcoming events as one compact list (name, date, place, type, status, checklist and a link to the event), View All Events in the footer. */
export function DashboardSchedule({ cards }: DashboardScheduleProps) {
  //#region Render
  return (
    <Card
      id="crdDashboardSchedule"
      title="Event Schedule"
      description="Ongoing and upcoming events"
      footer={<DashboardCardLink id="lnkDashboardAllEvents" feature="/events" to="/events?tab=all" description="View all events">View All Events</DashboardCardLink>}
    >
      {cards.length === 0
        ? <EmptyState compact icon={<Icon as={CalendarX} size="lg" />} title="No Events To Show" description="Ongoing and upcoming events appear here." />
        : (
            <Stack gap={3}>
              {cards.map((card, index) => (
                <Stack key={card.id} gap={3}>
                  <Show when={index > 0}><Divider /></Show>
                  <Row justify="between" gap={3} wrap>
                    <Stack gap={0}>
                      <DashboardLink id={`lnkDashboardEvent${String(card.id)}`} feature="/events" to={`/events/${String(card.id)}`} state={{ from: '/' }}>
                        <Text weight="semibold">{card.name}</Text>
                      </DashboardLink>
                      <Text tone="muted" size="sm">{joinFilled([formatDateTimeMedium(card.startsAt), card.locationName], ' · ')}</Text>
                    </Stack>
                    <Row gap={2} wrap>
                      <Show when={card.eventTypeName !== ''}><Badge tone="neutral">{card.eventTypeName}</Badge></Show>
                      <Badge tone={card.phase === CARD_PHASES.ongoing ? 'primary' : 'neutral'} dot>{card.phase}</Badge>
                      <DashboardLink id={`lnkDashboardChecklist${String(card.id)}`} feature="/checklist" to={`/checklist?eventId=${String(card.id)}`}>
                        <Text tone="muted" size="sm">{checklistText(card)}</Text>
                      </DashboardLink>
                      <DashboardLink id={`lnkDashboardEventDetails${String(card.id)}`} feature="/events" to={`/events/${String(card.id)}`} state={{ from: '/' }}>
                        <Text size="sm" weight="medium">View Details</Text>
                      </DashboardLink>
                    </Row>
                  </Row>
                </Stack>
              ))}
            </Stack>
          )}
    </Card>
  )
  //#endregion
}
