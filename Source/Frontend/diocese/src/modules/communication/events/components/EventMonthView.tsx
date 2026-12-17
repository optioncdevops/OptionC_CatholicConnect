import { useMemo, useState } from 'react'
import { useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { CalendarFilterChips, MonthCalendar, type CalendarEvent } from '@app/components/calendar'
import { Select } from '@app/components/formControls'
import { FilterBar, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, Modal } from '@app/components/ui'
import { formatLongDate } from '@app/utilities/dateFormat'
import { joinFilled } from '@app/utilities/valueConvert'
import { useEventCalendar, useEventOptions } from '../hooks/useEvents'
import type { EventCalendarSource } from '../types/Event.types'
import {
  ALL_EVENT_CALENDAR_SOURCES, EVENT_CALENDAR_MAX_PER_DAY, EVENT_CALENDAR_SOURCES, calendarFromState, eventMonthFromReturnState, filterEventCalendarEntries, isEventMonthEmpty,
  lookupOptions, toEventCalendarEntries, toEventCalendarQuery, toEventCalendarReturnState, toEventCalendarSources, toEventViewState,
} from '../utils/eventUtils'

export interface EventMonthViewProps {
  /** The title of the page the view sits on (the title of its alerts). */
  pageTitle: string
  /** The route of the screen the view sits on (`/events`, `/diocese-calendar`): the event view's Back returns there. */
  origin: string
}

/**
 * The Month view of the events: the shared `MonthCalendar` (drawn without a card of its own, inside the page's panel) over `GetEventCalendar` for the days of the
 * shown grid, with a Category filter and the Diocese / Parish source chips, which are also the colour legend (a diocese event in the warning tone, a parish event
 * in the primary tone). A click opens the event (`/view-event`, the id, this screen and the shown month, category and sources in `location.state`); its Back
 * brings that state back, so the view opens where the person left it. A day's dialog lists its events with the time and category.
 */
export function EventMonthView({ pageTitle, origin }: EventMonthViewProps) {
  //#region Hooks
  const navigate = useNavigate()
  const { state } = useLocation()
  const options = useEventOptions()
  //#endregion

  //#region States
  const [returned] = useState(() => calendarFromState(state))
  const [month, setMonth] = useState<Date>(() => eventMonthFromReturnState(returned))
  const [categoryId, setCategoryId] = useState(returned?.categoryId ?? '')
  const [sources, setSources] = useState<EventCalendarSource[]>(() => returned?.sources ?? [...ALL_EVENT_CALENDAR_SOURCES])
  const [openDay, setOpenDay] = useState('')
  const query = useMemo(() => toEventCalendarQuery(month, categoryId), [month, categoryId])
  const calendar = useEventCalendar(query)
  //#endregion

  //#region Functions
  const loading = calendar.isLoading || calendar.isFetching
  const categories = useMemo(() => lookupOptions(options.data?.categories ?? []), [options.data])
  const allEntries = useMemo(() => toEventCalendarEntries(calendar.data ?? [], query), [calendar.data, query])
  const entries = useMemo(() => filterEventCalendarEntries(allEntries, sources), [allEntries, sources])
  const dayEntries = useMemo(() => entries.filter((entry) => entry.date === openDay), [entries, openDay])
  const sourceChips = useMemo(() => EVENT_CALENDAR_SOURCES.map((source) => ({ ...source, count: allEntries.filter((entry) => entry.source === source.key).length })), [allEntries])
  const monthIsEmpty = !loading && !calendar.error && isEventMonthEmpty(entries, month)
  //#endregion

  //#region Handlers
  const openEntry = (eventId: number) => {
    void navigate('/view-event', { state: toEventViewState(eventId, origin, toEventCalendarReturnState(month, categoryId, sources)) })
  }
  const openEvent = (event: CalendarEvent) => {
    const entry = entries.find((item) => item.id === event.id)
    if (entry) openEntry(entry.eventId)
  }
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={calendar.error ?? options.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(calendar.error ?? options.error)}</Alert>
      </Show>
      <FilterBar>
        <Select id="filterEventCalendarCategory" label="Category" placeholder="All" value={categoryId} onChange={(value) => { setCategoryId(value ?? '') }} options={categories} />
      </FilterBar>
      <CalendarFilterChips id="filterEventCalendarSource" label="Source" chips={sourceChips} value={sources} onChange={(keys) => { setSources(toEventCalendarSources(keys)) }} />
      <Show when={monthIsEmpty}>
        <Text id="txtNoEventsThisMonth" tone="muted">No Events This Month</Text>
      </Show>
      <MonthCalendar id="calEvents" embedded month={month} onMonthChange={setMonth} events={entries} onEventClick={openEvent} loading={loading} maxEventsPerDay={EVENT_CALENDAR_MAX_PER_DAY} onDayClick={setOpenDay} />
      <Modal id="dlgEventDay" open={openDay !== ''} onClose={() => { setOpenDay('') }} title={formatLongDate(openDay)} size="sm">
        <Stack gap={3}>
          <Show when={dayEntries.length === 0}>
            <Text tone="muted">No Events</Text>
          </Show>
          {dayEntries.map((entry) => (
            <Stack key={entry.id} gap={1}>
              <Button id={`btnEventDay${entry.id}`} variant="ghost" fullWidth onClick={() => { openEntry(entry.eventId) }}>{entry.title}</Button>
              <Text id={`txtEventDay${entry.id}`} tone="muted">{joinFilled([entry.timeText === '-' ? null : entry.timeText, entry.categoryName, entry.source === 'diocese' ? 'Diocese Event' : 'Parish Event'], ' | ')}</Text>
            </Stack>
          ))}
        </Stack>
      </Modal>
    </Stack>
  )
  //#endregion
}
