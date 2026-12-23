import { useMemo, useState } from 'react'
import { CalendarDays, ChevronLeft, ChevronRight, List, Plus } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { AgendaList, CalendarLayout, CalendarLegend, DaySpotlight, MonthCalendar, UpcomingList, addMonths, currentMonth, monthTitle, type AgendaItem, type CalendarEvent } from '@app/components/calendar'
import { Heading, PageHeader, PagePanel, Row, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, IconButton, Tabs } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { shiftIsoDate, todayIsoDate } from '@app/utilities/dateFormat'
import { useCalendarCategories, useParishCalendar } from '../hooks/useParishCalendar'
import type { ParishCalendarEntry, ParishCalendarView } from '../types/ParishCalendar.types'
import {
  calendarGridRange, calendarMonthRange, categoryNames, categoryTones, entriesByKey, entriesInRange, hiddenCategories, toAgendaItems, toCalendarEvents,
  toCategoryChips, visibleEntries,
} from '../utils/parishCalendarUtils'
import { CalendarEntryModal } from './partials/CalendarEntryModal'

const PAGE_TITLE = 'Parish Calendar'
const UPCOMING_ROWS = 5

/**
 * Parish Calendar (feature 58, was Liturgy Calendar): everything dated in the parish, one month at a time, as a month grid or a list. Besides its own items
 * (Add Item) it shows the activities, meetings, worship services, rehearsals, masses and liturgy readings of the parish, each in its category and colour. Beside
 * the calendar: the selected day (today at first), what comes next and the category filter. A click on an entry opens its details; a calendar item is edited
 * from there.
 */
export default function ParishCalendarPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess('/parish-calendar')
  const categories = useCalendarCategories()
  //#endregion

  //#region States
  const [view, setView] = useState<ParishCalendarView>('month')
  const [month, setMonth] = useState<Date>(() => currentMonth())
  const [onKeys, setOnKeys] = useState<string[] | null>(null)
  const [opened, setOpened] = useState<{ entry: ParishCalendarEntry; day: string } | null>(null)
  const [picked, setPicked] = useState<string | null>(null)
  const grid = useMemo(() => calendarGridRange(month), [month])
  const monthRange = useMemo(() => calendarMonthRange(month), [month])
  const calendar = useParishCalendar(grid.fromDate, grid.toDate)
  //#endregion

  //#region Functions
  const categoryList = useMemo(() => categories.data ?? [], [categories.data])
  const tones = useMemo(() => categoryTones(categoryList), [categoryList])
  const names = useMemo(() => categoryNames(categoryList), [categoryList])
  const chips = useMemo(() => toCategoryChips(categoryList, entriesInRange(calendar.data ?? [], monthRange.fromDate, monthRange.toDate)), [categoryList, calendar.data, monthRange])
  const chipKeys = onKeys ?? chips.map((chip) => chip.key)
  const entries = useMemo(() => visibleEntries(calendar.data ?? [], onKeys === null ? new Set<number>() : hiddenCategories(categoryList, onKeys)), [calendar.data, categoryList, onKeys])
  const events = useMemo(() => toCalendarEvents(entries, tones, grid.fromDate, grid.toDate), [entries, tones, grid])
  const monthItems = useMemo(() => toAgendaItems(entries, tones, names, monthRange.fromDate, monthRange.toDate), [entries, tones, names, monthRange])
  // The picked day, else today when it is in the month shown, else the first of the month.
  const today = todayIsoDate()
  const selected = picked ?? (today >= monthRange.fromDate && today <= monthRange.toDate ? today : monthRange.fromDate)
  const dayItems = useMemo(() => toAgendaItems(entries, tones, names, selected, selected), [entries, tones, names, selected])
  const upcoming = useMemo(() => toAgendaItems(entries, tones, names, shiftIsoDate(selected, 0, 1), grid.toDate).slice(0, UPCOMING_ROWS), [entries, tones, names, selected, grid])
  const byKey = useMemo(() => entriesByKey(entries, grid.fromDate, grid.toDate), [entries, grid])
  const loading = categories.isLoading || calendar.isLoading || calendar.isFetching
  //#endregion

  //#region Handlers
  const openKey = (key: string | number) => {
    setOpened(byKey.get(String(key)) ?? null)
  }
  const openEvent = (event: CalendarEvent) => { openKey(event.id) }
  const openItem = (item: AgendaItem) => { openKey(item.id) }
  const showMonth = (next: Date) => {
    setMonth(next)
    setPicked(null)
  }
  const addItem = (date?: string) => { void navigate('/add-calendar-item', { state: date ? { date } : undefined }) }
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <Show when={access.canWrite}>
            <Button id="btnAddCalendarItem" startIcon={<Icon as={Plus} />} onClick={() => { addItem() }}>Add Item</Button>
          </Show>
        }
      />
      <Show when={categories.error || calendar.error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(categories.error ?? calendar.error)}</Alert>
      </Show>
      <PagePanel>
        <Stack gap={4}>
          <Row gap={3} justify="between" wrap>
            <Row gap={2} wrap>
              <IconButton id="ibtnCalendarPrevious" label="Previous Month" icon={<Icon as={ChevronLeft} />} onClick={() => { showMonth(addMonths(month, -1)) }} />
              <Heading id="txtCalendarMonth" level={2}>{monthTitle(month)}</Heading>
              <IconButton id="ibtnCalendarNext" label="Next Month" icon={<Icon as={ChevronRight} />} onClick={() => { showMonth(addMonths(month, 1)) }} />
              <Button id="btnCalendarToday" variant="outline" size="sm" onClick={() => { showMonth(currentMonth()) }}>Today</Button>
            </Row>
            <Tabs<ParishCalendarView>
              id="navCalendarView"
              items={[
                { key: 'month', id: 'tabMonthView', label: 'Month View', icon: <Icon as={CalendarDays} /> },
                { key: 'list', id: 'tabListView', label: 'List View', icon: <Icon as={List} /> },
              ]}
              value={view}
              onChange={setView}
            />
          </Row>
          <CalendarLayout
            main={view === 'month' ? (
              <MonthCalendar id="calParish" month={month} onMonthChange={showMonth} events={events} onEventClick={openEvent} onDayClick={setPicked} selectedDate={selected} loading={loading} maxEventsPerDay={3} hideHeader embedded />
            ) : (
              <AgendaList id="tblParishCalendar" items={monthItems} onItemClick={openItem} loading={loading} emptyTitle="Nothing Scheduled This Month" />
            )}
            aside={
              <>
                <DaySpotlight
                  id="pnlCalendarDay"
                  date={selected}
                  items={dayItems}
                  onItemClick={openItem}
                  action={access.canWrite ? <Button id="btnAddCalendarItemOnDay" variant="outline" startIcon={<Icon as={Plus} />} onClick={() => { addItem(selected) }}>Add On This Day</Button> : undefined}
                />
                <UpcomingList id="pnlCalendarUpcoming" title="Coming Up" items={upcoming} onItemClick={openItem} />
                <CalendarLegend id="filterCategory" label="Categories" chips={chips} value={chipKeys} onChange={setOnKeys} />
              </>
            }
          />
        </Stack>
      </PagePanel>
      {opened ? (
        <CalendarEntryModal
          entry={opened.entry}
          day={opened.day}
          categoryName={names.get(opened.entry.categoryId)}
          canWrite={access.canWrite}
          pageTitle={PAGE_TITLE}
          onClose={() => { setOpened(null) }}
        />
      ) : null}
    </Stack>
  )
  //#endregion
}
