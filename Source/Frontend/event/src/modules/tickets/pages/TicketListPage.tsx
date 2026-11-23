import { useMemo, useState } from 'react'
import { ArrowLeftRight, Eye, Pencil, Plus, Trash2 } from 'lucide-react'
import { useNavigate, useSearchParams } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { EventBand, useEventCurrency, EventMoreMenu } from '@modules/event-context'
import { TicketLockNotice } from '../components/TicketLockNotice'
import { useDeleteTicket, useRegistrationOpen, useTicketList } from '../hooks/useTickets'
import type { Ticket, TicketFormState } from '../types/Ticket.types'
import { eventIdFromQuery, perOrderText, priceText, quantityText, salesPeriodText, toTicketQuery } from '../utils/ticketUtils'
import { TicketEventPicker } from './partials/TicketEventPicker'

const PAGE_TITLE = 'Tickets'

/**
 * Tickets: the tickets of one event of the signed-in user's parish. The event comes from the address (`/tickets?eventId=12`); without it the page
 * shows the event picker (searched on the server). The list is paged, searched (start of the ticket type name) and sorted on the server (the
 * column ids `name`, `price` and `salesStart` are the sort keys the API whitelists). Add, Edit and Delete show only with Write, for an event that
 * is not Completed and whose Registration Form module is on; otherwise the row opens the read-only form (View).
 */
export default function TicketListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const [params, setParams] = useSearchParams()
  const access = useFeatureAccess('/tickets')
  const remove = useDeleteTicket()
  //#endregion

  //#region States
  const eventId = eventIdFromQuery(params.get('eventId'))
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [toDelete, setToDelete] = useState<Ticket | null>(null)
  const { data, isLoading, isFetching, error } = useTicketList(toTicketQuery(eventId, state))
  const currency = useEventCurrency(eventId)
  const registrationOpen = useRegistrationOpen(eventId)
  //#endregion

  //#region Functions
  const canChange = access.canWrite && data !== undefined && !data.isCompleted && data.isModuleEnabled
  //#endregion

  //#region Handlers
  const pickEvent = (id: number) => {
    setState(INITIAL_TABLE_STATE)
    setParams({ eventId: String(id) })
  }

  const addTicket = () => {
    const formState: TicketFormState = { eventId: eventId ?? 0 }
    void navigate('/add-ticket', { state: formState })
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
  const columns = useMemo<ColumnDef<Ticket>[]>(() => [
    { id: 'name', header: 'Ticket Type', accessorKey: 'name' },
    { id: 'quantity', header: 'Quantity', accessorFn: (row) => quantityText(row), enableSorting: false },
    { id: 'sold', header: 'Tickets Sold', accessorFn: (row) => row.soldCount, enableSorting: false, meta: { align: 'right' } },
    { id: 'price', header: 'Price', accessorFn: (row) => priceText(row, currency) },
    { id: 'salesStart', header: 'Sales Period', accessorFn: (row) => salesPeriodText(row) },
    { id: 'perOrder', header: 'Per Order', accessorFn: (row) => perOrderText(row), enableSorting: false },
    { id: 'barcode', header: 'Ticket Code', accessorKey: 'barcode', enableSorting: false },
    actionsColumn<Ticket>((row) => {
      const formState: TicketFormState = { eventId: eventId ?? 0, id: row.id }
      return canChange
        ? [
            { key: 'edit', id: 'menuItemEditTicket', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { void navigate('/edit-ticket', { state: formState }) } },
            { key: 'delete', id: 'menuItemDeleteTicket', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } },
          ]
        : [{ key: 'view', id: 'menuItemViewTicket', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { void navigate('/edit-ticket', { state: formState }) } }]
    }),
  ], [eventId, canChange, currency, navigate])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <Show when={eventId !== undefined}>
            <EventMoreMenu id="menuTicketMore" items={[{ key: 'chooseEvent', id: 'menuItemChooseAnotherEvent', label: 'Choose Another Event', icon: <Icon as={ArrowLeftRight} />, onSelect: () => { setParams({}) } }]} />
            <Show when={canChange}>
              <Button id="btnAddTicket" startIcon={<Icon as={Plus} />} onClick={addTicket}>Add Ticket</Button>
            </Show>
          </Show>
        }
      />
      <Show when={eventId === undefined}>
        <TicketEventPicker pageTitle={PAGE_TITLE} onPick={pickEvent} />
      </Show>
      <Show when={eventId !== undefined}>
        <Show when={error}>
          <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
        </Show>
        <Show when={data}>
          <EventBand id="txtTicketEventName" eventId={eventId} name={data?.eventName} />
          <TicketLockNotice pageTitle={PAGE_TITLE} isCompleted={data?.isCompleted ?? false} isModuleEnabled={data?.isModuleEnabled ?? true} isRegistrationOpen={registrationOpen.data} onOpenRegistration={() => { void navigate(`/registration-form?eventId=${String(eventId)}&section=settings`) }} />
        </Show>
        <DataTable
          id="tblTickets"
          columns={columns}
          data={data?.items ?? []}
          getRowId={(row) => String(row.id)}
          loading={isLoading || isFetching}
          searchPlaceholder="Search By Ticket Type"
          exportFileName="tickets"
          emptyTitle="No Tickets Found"
          emptyDescription={canChange ? 'Try a different search, or add the first ticket.' : 'Try a different search.'}
          server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
        />
      </Show>
      <ConfirmDialog
        id="dlgDeleteTicket"
        open={toDelete !== null}
        title="Delete Ticket"
        message={toDelete ? `${toDelete.name} Will Be Deleted With Its Discounts. This Cannot Be Undone.` : ''}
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
