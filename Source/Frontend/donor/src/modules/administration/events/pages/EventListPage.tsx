import { useMemo, useState } from 'react'
import { Eye, Mail, Pencil, Trash2 } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { DatePicker, Select, type DateRange } from '@app/components/formControls'
import { FilterBar, PageHeader, PagePanel, Show, Stack } from '@app/components/layout'
import { Alert, Badge, ConfirmDialog, Icon, LinkButton } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDate, isoDatePart } from '@app/utilities/dateFormat'
import { formatMoney } from '@app/utilities/money'
import { emptyToUndefined, idToText } from '@app/utilities/valueConvert'
import { useDeleteEvent, useEventDateRange, useEventList } from '../hooks/useEvents'
import type { EventListQuery, EventSummary } from '../types/Event.types'
import { EVENT_PATHS, EVENT_STATUS_OPTIONS, eventStatusLabel, eventStatusTone, statusFilterToId, toPageQuery } from '../utils/eventUtils'
import { EVENT_MESSAGES, isValidDateRange } from '../validators/Event.validator'
import { DONOR_EVENT_PATHS, canInviteDonors } from '../utils/donorEventUtils'
import { InviteDonorsModal } from './partials/InviteDonorsModal'

const PAGE_TITLE = 'Event Details'

/** Every data cell of the events table stays on one line: each column takes the width of its longest value and the table scrolls sideways (owner request 2026-12-04). */
const oneLine = (columns: ColumnDef<EventSummary>[]): ColumnDef<EventSummary>[] => columns.map((column) => ({ ...column, meta: { ...column.meta, nowrap: true } }))

/**
 * Event Details (`/events`, Admin; legacy EMS event grid): the not-deleted events of the signed-in Admin's organisation, paged, sorted
 * (`start`, the default newest first, `name`, `status`), searched (event name) and filtered (shown status, start-date range) on the server.
 * An Active event whose end date has passed is shown as Completed. Edit opens the form; Delete (confirmed) removes the event, donations keep it.
 * A click on a row opens nothing (owner request 2026-12-07): the event is opened from the View / Edit icons or its name.
 */
export default function EventListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(EVENT_PATHS.list)
  const remove = useDeleteEvent()
  const dateRange = useEventDateRange()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [status, setStatus] = useState('')
  const [chosenDates, setDates] = useState<DateRange | null>(null)
  const [toDelete, setToDelete] = useState<EventSummary | null>(null)
  const [toInvite, setToInvite] = useState<EventSummary | null>(null)
  // Until the user changes a date, the filter shows the default range the API reads from the events (legacy: earliest to latest event).
  const dates: DateRange = chosenDates ?? { from: isoDatePart(dateRange.data?.dateFrom), to: isoDatePart(dateRange.data?.dateTo) }
  const datesValid = isValidDateRange(dates.from, dates.to)
  const query: EventListQuery = {
    ...toPageQuery(state),
    statusId: statusFilterToId(status),
    dateFrom: datesValid ? emptyToUndefined(dates.from) : undefined,
    dateTo: datesValid ? emptyToUndefined(dates.to) : undefined,
  }
  const { data, isLoading, isFetching, error } = useEventList(query, !dateRange.isPending)
  //#endregion

  //#region Handlers
  const handleStatus = (value: string) => {
    setStatus(value)
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

  const handleDates = (value: DateRange) => {
    setDates(value)
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

  const confirmDelete = () => {
    if (!toDelete) return
    const lastOnPage = data?.items.length === 1 && state.pageIndex > 0
    remove.mutate(toDelete.eventId, {
      onSuccess: (result) => {
        notify.result(PAGE_TITLE, result)
        setToDelete(null)
        if (lastOnPage) setState((current) => ({ ...current, pageIndex: current.pageIndex - 1 }))
      },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<EventSummary>[]>(() => [
    ...oneLine([
    {
      id: 'name',
      header: 'Event Name',
      accessorKey: 'eventName',
      cell: ({ row }) => <LinkButton id={`lnkEventDetails${row.id}`} onClick={() => { void navigate(DONOR_EVENT_PATHS.details, { state: { eventId: row.original.eventId } }) }}>{row.original.eventName}</LinkButton>,
    },
    { id: 'start', header: 'Start Date', accessorFn: (row) => formatDate(row.startDate) },
    { id: 'endDate', header: 'End Date', accessorFn: (row) => formatDate(row.endDate), enableSorting: false },
    { id: 'location', header: 'Location', accessorFn: (row) => row.location || '-', enableSorting: false },
    {
      id: 'fundRaising',
      header: 'Fund Raising',
      enableSorting: false,
      accessorFn: (row) => (row.isFundRaising ? 'Yes' : 'No'),
      cell: ({ row }) => <Badge tone={row.original.isFundRaising ? 'success' : 'neutral'} dot>{row.original.isFundRaising ? 'Yes' : 'No'}</Badge>,
    },
    { id: 'targetAmount', header: 'Target Amount', accessorFn: (row) => (row.isFundRaising ? formatMoney(row.targetAmount) : '-'), enableSorting: false, meta: { align: 'right' } },
    { id: 'raisedAmount', header: 'Overall Funds Raised', accessorFn: (row) => (row.isFundRaising ? formatMoney(row.raisedAmount) : '-'), enableSorting: false, meta: { align: 'right' } },
    { id: 'donorCount', header: 'Donor Count', accessorKey: 'donorCount', enableSorting: false, meta: { align: 'right' } },
    { id: 'inKind', header: 'In Kind Gifts', accessorFn: (row) => (row.hasInKindItems ? 'Yes' : '-'), enableSorting: false },
    { id: 'postedOn', header: 'Posted On', accessorFn: (row) => formatDate(row.postedOn), enableSorting: false },
    {
      id: 'status',
      header: 'Status',
      accessorFn: (row) => eventStatusLabel(row.statusId),
      cell: ({ row }) => <Badge tone={eventStatusTone(row.original.statusId)}>{eventStatusLabel(row.original.statusId)}</Badge>,
    },
    { id: 'items', header: 'Items', accessorKey: 'itemCount', enableSorting: false, meta: { align: 'right' } },
    { id: 'images', header: 'Images', accessorKey: 'imageCount', enableSorting: false, meta: { align: 'right' } },
    ]),
    ...(access.canWrite
      // View, Edit, Delete, then the other actions (owner request 2026-12-07). View opens the event's page, as the event name does.
      ? [actionsColumn<EventSummary>((row) => [
          { key: 'view', id: 'menuItemViewEvent', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { void navigate(DONOR_EVENT_PATHS.details, { state: { eventId: row.eventId } }) } },
          { key: 'edit', id: 'menuItemEditEvent', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { void navigate(EVENT_PATHS.edit, { state: { id: row.eventId } }) } },
          { key: 'delete', id: 'menuItemDeleteEvent', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } },
          ...(canInviteDonors(row) ? [{ key: 'invite', id: 'menuItemInviteDonors', label: 'Invite Donors', icon: <Icon as={Mail} />, onSelect: () => { setToInvite(row) } }] : []),
        ])]
      : []),
  ], [navigate, access.canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <PagePanel>
      <FilterBar>
        <Select
          id="filterEventStatus"
          label="Status"
          placeholder="All statuses"
          options={EVENT_STATUS_OPTIONS}
          searchable={false}
          value={status}
          onChange={(value) => { handleStatus(value ?? '') }}
        />
        <DatePicker
          name="dtpEventStartDateFrom"
          label="Start Date From"
          placeholder="Select start date"
          format="MM/dd/yyyy"
          outputFormat="yyyy-MM-dd"
          maxDate={dates.to || undefined}
          value={dates.from}
          onChange={(value) => { handleDates({ ...dates, from: value ?? '' }) }}
        />
        <DatePicker
          name="dtpEventStartDateTo"
          label="Start Date To"
          placeholder="Select end date"
          format="MM/dd/yyyy"
          outputFormat="yyyy-MM-dd"
          minDate={dates.from || undefined}
          value={dates.to}
          error={datesValid ? undefined : EVENT_MESSAGES.endDateBeforeStart}
          onChange={(value) => { handleDates({ ...dates, to: value ?? '' }) }}
        />
      </FilterBar>
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblEvents"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => idToText(row.eventId)}
        loading={isLoading || isFetching}
        emptyTitle="No Events Found"
        emptyDescription={access.canWrite ? 'Try a different search, status or dates, or add the first event.' : 'Try a different search, status or dates.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      </PagePanel>
      <ConfirmDialog
        id="dlgDeleteEvent"
        open={toDelete !== null}
        title="Delete Event"
        message="Are you sure to delete this Event? This cannot be undone."
        recordName={toDelete?.eventName}
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={confirmDelete}
        onCancel={() => { setToDelete(null) }}
      />
      <InviteDonorsModal event={toInvite} pageTitle={PAGE_TITLE} onClose={() => { setToInvite(null) }} />
    </Stack>
  )
  //#endregion
}
