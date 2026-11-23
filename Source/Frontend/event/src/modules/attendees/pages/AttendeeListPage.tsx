import { useMemo, useRef, useState } from 'react'
import { ArrowLeftRight, Eye, FileUp, Pencil, Plus, Trash2 } from 'lucide-react'
import { useNavigate, useSearchParams } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Select } from '@app/components/form'
import { FilterBar, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon, type MenuItemDef } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { EventBand, EventMoreMenu, answerColumns } from '@modules/event-context'
import { AttendeeLockNotice } from '../components/AttendeeLockNotice'
import { useAttendeeDetail, useAttendeeExport, useAttendeeList, useDeleteAttendee } from '../hooks/useAttendees'
import type { AttendeeFormState, AttendeeRow } from '../types/Attendee.types'
import {
  ATTENDEE_PAID_OPTIONS,
  attendeeListName,
  attendeeName,
  canDeleteAttendee,
  checkedInText,
  eventIdFromQuery,
  pricingText,
  sourceText,
  toAttendeeQuery,
  toTicketOptions,
} from '../utils/attendeeUtils'
import { AttendeeEventPicker } from './partials/AttendeeEventPicker'

const PAGE_TITLE = 'Attendees'

/**
 * Attendees: the attendees of one event of the signed-in user's parish. The event comes from the address (`/attendees?eventId=12`); without it
 * the page shows the event picker (searched on the server). The list is paged, searched (start of the name, e-mail or code) and sorted on the
 * server (the column ids `name`, `ticket`, `email` and `checkedInAt` are the sort keys the API whitelists), filtered by ticket and by free or
 * paid. Add, Import, Edit and Delete show only with Write for an event that is not Completed; Delete only for a staff-added or imported
 * attendee that is not checked in; otherwise the row opens the read-only form (View).
 */
export default function AttendeeListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const [params, setParams] = useSearchParams()
  const access = useFeatureAccess('/attendees')
  const remove = useDeleteAttendee()
  const loadAllAttendees = useAttendeeExport()
  /** The answers of every page, filled by the CSV export of the whole list and read by the answer columns. */
  const exportAnswers = useRef(new Map<string, string>())
  //#endregion

  //#region States
  const eventId = eventIdFromQuery(params.get('eventId'))
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [ticketFilter, setTicketFilter] = useState<string | null>(null)
  const [paidFilter, setPaidFilter] = useState<string | null>(null)
  const [toDelete, setToDelete] = useState<AttendeeRow | null>(null)
  const { data, isLoading, isFetching, error } = useAttendeeList(toAttendeeQuery(eventId, state, ticketFilter, paidFilter))
  const tickets = useAttendeeDetail(eventId ?? 0, 0)
  //#endregion

  //#region Functions
  const canChange = access.canWrite && data !== undefined && !data.isCompleted
  const moreItems: MenuItemDef[] = [
    { key: 'chooseEvent', id: 'menuItemChooseAnotherEvent', label: 'Choose Another Event', icon: <Icon as={ArrowLeftRight} />, onSelect: () => { setParams({}) } },
    ...(canChange ? [{ key: 'import', id: 'menuItemImportAttendees', label: 'Import Attendees', icon: <Icon as={FileUp} />, onSelect: () => { importAttendees() } }] : []),
  ]
  //#endregion

  //#region Handlers
  const pickEvent = (id: number) => {
    setState(INITIAL_TABLE_STATE)
    setTicketFilter(null)
    setPaidFilter(null)
    setParams({ eventId: String(id) })
  }

  const chooseTicketFilter = (value: string | null) => {
    setTicketFilter(value)
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

  const choosePaidFilter = (value: string | null) => {
    setPaidFilter(value)
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

  const addAttendee = () => {
    const formState: AttendeeFormState = { eventId: eventId ?? 0 }
    void navigate('/add-attendee', { state: formState })
  }

  const importAttendees = () => {
    const formState: AttendeeFormState = { eventId: eventId ?? 0 }
    void navigate('/import-attendees', { state: formState })
  }

  const confirmDelete = () => {
    if (!toDelete || eventId === undefined) return
    const lastOnPage = data?.items.length === 1 && state.pageIndex > 0
    remove.mutate({ eventId, id: toDelete.id }, {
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
  const columns = useMemo<ColumnDef<AttendeeRow>[]>(() => [
    { id: 'name', header: 'Name', accessorFn: (row) => attendeeListName(row) },
    { id: 'email', header: 'Email', accessorFn: (row) => row.email ?? '-' },
    { id: 'ticket', header: 'Ticket', accessorKey: 'ticketName' },
    { id: 'pricing', header: 'Free Or Paid', accessorFn: (row) => pricingText(row), enableSorting: false },
    { id: 'attendeeCode', header: 'Attendee Code', accessorKey: 'attendeeCode', enableSorting: false },
    { id: 'source', header: 'Added By', accessorFn: (row) => sourceText(row), enableSorting: false },
    { id: 'checkedInAt', header: 'Checked In', accessorFn: (row) => checkedInText(row) },
    ...answerColumns<AttendeeRow>(data?.questions ?? [], data?.answers ?? [], exportAnswers.current),
    actionsColumn<AttendeeRow>((row) => {
      const formState: AttendeeFormState = { eventId: eventId ?? 0, id: row.id }
      if (!canChange) return [{ key: 'view', id: 'menuItemViewAttendee', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { void navigate('/edit-attendee', { state: formState }) } }]
      const items = [{ key: 'edit', id: 'menuItemEditAttendee', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { void navigate('/edit-attendee', { state: formState }) } }]
      return canDeleteAttendee(row)
        ? [...items, { key: 'delete', id: 'menuItemDeleteAttendee', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } }]
        : items
    }),
  ], [eventId, canChange, navigate, data?.questions, data?.answers])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <Show when={eventId !== undefined}>
            <EventMoreMenu id="menuAttendeeMore" items={moreItems} />
            <Show when={canChange}>
              <Button id="btnAddAttendee" startIcon={<Icon as={Plus} />} onClick={addAttendee}>Add Attendee</Button>
            </Show>
          </Show>
        }
      />
      <Show when={eventId === undefined}>
        <AttendeeEventPicker pageTitle={PAGE_TITLE} onPick={pickEvent} />
      </Show>
      <Show when={eventId !== undefined}>
        <Show when={error}>
          <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
        </Show>
        <Show when={data}>
          <EventBand id="txtAttendeeEventName" eventId={eventId} name={data?.eventName} />
          <AttendeeLockNotice pageTitle={PAGE_TITLE} isCompleted={data?.isCompleted ?? false} isReadOnly={!access.canWrite} />
        </Show>
        <Show when={tickets.error}>
          <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(tickets.error)}</Alert>
        </Show>
        <FilterBar>
          <Select
            id="filterAttendeeTicket"
            label="Filter By Ticket"
            placeholder="All tickets"
            value={ticketFilter}
            loading={tickets.isLoading}
            options={toTicketOptions(tickets.data?.tickets)}
            onChange={chooseTicketFilter}
          />
          <Select
            id="filterAttendeePricing"
            label="Filter By Free Or Paid"
            placeholder="Free and paid"
            value={paidFilter}
            options={[...ATTENDEE_PAID_OPTIONS]}
            onChange={choosePaidFilter}
          />
        </FilterBar>
        <DataTable
          id="tblAttendees"
          actionsPlacement="end"
          columns={columns}
          data={data?.items ?? []}
          getRowId={(row) => String(row.id)}
          loading={isLoading || isFetching}
          searchPlaceholder="Search By Name, Email Or Code"
          exportFileName="attendees"
          exportAll={{ load: () => loadAllAttendees(toAttendeeQuery(eventId, state, ticketFilter, paidFilter), exportAnswers.current), onError: (e) => { notify.failure(PAGE_TITLE, e) } }}
          emptyTitle="No Attendees Found"
          emptyDescription={canChange ? 'Try a different search or filter, or add the first attendee.' : 'Try a different search or filter.'}
          server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
        />
      </Show>
      <ConfirmDialog
        id="dlgDeleteAttendee"
        open={toDelete !== null}
        title="Delete Attendee"
        message={toDelete ? `${attendeeName(toDelete)} Will Be Deleted. This Cannot Be Undone.` : ''}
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
