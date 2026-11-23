import { useMemo, useState } from 'react'
import { Eye, Pencil, Plus, Trash2 } from 'lucide-react'
import { useNavigate, useSearchParams } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon, Tabs } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDateTimeMedium } from '@app/utilities/dateFormat'
import { useDeleteEvent, useEventList } from '../hooks/useEvents'
import type { EventListSummaryRow, EventTabKey } from '../types/Event.types'
import { EVENT_TABS, canEditEvent, checklistText, eventTabFromQuery, toEventQuery, toLocalDateTime } from '../utils/eventUtils'
import { EventCoverThumb } from './partials/EventCoverThumb'

const PAGE_TITLE = 'Events'

/**
 * Events: the events of the signed-in user's parish in four tabs (All, Ongoing, Upcoming, Past; the API derives them from the dates on its own
 * clock), paged, searched (prefix of the name) and sorted on the server (the column ids are the sort keys the API whitelists: `name`, `startsAt`,
 * `endsAt`, `location`, `status`). Every role with Read can open an event; Edit and Delete show only with Write and only for an Upcoming event (the legacy rule).
 */
export default function EventListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const [params] = useSearchParams()
  const access = useFeatureAccess('/events')
  const remove = useDeleteEvent()
  //#endregion

  //#region States
  const [tab, setTab] = useState<EventTabKey>(() => eventTabFromQuery(params.get('tab')))
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [toDelete, setToDelete] = useState<EventListSummaryRow | null>(null)
  const { data, isLoading, isFetching, error } = useEventList(toEventQuery(tab, state))
  //#endregion

  //#region Handlers
  const changeTab = (key: EventTabKey) => {
    setTab(key)
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

  const confirmDelete = () => {
    if (!toDelete) return
    const lastOnPage = data?.items.length === 1 && state.pageIndex > 0
    remove.mutate(toDelete.id, {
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
  const columns = useMemo<ColumnDef<EventListSummaryRow>[]>(() => [
    { id: 'cover', header: 'Cover', enableSorting: false, cell: ({ row }) => <EventCoverThumb eventId={row.original.id} imageId={row.original.coverImageId} eventName={row.original.name} /> },
    { id: 'name', header: 'Event Name', accessorKey: 'name' },
    { id: 'startsAt', header: 'Starts', accessorFn: (row) => formatDateTimeMedium(toLocalDateTime(row.startDate, row.startTime)) },
    { id: 'endsAt', header: 'Ends', accessorFn: (row) => formatDateTimeMedium(toLocalDateTime(row.endDate, row.endTime)) },
    { id: 'location', header: 'Location', accessorKey: 'locationName' },
    { id: 'category', header: 'Category', accessorKey: 'categoryName', enableSorting: false },
    { id: 'participants', header: 'Registered', accessorFn: (row) => row.participantCount, enableSorting: false, meta: { align: 'right' } },
    { id: 'checklist', header: 'Checklist', accessorFn: (row) => checklistText(row), enableSorting: false, meta: { align: 'right' } },
    { id: 'status', header: 'Status', accessorKey: 'statusName', cell: ({ row }) => <Badge tone={row.original.isCompleted ? 'success' : 'primary'}>{row.original.statusName}</Badge> },
    actionsColumn<EventListSummaryRow>((row) => {
      const canChange = access.canWrite && canEditEvent(row)
      return [
        { key: 'view', id: 'menuItemViewEvent', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { void navigate(`/events/${String(row.id)}`) } },
        ...(canChange
          ? [
              { key: 'edit', id: 'menuItemEditEvent', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { void navigate(`/events/${String(row.id)}/edit`) } },
              { key: 'delete', id: 'menuItemDeleteEvent', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } },
            ]
          : []),
      ]
    }, (row) => row.name),
  ], [navigate, access.canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <Show when={access.canWrite}>
            <Button id="btnAddEvent" startIcon={<Icon as={Plus} />} onClick={() => { void navigate('/events/new') }}>Add Event</Button>
          </Show>
        }
      />
      <Tabs id="tabsEvents" items={EVENT_TABS.map((item) => ({ key: item.key, id: `tabEvents${item.label}`, label: item.label }))} value={tab} onChange={changeTab} />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblEvents"
        actionsPlacement="end"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        searchPlaceholder="Search By Event Name"
        exportFileName="events"
        initiallyHidden={['endsAt', 'category', 'checklist']}
        emptyTitle="No Events Found"
        emptyDescription={access.canWrite ? 'Try a different tab or search, or add the first event.' : 'Try a different tab or search.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <ConfirmDialog
        id="dlgDeleteEvent"
        open={toDelete !== null}
        title="Delete Event"
        message={toDelete ? `${toDelete.name} Will Be Deleted. This Cannot Be Undone.` : ''}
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
