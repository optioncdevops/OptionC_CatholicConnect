import { useMemo, useState } from 'react'
import { List, Plus } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { currentMonth, MonthCalendar } from '@app/components/calendar'
import { PageHeader, Row, Show, Stack, Text, PagePanel } from '@app/components/layout'
import { Alert, Badge, Button, Icon, Modal } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDate } from '@app/utilities/dateFormat'
import { useEventsCalendar } from '../hooks/useEventsCalendar'
import { calendarEventId, calendarRange, toCalendarEvents } from '../utils/eventsCalendarUtils'
import { CalendarEventDetails } from './partials/CalendarEventDetails'

const PAGE_TITLE = 'Events Calendar'

/** The route of this page: the view page of an event returns here (router state `from`). */
const CALENDAR_PATH = '/events-calendar'

/**
 * Events Calendar (legacy `calendar-events`): the events of the parish one month at a time, read only. Resting the pointer on an event opens a details card (its cover image or logo, name, the start of its description, dates, category, type, coordinator, capacity, mode, status and place); there is no dialog for an event (owner request 2026-11-25); a multi-day event is one bar across its days. A day number or "+N More" opens the list of that day's events, a legend explains the three
 * colours (it is only a legend, not a filter) and an empty month says so.
 */
export default function EventsCalendarPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess('/events')
  //#endregion

  //#region States
  const [month, setMonth] = useState<Date>(currentMonth)
  const [day, setDay] = useState<string | null>(null)
  const range = useMemo(() => calendarRange(month), [month])
  const entries = useEventsCalendar(range.startDate, range.endDate)
  const events = useMemo(() => toCalendarEvents(entries.data ?? [], range.startDate, range.endDate), [entries.data, range])
  const dayEvents = useMemo(() => (day === null ? [] : events.filter((event) => event.date === day)), [events, day])
  const isEmpty = !entries.isLoading && !entries.isFetching && !entries.error && events.length === 0
  //#endregion

  //#region Handlers
  const openEvent = (id: string) => { void navigate(`/events/${id}`, { state: { from: CALENDAR_PATH } }) }
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} actions={(
        <>
          <Button id="btnEventsListView" variant="outline" startIcon={<Icon as={List} />} onClick={() => { void navigate('/events') }}>List View</Button>
          <Show when={access.canWrite}>
            <Button id="btnAddEvent" startIcon={<Icon as={Plus} />} onClick={() => { void navigate('/events/new') }}>Add Event</Button>
          </Show>
        </>
      )} />
      <PagePanel>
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
        renderEventHover={(event) => { const entry = (entries.data ?? []).find((item) => String(item.id) === calendarEventId(event)); return entry ? <CalendarEventDetails entry={entry} /> : null }}
        onEventClick={(event) => { openEvent(calendarEventId(event)) }}
        onDayClick={setDay}
        loading={entries.isLoading || entries.isFetching}
        maxEventsPerDay={2}
      />
      </PagePanel>
      <Modal id="dlgCalendarDay" open={day !== null} onClose={() => { setDay(null) }} title={day === null ? 'Events' : `Events On ${formatDate(day)}`} size="md">
        <Stack gap={2}>
          <Show when={dayEvents.length === 0}>
            <Text id="txtCalendarDayEmpty" tone="muted">No events on this day.</Text>
          </Show>
          {dayEvents.map((event) => (
            <Button key={event.id} id={`btnCalendarDayEvent${String(event.id)}`} variant="outline" onClick={() => { openEvent(calendarEventId(event)) }}>{event.title}</Button>
          ))}
        </Stack>
      </Modal>
    </Stack>
  )
  //#endregion
}
