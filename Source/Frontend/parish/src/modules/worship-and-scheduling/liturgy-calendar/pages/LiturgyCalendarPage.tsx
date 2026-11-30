import { useMemo, useState } from 'react'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { MonthCalendar, type CalendarEvent } from '@app/components/calendar'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert } from '@app/components/ui'
import { useLiturgyReadings } from '../hooks/useLiturgyCalendar'
import type { LiturgyReading } from '../types/LiturgyCalendar.types'
import { currentLiturgyMonth, liturgyRange, toLiturgyEvents } from '../utils/liturgyCalendarUtils'
import { LiturgyReadingDialog } from './partials/LiturgyReadingDialog'

const PAGE_TITLE = 'Liturgy Calendar'

/** Liturgy Calendar (legacy `liturgy-calendar`): the readings the Acutis portal publishes, one month at a time, read only (P46); a reading opens its texts. */
export default function LiturgyCalendarPage() {
  //#region States
  const [month, setMonth] = useState<Date>(currentLiturgyMonth)
  const [open, setOpen] = useState<LiturgyReading | null>(null)
  const range = useMemo(() => liturgyRange(month), [month])
  const readings = useLiturgyReadings(range.fromDate, range.toDate)
  const events = useMemo(() => toLiturgyEvents(readings.data ?? []), [readings.data])
  //#endregion

  //#region Handlers
  const openEvent = (event: CalendarEvent) => { setOpen(readings.data?.find((item) => item.id === event.id) ?? null) }
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Show when={readings.error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(readings.error)}</Alert>
      </Show>
      <MonthCalendar id="calLiturgy" month={month} onMonthChange={setMonth} events={events} onEventClick={openEvent} loading={readings.isLoading || readings.isFetching} maxEventsPerDay={2} />
      {open ? <LiturgyReadingDialog reading={open} onClose={() => { setOpen(null) }} /> : null}
    </Stack>
  )
  //#endregion
}