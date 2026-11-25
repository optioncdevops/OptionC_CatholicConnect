import { Fact, Grid, Heading, Row, Show, Stack, Text } from '@app/components/layout'
import { Badge, ImagePreview } from '@app/components/ui'
import { useObjectUrl } from '@app/hooks/useObjectUrl'
import { formatDateTimeMedium } from '@app/utilities/dateFormat'
import { shortenText } from '@app/utilities/valueConvert'
import { useCalendarCoverImage, useCalendarEventDetail, useCalendarLogoImage } from '../../hooks/useEventsCalendar'
import type { CalendarEntry } from '../../types/EventsCalendar.types'
import { calendarModeText } from '../../utils/eventsCalendarUtils'

/** How many characters of the description the hover card shows before "…". */
const HOVER_DESCRIPTION_LENGTH = 240

export interface CalendarEventDetailsProps {
  /** The calendar event the details are for. */
  entry: CalendarEntry
}

/**
 * The details of one calendar event: its cover image, or its organizer logo when it has none (nothing when it has neither), its name, its description, when it starts and ends, and its place and status. The description and the image are
 * read when the details open (`Event/GetEventById`, `EventFile/GetEventImage`), so a month of events does not load them all; the dates, the place and the status come from the calendar entry and
 * show at once. Used by the hover card of an event.
 */
export function CalendarEventDetails({ entry }: CalendarEventDetailsProps) {
  //#region Hooks
  const detail = useCalendarEventDetail(entry.id)
  const coverId = detail.data?.images[0]?.id
  const image = useCalendarCoverImage(entry.id, coverId)
  // An event with no cover image shows its organizer logo instead.
  const logoName = detail.data?.organizerLogoFileName
  const useLogo = detail.data !== undefined && coverId === undefined && Boolean(logoName)
  const logo = useCalendarLogoImage(entry.id, logoName, useLogo)
  const url = useObjectUrl(useLogo ? logo.data : image.data)
  //#endregion

  //#region Functions
  const description = detail.data?.description ?? ''
  //#endregion

  //#region Render
  return (
    <Stack gap={3}>
      <Show when={coverId !== undefined || useLogo}>
        <ImagePreview id={`imgCalendarEvent${String(entry.id)}`} src={url} alt={entry.name} caption="" loading={useLogo ? logo.isLoading : image.isLoading} aspect="photo" fit="contain" />
      </Show>
      <Heading id={`txtCalendarEventName${String(entry.id)}`} level={3}>{entry.name}</Heading>
      <Show when={description !== ''}>
        <Text id={`txtCalendarEventDescription${String(entry.id)}`} breakWords>{shortenText(description, HOVER_DESCRIPTION_LENGTH)}</Text>
      </Show>
      <Grid cols={2} gap={3}>
        <Fact compact id={`txtCalendarEventStarts${String(entry.id)}`} label="Starts" value={formatDateTimeMedium(entry.startsAt)} />
        <Fact compact id={`txtCalendarEventEnds${String(entry.id)}`} label="Ends" value={formatDateTimeMedium(entry.endsAt)} />
        <Fact compact id={`txtCalendarEventCategory${String(entry.id)}`} label="Category" value={entry.categoryName} />
        <Fact compact id={`txtCalendarEventType${String(entry.id)}`} label="Event Type" value={entry.eventTypeName ?? '-'} />
        <Show when={detail.data}>
          <Fact compact id={`txtCalendarEventCoordinator${String(entry.id)}`} label="Coordinator" value={detail.data?.coordinatorName} />
          <Fact compact id={`txtCalendarEventCapacity${String(entry.id)}`} label="Capacity" value={String(detail.data?.numberOfParticipants ?? 0)} />
          <Fact compact id={`txtCalendarEventMode${String(entry.id)}`} label="Mode Of Event" value={calendarModeText(detail.data?.modeOfEvent ?? 0)} />
        </Show>
      </Grid>
      <Row gap={2} wrap>
        <Badge tone="info" dot>{entry.statusName}</Badge>
        <Show when={entry.locationName !== ''}>
          <Text id={`txtCalendarEventLocation${String(entry.id)}`} size="xs" tone="muted">{entry.locationName}</Text>
        </Show>
      </Row>
    </Stack>
  )
  //#endregion
}
