import { useMemo, useState } from 'react'
import { ExternalLink, List } from 'lucide-react'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { currentMonth, MonthCalendar, type CalendarEvent } from '@app/components/calendar'
import { Fact, Grid, PageHeader, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, Icon, Modal } from '@app/components/ui'
import { formatDate, formatDateTime } from '@app/utilities/dateFormat'
import { useEventsCalendar } from '../hooks/useEventsCalendar'
import { calendarEventId, calendarRange, toCalendarEvents } from '../utils/eventsCalendarUtils'

const PAGE_TITLE = 'Events Calendar'

/** The route of this page: the view page of an event returns here (router state `from`). */
const CALENDAR_PATH = '/events-calendar'

/**
 * Events Calendar (legacy `calendar-events`): the events of the parish one month at a time, read only. An event shows a quick preview (dates, place, status) with an Open
 * Event button for its view page; a multi-day event is one bar across its days. A day number or "+N More" opens the list of that day's events, a legend explains the three
 * colours (it is only a legend, not a filter) and an empty month says so.
 */
export default function EventsCalendarPage() {
  //#region Hooks
  const navigate = useNavigate()
  //#endregion

  //#region States
  const [month, setMonth] = useState<Date>(currentMonth)
  const [day, setDay] = useState<string | null>(null)
  const [previewId, setPreviewId] = useState<string | null>(null)
  const range = useMemo(() => calendarRange(month), [month])
  const entries = useEventsCalendar(range.startDate, range.endDate)
  const events = useMemo(() => toCalendarEvents(entries.data ?? [], range.startDate, range.endDate), [entries.data, range])
  const dayEvents = useMemo(() => (day === null ? [] : events.filter((event) => event.date === day)), [events, day])
  const preview = useMemo(() => (previewId === null ? undefined : (entries.data ?? []).find((entry) => String(entry.id) === previewId)), [entries.data, previewId])
  const isEmpty = !entries.isLoading && !entries.isFetching && !entries.error && events.length === 0
  //#endregion

  //#region Handlers
  const showPreview = (event: CalendarEvent) => { setPreviewId(calendarEventId(event)) }
  const openEvent = (id: string) => { void navigate(`/events/${id}`, { state: { from: CALENDAR_PATH } }) }
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} actions={<Button id="btnEventsListView" variant="outline" startIcon={<Icon as={List} />} onClick={() => { void navigate('/events') }}>List View</Button>} />
      <Show when={entries.error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(entries.error)}</Alert>
      </Show>
      <Row gap={3} wrap>
        <Text id="txtCalendarLegend" size="sm" tone="muted">Legend:</Text>
        <Badge tone="neutral">Past</Badge>
        <Badge tone="success">Running</Badge>
        <Badge tone="primary">Upcoming</Badge>
      </Row>
      <Show when={isEmpty}>
        <Alert tone="info" title={PAGE_TITLE}>There are no events in this month. Use Previous Month or Next Month to look at another one.</Alert>
      </Show>
      <MonthCalendar
        id="calEvents"
        month={month}
        onMonthChange={setMonth}
        events={events}
        onEventClick={showPreview}
        onDayClick={setDay}
        loading={entries.isLoading || entries.isFetching}
        maxEventsPerDay={2}
      />
      <Modal id="dlgCalendarDay" open={day !== null && previewId === null} onClose={() => { setDay(null) }} title={day === null ? 'Events' : `Events On ${formatDate(day)}`} size="md">
        <Stack gap={2}>
          <Show when={dayEvents.length === 0}>
            <Text id="txtCalendarDayEmpty" tone="muted">No events on this day.</Text>
          </Show>
          {dayEvents.map((event) => (
            <Button key={event.id} id={`btnCalendarDayEvent${String(event.id)}`} variant="outline" onClick={() => { showPreview(event) }}>{event.title}</Button>
          ))}
        </Stack>
      </Modal>
      <Modal
        id="dlgCalendarPreview"
        open={preview !== undefined}
        onClose={() => { setPreviewId(null) }}
        title={preview?.name ?? 'Event'}
        size="md"
        footer={
          <>
            <Button id="btnCalendarOpenEvent" variant="primary" startIcon={<Icon as={ExternalLink} />} onClick={() => { if (previewId !== null) openEvent(previewId) }}>Open Event</Button>
            <Button id="btnCalendarPreviewClose" variant="outline" onClick={() => { setPreviewId(null) }}>Close</Button>
          </>
        }
      >
        <Grid cols={2}>
          <Fact id="txtPreviewStarts" label="Starts" value={formatDateTime(preview?.startsAt)} />
          <Fact id="txtPreviewEnds" label="Ends" value={formatDateTime(preview?.endsAt)} />
          <Fact id="txtPreviewLocation" label="Location" value={preview?.locationName} />
          <Fact id="txtPreviewStatus" label="Status" value={preview?.statusName} />
          <Fact id="txtPreviewCategory" label="Category" value={preview?.categoryName} />
          <Fact id="txtPreviewType" label="Event Type" value={preview?.eventTypeName} />
        </Grid>
      </Modal>
    </Stack>
  )
  //#endregion
}
