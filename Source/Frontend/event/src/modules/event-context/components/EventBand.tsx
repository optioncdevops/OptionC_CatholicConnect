import { Heading, Row, Stack, Text } from '@app/components/layout'
import { Badge } from '@app/components/ui'
import { formatDateTime } from '@app/utilities/dateFormat'
import { useEventBand } from '../hooks/useEventBand'

export interface EventBandProps {
  /** Id of the event name (`txtBudgetEventName`). */
  id: string
  /** The event of the page. */
  eventId: number | undefined
  /** The event name the page already has; it shows at once while the dates load. */
  name: string | undefined
}

/**
 * The event header of an event page (the legacy `_EventInfo` band): the event name and, under it, when it starts and ends in its own time zone, its location and its
 * status. The dates come from `Event/GetEventById`; until they arrive, or if that call fails, only the name shows, so the page never waits for them.
 */
export function EventBand({ id, eventId, name }: EventBandProps) {
  //#region Hooks
  const band = useEventBand(eventId ?? 0)
  //#endregion

  //#region Render
  const event = band.data
  return (
    <Stack gap={1}>
      <Heading id={id} level={3}>{name ?? event?.name}</Heading>
      {event && (
        <Row wrap gap={3}>
          <Text id={`${id}Schedule`} size="sm" tone="muted">{`Starts ${formatDateTime(`${event.startDate}T${event.startTime}`)}  -  Ends ${formatDateTime(`${event.endDate}T${event.endTime}`)} (${event.timeZoneId})`}</Text>
          <Text id={`${id}Location`} size="sm" tone="muted">{event.locationName}</Text>
          <Badge tone={event.isCompleted ? 'neutral' : 'info'} dot>{event.statusName}</Badge>
        </Row>
      )}
    </Stack>
  )
  //#endregion
}
