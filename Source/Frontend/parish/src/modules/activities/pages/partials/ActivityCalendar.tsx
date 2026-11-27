import { useMemo, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { MonthCalendar, type CalendarEvent } from '@app/components/calendar'
import { Select } from '@app/components/formControls'
import { FilterBar, Show, Stack } from '@app/components/layout'
import { Alert } from '@app/components/ui'
import { useActivityCalendar } from '../../hooks/useActivities'
import type { ActivityKind } from '../../types/Activity.types'
import { ACTIVITY_KIND_OPTIONS, activityKindOf, calendarRange, currentMonth, toCalendarEvents } from '../../utils/activityUtils'

export interface ActivityCalendarProps {
  pageTitle: string
}

/**
 * The calendar of the Activities page (legacy CalendarView): the activities of every kind of the parish in the month shown, filtered by kind on the page (the
 * month is a bounded list); a click opens the activity in the form of its kind.
 */
export function ActivityCalendar({ pageTitle }: ActivityCalendarProps) {
  //#region Hooks
  const navigate = useNavigate()
  //#endregion

  //#region States
  const [month, setMonth] = useState<Date>(currentMonth)
  const [kindFilter, setKindFilter] = useState<string | null>(null)
  const range = useMemo(() => calendarRange(month), [month])
  const calendar = useActivityCalendar(range.fromDate, range.toDate)
  //#endregion

  //#region Functions
  const rows = useMemo(
    () => (calendar.data ?? []).filter((row) => kindFilter === null || activityKindOf(row.parentKind) === kindFilter),
    [calendar.data, kindFilter],
  )
  const events = useMemo(() => toCalendarEvents(rows), [rows])
  //#endregion

  //#region Handlers
  const openEvent = (event: CalendarEvent) => {
    const row = rows.find((item) => item.id === event.id)
    const kind: ActivityKind | undefined = row ? activityKindOf(row.parentKind) : undefined
    if (!row || !kind) return
    void navigate('/edit-activity', { state: { kind, parentId: row.parentId ?? undefined, id: row.id } })
  }
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <FilterBar>
        <Select
          id="filterActivityKind"
          label="Category"
          placeholder="All"
          value={kindFilter}
          onChange={setKindFilter}
          options={ACTIVITY_KIND_OPTIONS}
          hint="Clear the category to show every activity of the month."
        />
      </FilterBar>
      <Show when={calendar.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(calendar.error)}</Alert>
      </Show>
      <MonthCalendar id="calActivities" month={month} onMonthChange={setMonth} events={events} onEventClick={openEvent} loading={calendar.isLoading || calendar.isFetching} maxEventsPerDay={3} />
    </Stack>
  )
  //#endregion
}
