import { useMemo, useState } from 'react'
import { Eye, Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Show, Stack } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon, SecondaryCard } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { TicketLockNotice } from '../../components/TicketLockNotice'
import { useDeleteTicket, useTicketList } from '../../hooks/useTickets'
import type { Ticket, TicketFormState } from '../../types/Ticket.types'
import { perOrderText, priceText, quantityText, toTicketQuery } from '../../utils/ticketUtils'
import { useEventCurrency } from '@modules/event-context'

export interface TicketsPanelProps {
  /** The event whose tickets are shown. */
  eventId: number
  /** The title of the page the panel sits on: the title of every toast and alert (rule F-11). */
  pageTitle: string
  /** True when the panel is drawn as a titled section of another panel (the Registration Setup page): the section title and id come from that panel and the card has no title of its own. */
  inPanel?: boolean
}

/**
 * The Tickets section of the Registration Setup page: the tickets of one event, paged, searched (start of the ticket type name) and sorted on the server (the column ids `name`,
 * `price` and `salesStart` are the sort keys the API whitelists). Add, Edit and Delete show only with Write, for an event that is not Completed and whose Registration Form module is
 * on; otherwise the row opens the read-only form (View).
 */
export function TicketsPanel({ eventId, pageTitle, inPanel }: TicketsPanelProps) {
  //#region Hooks
  const currency = useEventCurrency(eventId)
  const navigate = useNavigate()
  const access = useFeatureAccess('/tickets')
  const remove = useDeleteTicket()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [toDelete, setToDelete] = useState<Ticket | null>(null)
  const { data, isLoading, isFetching, error } = useTicketList(toTicketQuery(eventId, state))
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
  ], [eventId, canChange, navigate, currency])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <Show when={data}>
        <TicketLockNotice pageTitle={pageTitle} isCompleted={data?.isCompleted ?? false} isModuleEnabled={data?.isModuleEnabled ?? true} />
      </Show>
      <SecondaryCard
        id={inPanel ? undefined : 'sectionTickets'}
        title={inPanel ? undefined : 'Tickets'}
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
          exportFileName="tickets"
          emptyTitle="No Tickets Found"
          emptyDescription={canChange ? 'Try a different search, or add the first ticket.' : 'Try a different search.'}
          server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
        />
        <ConfirmDialog
          id="dlgDeleteTicket"
          open={toDelete !== null}
          title="Delete Ticket"
          message="Are you sure to delete this Ticket? Its discounts are deleted too. This cannot be undone."
          recordName={toDelete?.name}
          confirmLabel="Delete"
          tone="danger"
          loading={remove.isPending}
          onConfirm={confirmDelete}
          onCancel={() => { setToDelete(null) }}
        />
      </SecondaryCard>
    </Stack>
  )
  //#endregion
}
