import { useMemo, useState } from 'react'
import { Pencil, Plus, Trash2 } from 'lucide-react'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { DateRangeField, NativeSelect, type DateRange } from '@app/components/form'
import { Grid, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDate } from '@app/utilities/dateFormat'
import { formatCurrency } from '@app/utilities/format'
import { emptyToUndefined, idToText } from '@app/utilities/valueConvert'
import { useDeleteEvent, useEventList } from '../hooks/useEvents'
import type { EventListQuery, EventSummary } from '../types/Event.types'
import { EVENT_PATHS, EVENT_STATUS_OPTIONS, eventStatusLabel, eventStatusTone, statusFilterToId, toPageQuery } from '../utils/eventUtils'
import { EVENT_MESSAGES, isValidDateRange } from '../validators/Event.validator'

const PAGE_TITLE = 'Event Details'

/**
 * Event Details (`/events`, Admin; legacy EMS event grid): the not-deleted events of the signed-in Admin's organisation, paged, sorted
 * (`start`, the default newest first, `name`, `status`), searched (event name) and filtered (shown status, start-date range) on the server.
 * An Active event whose end date has passed is shown as Completed. Edit opens the form; Delete (confirmed) removes the event, donations keep it.
 */
export default function EventListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(EVENT_PATHS.list)
  const remove = useDeleteEvent()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [status, setStatus] = useState('')
  const [dates, setDates] = useState<DateRange>({ from: '', to: '' })
  const [toDelete, setToDelete] = useState<EventSummary | null>(null)
  const datesValid = isValidDateRange(dates.from, dates.to)
  const query: EventListQuery = {
    ...toPageQuery(state),
    statusId: statusFilterToId(status),
    dateFrom: datesValid ? emptyToUndefined(dates.from) : undefined,
    dateTo: datesValid ? emptyToUndefined(dates.to) : undefined,
  }
  const { data, isLoading, isFetching, error } = useEventList(query)
  //#endregion

  //#region Handlers
  const handleAdd = () => { void navigate(EVENT_PATHS.add) }

  const handleEdit = (event: EventSummary) => { void navigate(EVENT_PATHS.edit, { state: { id: event.eventId } }) }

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
    { id: 'name', header: 'Event Name', accessorKey: 'eventName' },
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
    { id: 'targetAmount', header: 'Target Amount', accessorFn: (row) => (row.isFundRaising ? formatCurrency(row.targetAmount) : '-'), enableSorting: false, meta: { align: 'right' } },
    {
      id: 'status',
      header: 'Status',
      accessorFn: (row) => eventStatusLabel(row.statusId),
      cell: ({ row }) => <Badge tone={eventStatusTone(row.original.statusId)}>{eventStatusLabel(row.original.statusId)}</Badge>,
    },
    { id: 'items', header: 'Items', accessorKey: 'itemCount', enableSorting: false, meta: { align: 'right' } },
    { id: 'images', header: 'Images', accessorKey: 'imageCount', enableSorting: false, meta: { align: 'right' } },
    ...(access.canWrite
      ? [actionsColumn<EventSummary>((row) => [
          { key: 'edit', id: 'menuItemEditEvent', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { void navigate(EVENT_PATHS.edit, { state: { id: row.eventId } }) } },
          { key: 'delete', id: 'menuItemDeleteEvent', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } },
        ])]
      : []),
  ], [navigate, access.canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={access.canWrite ? <Button id="btnAddEvent" startIcon={<Icon as={Plus} />} onClick={handleAdd}>Add Event</Button> : undefined}
      />
      <Grid cols={2}>
        <NativeSelect
          id="filterEventStatus"
          label="Status"
          placeholder="All statuses"
          options={[...EVENT_STATUS_OPTIONS]}
          value={status}
          onChange={(e) => { handleStatus(e.target.value) }}
        />
        <DateRangeField id="dtpEventStartDate" label="Start Date" value={dates} onChange={handleDates} error={datesValid ? undefined : EVENT_MESSAGES.endDateBeforeStart} />
      </Grid>
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblEvents"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => idToText(row.eventId)}
        loading={isLoading || isFetching}
        searchPlaceholder="Search by event name..."
        onRowClick={access.canWrite ? handleEdit : undefined}
        emptyTitle="No Events Found"
        emptyDescription={access.canWrite ? 'Try a different search, status or dates, or add the first event.' : 'Try a different search, status or dates.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <ConfirmDialog
        id="dlgDeleteEvent"
        open={toDelete !== null}
        title="Delete Event"
        message="Are You Sure To Delete This Event?"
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
