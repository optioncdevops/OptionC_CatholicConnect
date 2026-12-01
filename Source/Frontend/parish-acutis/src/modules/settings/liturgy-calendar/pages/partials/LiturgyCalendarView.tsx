import { useMemo, useState } from 'react'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { MonthCalendar, currentMonth, type CalendarEvent } from '@app/components/calendar'
import { Show, Stack } from '@app/components/layout'
import { Alert } from '@app/components/ui'
import { useLiturgyCalendar } from '../../hooks/useLiturgyReadings'
import { liturgyIdOfEvent, monthWindow, toCalendarEvent } from '../../utils/liturgyReadingUtils'

const PAGE_TITLE = 'Liturgy Calendar'

interface LiturgyCalendarViewProps {
  /** True for the Read/Write right: a free day then opens the add form with its date. */
  canWrite: boolean
  /** Opens the popup of a reading. */
  onOpen: (id: number) => void
  /** Opens the add form with the date of a free day (`yyyy-MM-dd`). */
  onAddDay: (date: string) => void
}

/**
 * The month grid of the readings. It loads only the readings of the weeks it shows (`GetCalendar`, at most 42 days) and again when the
 * month changes; a click on a reading opens its popup, a click on a free day opens the add form with that date (Read/Write only).
 */
export function LiturgyCalendarView({ canWrite, onOpen, onAddDay }: LiturgyCalendarViewProps) {
  //#region States
  const [month, setMonth] = useState<Date>(() => currentMonth())
  //#endregion

  //#region Functions
  const { from, to } = monthWindow(month)
  const { data, isLoading, isFetching, error } = useLiturgyCalendar(from, to)
  const events = useMemo(() => (data ?? []).map(toCalendarEvent), [data])
  //#endregion

  //#region Handlers
  const handleEventClick = (event: CalendarEvent) => {
    const id = liturgyIdOfEvent(event)
    if (id !== undefined) onOpen(id)
  }

  const handleDayClick = (date: string) => {
    const reading = data?.find((item) => item.liturgyDate === date)
    if (reading) onOpen(reading.liturgyId)
    else if (canWrite) onAddDay(date)
  }
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <MonthCalendar
        id="calLiturgy"
        month={month}
        onMonthChange={setMonth}
        events={events}
        onEventClick={handleEventClick}
        onDayClick={handleDayClick}
        loading={isLoading || isFetching}
        maxEventsPerDay={2}
        embedded
      />
    </Stack>
  )
  //#endregion
}
