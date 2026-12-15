import { Text } from '@app/components/layout'
import { Alert, Badge } from '@app/components/ui'
import { formatDateTime } from '@app/utilities/dateFormat'
import { useEventBand } from '../hooks/useEventBand'

export interface EventSummaryNoteProps {
  /** Id of the note (`txtEventName`): the schedule, the location and the status take it as their prefix, as the event header does. */
  id: string
  /** The event the page is about. */
  eventId: number
  /** The event name the page already has; it shows at once while the dates load. */
  name?: string
}

/**
 * The event summary (name, start and end, location, status) as an information note, for the page panel that carries it inside (the edit page and the tab pages): the same data as the event header card, from the same
 * query. Until the dates arrive, or if that call fails, only the name shows.
 */
export function EventSummaryNote({ id, eventId, name }: EventSummaryNoteProps) {
  const band = useEventBand(eventId)
  const event = band.data
  return (
    <Alert id={id} tone="info" title={name ?? event?.name}>
      {event && (
        <>
          <Text as="span" id={`${id}Schedule`} size="sm">{`${formatDateTime(`${event.startDate}T${event.startTime}`)}  -  ${formatDateTime(`${event.endDate}T${event.endTime}`)}`}</Text>
          {'   '}
          <Text as="span" id={`${id}Location`} size="sm">{event.locationName}</Text>
          {'   '}
          <Badge tone={event.isCompleted ? 'neutral' : 'info'} dot>{event.statusName}</Badge>
        </>
      )}
    </Alert>
  )
}
