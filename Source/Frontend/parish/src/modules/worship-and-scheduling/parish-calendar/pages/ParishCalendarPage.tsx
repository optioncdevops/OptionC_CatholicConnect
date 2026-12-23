import { useMemo, useState } from 'react'
import { CalendarDays, ChevronLeft, ChevronRight, List, Plus, X } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { AgendaList, MonthCalendar, addMonths, currentMonth, longDate, monthTitle, type AgendaItem, type CalendarEvent } from '@app/components/calendar'
import { MultiSelect } from '@app/components/formControls'
import { Heading, PageHeader, PagePanel, Row, Show, Stack } from '@app/components/layout'
import { Alert, Button, Tabs, Icon, Modal } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useCalendarCategories, useParishCalendar } from '../hooks/useParishCalendar'
import type { ParishCalendarEntry, ParishCalendarView } from '../types/ParishCalendar.types'
import {
  calendarGridRange, calendarMonthRange, categoryNames, categoryTones, entriesByKey, entriesInRange, hiddenCategories, toAgendaItems, toCalendarEvents,
  toCategoryOptions, visibleEntries,
} from '../utils/parishCalendarUtils'
import { CalendarEntryModal } from './partials/CalendarEntryModal'

const PAGE_TITLE = 'Parish Calendar'

/**
 * Parish Calendar (feature 58, was Liturgy Calendar): everything dated in the parish, one month at a time, as a month grid or a list. Besides its own items
 * (Add Item) it shows the activities, meetings, worship services, rehearsals, masses and liturgy readings of the parish, each in its category and colour; the
 * Category filter (a multi-select; nothing picked shows every category) filters the month. A click opens the details; a calendar item is edited from there.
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
  const [onKeys, setOnKeys] = useState<string[]>([])
  const [opened, setOpened] = useState<{ entry: ParishCalendarEntry; day: string } | null>(null)
  const [dayOpen, setDayOpen] = useState<string | null>(null)
  const grid = useMemo(() => calendarGridRange(month), [month])
  const monthRange = useMemo(() => calendarMonthRange(month), [month])
  const calendar = useParishCalendar(grid.fromDate, grid.toDate)
  //#endregion

  //#region Functions
  const categoryList = useMemo(() => categories.data ?? [], [categories.data])
  const tones = useMemo(() => categoryTones(categoryList), [categoryList])
  const names = useMemo(() => categoryNames(categoryList), [categoryList])
  const categoryOptions = useMemo(() => toCategoryOptions(categoryList, entriesInRange(calendar.data ?? [], monthRange.fromDate, monthRange.toDate)), [categoryList, calendar.data, monthRange])
  const entries = useMemo(() => visibleEntries(calendar.data ?? [], hiddenCategories(categoryList, onKeys)), [calendar.data, categoryList, onKeys])
  const events = useMemo(() => toCalendarEvents(entries, tones, grid.fromDate, grid.toDate), [entries, tones, grid])
  const monthItems = useMemo(() => toAgendaItems(entries, tones, names, monthRange.fromDate, monthRange.toDate), [entries, tones, names, monthRange])
  const dayItems = useMemo(() => (dayOpen === null ? [] : toAgendaItems(entries, tones, names, dayOpen, dayOpen)), [entries, tones, names, dayOpen])
  const byKey = useMemo(() => entriesByKey(entries, grid.fromDate, grid.toDate), [entries, grid])
  const loading = categories.isLoading || calendar.isLoading || calendar.isFetching
  //#endregion

  //#region Handlers
  const openKey = (key: string | number) => {
    setOpened(byKey.get(String(key)) ?? null)
    setDayOpen(null)
  }
  const openEvent = (event: CalendarEvent) => { openKey(event.id) }
  const openItem = (item: AgendaItem) => { openKey(item.id) }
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
            <Tabs<ParishCalendarView>
              id="navCalendarView"
             
              items={[
                { key: 'month', id: 'tabMonthView', label: 'Month View', icon: <Icon as={CalendarDays} /> },
                { key: 'list', id: 'tabListView', label: 'List View', icon: <Icon as={List} /> },
              ]}
              value={view}
              onChange={setView}
            />
            <Show when={view === 'list'}>
              <Row gap={2} wrap>
                <Button id="btnListPrevious" variant="outline" size="sm" startIcon={<Icon as={ChevronLeft} />} onClick={() => { setMonth(addMonths(month, -1)) }}>Previous</Button>
                <Button id="btnListToday" variant="outline" size="sm" onClick={() => { setMonth(currentMonth()) }}>Today</Button>
                <Button id="btnListNext" variant="outline" size="sm" endIcon={<Icon as={ChevronRight} />} onClick={() => { setMonth(addMonths(month, 1)) }}>Next</Button>
                <Heading id="txtListMonth" level={3}>{monthTitle(month)}</Heading>
              </Row>
            </Show>
          </Row>
          <MultiSelect name="filterCategory" label="Category" placeholder="All categories" options={categoryOptions} value={onKeys} onValueChange={setOnKeys} loading={categories.isLoading} searchable />
          {view === 'month' ? (
            <MonthCalendar id="calParish" month={month} onMonthChange={setMonth} events={events} onEventClick={openEvent} onDayClick={setDayOpen} loading={loading} maxEventsPerDay={3} embedded />
          ) : (
            <AgendaList id="tblParishCalendar" items={monthItems} onItemClick={openItem} loading={loading} emptyTitle="Nothing Scheduled This Month" />
          )}
        </Stack>
      </PagePanel>
      {dayOpen !== null ? (
        <Modal
          id="dlgCalendarDay"
          open
          onClose={() => { setDayOpen(null) }}
          title={longDate(dayOpen)}
          size="lg"
          footer={
            <Row gap={2} justify="center">
              <Show when={access.canWrite}>
                <Button id="btnAddCalendarItemOnDay" startIcon={<Icon as={Plus} />} onClick={() => { addItem(dayOpen) }}>Add Item</Button>
              </Show>
              <Button id="btnCloseCalendarDay" variant="outline" startIcon={<Icon as={X} />} onClick={() => { setDayOpen(null) }}>Close</Button>
            </Row>
          }
        >
          <AgendaList id="tblCalendarDay" items={dayItems} onItemClick={openItem} emptyTitle="Nothing Scheduled" hideDayHeadings />
        </Modal>
      ) : null}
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
