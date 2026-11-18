import { useMemo, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { currentMonth, MonthCalendar, type CalendarEvent } from '@app/components/calendar'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert } from '@app/components/ui'
import { useEventsCalendar } from '../hooks/useEventsCalendar'
import { calendarEventId, calendarRange, toCalendarEvents } from '../utils/eventsCalendarUtils'

const PAGE_TITLE = 'Events Calendar'

/** The route of this page: the view page of an event returns here (router state `from`). */
const CALENDAR_PATH = '/events-calendar'

/** Events Calendar (legacy `calendar-events`): the events of the parish one month at a time, read only; an event opens its view page. */
export default function EventsCalendarPage() {
  //#region Hooks
  const navigate = useNavigate()
  //#endregion

  //#region States
  const [month, setMonth] = useState<Date>(currentMonth)
  const range = useMemo(() => calendarRange(month), [month])
  const entries = useEventsCalendar(range.startDate, range.endDate)
  const events = useMemo(() => toCalendarEvents(entries.data ?? [], range.startDate, range.endDate), [entries.data, range])
  //#endregion

  //#region Handlers
  const openEvent = (event: CalendarEvent) => { void navigate(`/events/${calendarEventId(event)}`, { state: { from: CALENDAR_PATH } }) }
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Show when={entries.error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(entries.error)}</Alert>
      </Show>
      <MonthCalendar id="calEvents" month={month} onMonthChange={setMonth} events={events} onEventClick={openEvent} loading={entries.isLoading || entries.isFetching} maxEventsPerDay={2} />
    </Stack>
  )
  //#endregion
}
