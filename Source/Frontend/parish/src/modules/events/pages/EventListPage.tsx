import { useMemo, useState } from 'react'
import { CalendarDays, Eye, FileText, List, Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Select } from '@app/components/formControls'
import { FilterBar, MoreFilters, PageHeader, PagePanel, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon, Tabs } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDate } from '@app/utilities/dateFormat'
import { ConvertToNewsModal, type ConvertToNewsTarget } from '../components/ConvertToNewsModal'
import { EventMonthView } from '../components/EventMonthView'
import { useDeleteEvent, useEventList, useEventOptions } from '../hooks/useEvents'
import type { EventFilters, EventRow } from '../types/Event.types'
import {
  INITIAL_EVENT_FILTERS, NEWS_PATH, clearMoreEventFilters, countMoreEventFilters, eventRecurrenceName, eventStatusName, eventStatusTone, eventTimeText, isPublishedEvent, lookupOptions,
  toEventQuery,
} from '../utils/eventUtils'
import { EVENT_FEATURED_OPTIONS, EVENT_SOURCE_OPTIONS, EVENT_STATUS_OPTIONS, EVENT_WHEN_OPTIONS, EVENT_WHEN_PAST } from '../validators/Event.validator'

const PAGE_TITLE = 'Events'

/** The views of the page. */
type EventView = 'list' | 'month'

/**
 * Events (`/events`, menu feature Events under Communication 17) in two views. List: the parish's own events (every status for a Read/Write role, the live ones
 * of the user's role otherwise) and the live diocese events aimed at this parish and the user's role, shown read only with a "Diocese" badge; paged, searched
 * (prefix of the title) and sorted on the server (`startDate`, `title`, `status`, `publishAt`), with the Source, Category, Status, Featured and When (Upcoming by
 * default) filters; Edit and Delete only where the API says `isEditable`. Month: the occurrences of the published events on the shared month calendar.
 */
export default function EventListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess('/events')
  const newsAccess = useFeatureAccess(NEWS_PATH)
  const options = useEventOptions()
  const remove = useDeleteEvent()
  //#endregion

  //#region States
  const [view, setView] = useState<EventView>('list')
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [filters, setFilters] = useState<EventFilters>(INITIAL_EVENT_FILTERS)
  const [toDelete, setToDelete] = useState<EventRow | null>(null)
  const [toConvert, setToConvert] = useState<ConvertToNewsTarget | null>(null)
  const { data, isLoading, isFetching, error } = useEventList(toEventQuery(filters, state))
  //#endregion

  //#region Functions
  const categories = useMemo(() => lookupOptions(options.data?.categories ?? []), [options.data])
  //#endregion

  //#region Handlers
  const changeFilter = (key: keyof EventFilters) => (value: string | null) => {
    setFilters((current) => ({ ...current, [key]: value ?? (key === 'source' || key === 'when' ? INITIAL_EVENT_FILTERS[key] : '') }))
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

  const clearMoreFilters = () => {
    setFilters(clearMoreEventFilters)
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

  const confirmDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.id, {
      onSuccess: (result) => {
        notify.result(PAGE_TITLE, result)
        setToDelete(null)
        if (data?.items.length === 1 && state.pageIndex > 0) setState((current) => ({ ...current, pageIndex: current.pageIndex - 1 }))
      },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<EventRow>[]>(() => [
    {
      id: 'title',
      header: 'Title',
      accessorKey: 'title',
      cell: ({ row }) => (
        <Row gap={2} wrap>
          <Text as="span">{row.original.title}</Text>
          <Show when={row.original.isDiocese}><Badge tone="info">Diocese</Badge></Show>
        </Row>
      ),
    },
    { id: 'category', header: 'Category', accessorKey: 'categoryName', enableSorting: false },
    { id: 'startDate', header: 'Start', accessorFn: (row) => formatDate(row.startDate) },
    { id: 'endDate', header: 'End', accessorFn: (row) => formatDate(row.endDate), enableSorting: false },
    { id: 'time', header: 'Time', accessorFn: (row) => eventTimeText(row.isAllDay, row.timeFrom, row.timeTo), enableSorting: false },
    { id: 'recurrence', header: 'Recurrence', accessorFn: (row) => eventRecurrenceName(row.recurrence), enableSorting: false },
    { id: 'venue', header: 'Venue', accessorFn: (row) => row.venueName ?? '-', enableSorting: false },
    {
      id: 'status',
      header: 'Status',
      accessorFn: (row) => eventStatusName(row.status),
      cell: ({ row }) => <Badge tone={eventStatusTone(row.original.status)} dot>{eventStatusName(row.original.status)}</Badge>,
    },
    { id: 'featured', header: 'Featured', accessorFn: (row) => (row.isFeatured ? 'Yes' : 'No'), enableSorting: false },
    actionsColumn<EventRow>((row) => [
      { key: 'view', id: 'menuItemViewEvent', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { void navigate('/view-event', { state: { id: row.id } }) } },
      ...(access.canWrite && row.isEditable
        ? [
            { key: 'edit', id: 'menuItemEditEvent', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { void navigate('/edit-event', { state: { id: row.id } }) } },
            { key: 'delete', id: 'menuItemDeleteEvent', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } },
          ]
        : []),
      ...(access.canWrite && newsAccess.canWrite && row.isEditable && filters.when === EVENT_WHEN_PAST && isPublishedEvent(row.status)
        ? [{ key: 'convert', id: 'menuItemConvertEventToNews', label: 'Convert To News', icon: <Icon as={FileText} />, onSelect: () => { setToConvert({ id: row.id, title: row.title }) } }]
        : []),
    ]),
  ], [navigate, access.canWrite, newsAccess.canWrite, filters.when])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <Show when={access.canWrite}>
            <Button id="btnAddEvent" startIcon={<Icon as={Plus} />} onClick={() => { void navigate('/add-event') }}>Add Event</Button>
          </Show>
        }
      />
      <PagePanel>
        <Tabs<EventView>
          id="tabsEvents"
          items={[
            { key: 'list', id: 'tabEventList', label: 'List', icon: <Icon as={List} /> },
            { key: 'month', id: 'tabEventMonth', label: 'Month', icon: <Icon as={CalendarDays} /> },
          ]}
          value={view}
          onChange={setView}
        />
        <Show when={view === 'month'}>
          <EventMonthView pageTitle={PAGE_TITLE} />
        </Show>
        <Show when={view === 'list'}>
          <Show when={error ?? options.error}>
            <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error ?? options.error)}</Alert>
          </Show>
          <FilterBar>
            <Select id="filterEventSource" label="Source" value={filters.source} onChange={changeFilter('source')} options={EVENT_SOURCE_OPTIONS} clearable={false} searchable={false} />
            <Select id="filterEventWhen" label="When" value={filters.when} onChange={changeFilter('when')} options={EVENT_WHEN_OPTIONS} clearable={false} searchable={false} />
            <Select id="filterEventCategory" label="Category" placeholder="All" value={filters.categoryId} onChange={changeFilter('categoryId')} options={categories} />
            <MoreFilters id="btnMoreEventFilters" activeCount={countMoreEventFilters(filters)} onClear={clearMoreFilters}>
              <Select id="filterEventStatus" label="Status" placeholder="All" value={filters.status} onChange={changeFilter('status')} options={EVENT_STATUS_OPTIONS} searchable={false} />
              <Select id="filterEventFeatured" label="Featured" placeholder="All" value={filters.featured} onChange={changeFilter('featured')} options={EVENT_FEATURED_OPTIONS} searchable={false} />
            </MoreFilters>
          </FilterBar>
          <DataTable
            level="secondary"
            id="tblEvents"
            columns={columns}
            data={data?.items ?? []}
            getRowId={(row) => String(row.id)}
            onRowClick={(row) => { void navigate('/view-event', { state: { id: row.id } }) }}
            loading={isLoading || isFetching}
            exportFileName="events"
            emptyTitle="No Events Found"
            emptyDescription={access.canWrite ? 'Try a different search or filter, or add the first event.' : 'Try a different search or filter.'}
            server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
          />
        </Show>
      </PagePanel>
      <ConvertToNewsModal target={toConvert} pageTitle={PAGE_TITLE} onClose={() => { setToConvert(null) }} />
      <ConfirmDialog
        id="dlgDeleteEvent"
        open={toDelete !== null}
        title="Delete Event"
        message={toDelete ? `${toDelete.title} Will Be Deleted. This Cannot Be Undone.` : ''}
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={confirmDelete}
        onCancel={() => { setToDelete(null) }}
      />
    </Stack>
  )
  //#endregion
}
