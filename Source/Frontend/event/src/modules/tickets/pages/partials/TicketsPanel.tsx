import { useMemo, useState } from 'react'
import { Eye, Pencil, Plus, Trash2 } from 'lucide-react'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Show, Stack } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon, PrimaryCard } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useEventCurrency } from '@modules/event-context'
import { TicketLockNotice } from '../../components/TicketLockNotice'
import { useDeleteTicket, useRegistrationOpen, useTicketList } from '../../hooks/useTickets'
import type { Ticket, TicketFormState } from '../../types/Ticket.types'
import { perOrderText, priceText, quantityText, salesPeriodText, toTicketQuery } from '../../utils/ticketUtils'

export interface TicketsPanelProps {
  /** The event whose tickets are shown. */
  eventId: number
  /** The title of the page the panel sits on: the title of every toast and alert (rule F-11). */
  pageTitle: string
}

/**
 * The Tickets section of the Registration Setup page: the tickets of one event, paged, searched (start of the ticket type name) and sorted on the server (the column ids `name`,
 * `price` and `salesStart` are the sort keys the API whitelists). Add, Edit and Delete show only with Write, for an event that is not Completed and whose Registration Form module is
 * on; otherwise the row opens the read-only form (View).
 */
export function TicketsPanel({ eventId, pageTitle }: TicketsPanelProps) {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess('/tickets')
  const remove = useDeleteTicket()
  //#endregion

  //#region States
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
  const addTicket = () => {
    const formState: TicketFormState = { eventId }
    void navigate('/add-ticket', { state: formState })
  }

  const confirmDelete = () => {
    if (!toDelete) return
    const lastOnPage = data?.items.length === 1 && state.pageIndex > 0
    remove.mutate({ eventId, id: toDelete.id }, {
      onSuccess: (result) => {
        notify.result(pageTitle, result)
        setToDelete(null)
        if (lastOnPage) setState((current) => ({ ...current, pageIndex: current.pageIndex - 1 }))
      },
      onError: (e) => { notify.failure(pageTitle, e); setToDelete(null) },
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
      const formState: TicketFormState = { eventId, id: row.id }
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
    <Stack gap={4}>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <Show when={data}>
        <TicketLockNotice pageTitle={pageTitle} isCompleted={data?.isCompleted ?? false} isModuleEnabled={data?.isModuleEnabled ?? true} isRegistrationOpen={registrationOpen.data} onOpenRegistration={() => { void navigate(`/registration-form?eventId=${String(eventId)}&section=settings`) }} />
      </Show>
      <PrimaryCard
        id="sectionTickets"
        title="Tickets"
        actions={
          <Show when={canChange}>
            <Button id="btnAddTicket" startIcon={<Icon as={Plus} />} onClick={addTicket}>Add Ticket</Button>
          </Show>
        }
        flush
      >
        <DataTable
          id="tblTickets"
          embedded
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
      </PrimaryCard>
    </Stack>
  )
  //#endregion
}
