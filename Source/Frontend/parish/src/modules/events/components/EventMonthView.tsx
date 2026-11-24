import { useMemo, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { MonthCalendar, type CalendarEvent } from '@app/components/calendar'
import { Select } from '@app/components/formControls'
import { FilterBar, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, Modal } from '@app/components/ui'
import { formatLongDate } from '@app/utilities/dateFormat'
import { useEventCalendar, useEventOptions } from '../hooks/useEvents'
import { currentEventMonth, lookupOptions, toEventCalendarEntries, toEventCalendarQuery } from '../utils/eventUtils'

export interface EventMonthViewProps {
  /** The title of the page the view sits on (the title of its alerts). */
  pageTitle: string
}

/**
 * The Month view of the events: the shared `MonthCalendar` over `GetEventCalendar` for the days of the shown grid, with a Category filter. Every occurrence of a
 * published event is shown on its days (a diocese event in the warning tone); a click opens the event (`/view-event`, the id in `location.state`).
 */
export function EventMonthView({ pageTitle }: EventMonthViewProps) {
  //#region Hooks
  const navigate = useNavigate()
  const options = useEventOptions()
  //#endregion

  //#region States
  const [month, setMonth] = useState<Date>(currentEventMonth)
  const [categoryId, setCategoryId] = useState('')
  const [openDay, setOpenDay] = useState('')
  const query = useMemo(() => toEventCalendarQuery(month, categoryId), [month, categoryId])
  const calendar = useEventCalendar(query)
  //#endregion

  //#region Functions
  const categories = useMemo(() => lookupOptions(options.data?.categories ?? []), [options.data])
  const entries = useMemo(() => toEventCalendarEntries(calendar.data ?? [], query), [calendar.data, query])
  const dayEntries = useMemo(() => entries.filter((entry) => entry.date === openDay), [entries, openDay])
  //#endregion

  //#region Handlers
  const openEvent = (event: CalendarEvent) => {
    const entry = entries.find((item) => item.id === event.id)
    if (entry) void navigate('/view-event', { state: { id: entry.eventId } })
  }
  const openEntry = (eventId: number) => { void navigate('/view-event', { state: { id: eventId } }) }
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
      <MonthCalendar id="calEvents" month={month} onMonthChange={setMonth} events={entries} onEventClick={openEvent} loading={calendar.isLoading || calendar.isFetching} maxEventsPerDay={3} onDayClick={setOpenDay} />
      <Modal id="dlgEventDay" open={openDay !== ''} onClose={() => { setOpenDay('') }} title={formatLongDate(openDay)} size="sm">
        <Stack gap={2}>
          <Show when={dayEntries.length === 0}>
            <Text tone="muted">No Events</Text>
          </Show>
          {dayEntries.map((entry) => (
            <Button key={entry.id} id={`btnEventDay${entry.id}`} variant="ghost" fullWidth onClick={() => { openEntry(entry.eventId) }}>{entry.title}</Button>
          ))}
        </Stack>
      </Modal>
    </Stack>
  )
  //#endregion
}
