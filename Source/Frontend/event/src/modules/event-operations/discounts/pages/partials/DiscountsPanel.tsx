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
import { DiscountLockNotice } from '../../components/DiscountLockNotice'
import { useDeleteDiscount, useDiscountList, useDiscountTickets } from '../../hooks/useDiscounts'
import type { Discount, DiscountFormState } from '../../types/Discount.types'
import { offerLabel, ticketNumberText, toDiscountQuery, validityText, valueText } from '../../utils/discountUtils'

export interface DiscountsPanelProps {
  /** The event whose discounts are shown. */
  eventId: number
  /** The title of the page the panel sits on: the title of every toast and alert (rule F-11). */
  pageTitle: string
  /** True when the panel is drawn as a titled section of another panel (the Registration Setup page): the section title and id come from that panel and the card has no title of its own. */
  inPanel?: boolean
}

/**
 * The Discounts section of the Registration Setup page: the discount codes of one event, paged, searched (start of the code) and sorted by code on the server. Add, Edit and Delete
 * show only with Write, for an event that is not Completed and whose Discounts module is on; otherwise the row opens the read-only form (View). The Price Preview card under the list
 * asks the API what an order costs with the discounts of today.
 */
export function DiscountsPanel({ eventId, pageTitle, inPanel }: DiscountsPanelProps) {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess('/discounts')
  const remove = useDeleteDiscount()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [toDelete, setToDelete] = useState<Discount | null>(null)
  const { data, isLoading, isFetching, error } = useDiscountList(toDiscountQuery(eventId, state))
  const tickets = useDiscountTickets(eventId)
  //#endregion

  //#region Functions
  const canChange = access.canWrite && data !== undefined && !data.isCompleted && data.isModuleEnabled
  // A discount belongs to a paid ticket: while the event has none, Add Discount has nothing to offer.
  const hasPaidTicket = (tickets.data ?? []).some((ticket) => ticket.isPaid)
  const noPaidTicket = tickets.data !== undefined && !hasPaidTicket
  //#endregion

  //#region Handlers
  const addDiscount = () => {
    const formState: DiscountFormState = { eventId }
    void navigate('/add-discount', { state: formState })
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
  const columns = useMemo<ColumnDef<Discount>[]>(() => [
    { id: 'code', header: 'Code', accessorKey: 'code' },
    { id: 'offerType', header: 'Discount Type', accessorFn: (row) => offerLabel(row), enableSorting: false },
    { id: 'ticketName', header: 'Ticket', accessorKey: 'ticketName', enableSorting: false },
    { id: 'value', header: 'Discount Value', accessorFn: (row) => valueText(row), enableSorting: false },
    { id: 'ticketNumbers', header: 'Ticket Numbers', accessorFn: (row) => ticketNumberText(row), enableSorting: false },
    { id: 'validity', header: 'Valid', accessorFn: (row) => validityText(row), enableSorting: false },
    actionsColumn<Discount>((row) => {
      const formState: DiscountFormState = { eventId, id: row.id }
      return canChange
        ? [
            { key: 'edit', id: 'menuItemEditDiscount', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { void navigate('/edit-discount', { state: formState }) } },
            { key: 'delete', id: 'menuItemDeleteDiscount', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } },
          ]
        : [{ key: 'view', id: 'menuItemViewDiscount', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { void navigate('/edit-discount', { state: formState }) } }]
    }),
  ], [eventId, canChange, navigate])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <Show when={data}>
        <Show when={noPaidTicket}>
          <Alert id="txtDiscountNoPaidTicket" tone="info">Discounts apply to paid tickets only. Add a paid ticket to this event to create a discount.</Alert>
        </Show>
        <DiscountLockNotice pageTitle={pageTitle} isCompleted={data?.isCompleted ?? false} isModuleEnabled={data?.isModuleEnabled ?? true} />
      </Show>
      <SecondaryCard
        id={inPanel ? undefined : 'sectionDiscounts'}
        title={inPanel ? undefined : 'Discounts'}
        actions={
          <Show when={canChange}>
            <Button id="btnAddDiscount" startIcon={<Icon as={Plus} />} disabled={noPaidTicket} onClick={addDiscount}>Add Discount</Button>
          </Show>
        }
        flush
      >
        <DataTable
          id="tblDiscounts"
          embedded
          columns={columns}
          data={data?.items ?? []}
          getRowId={(row) => String(row.id)}
          loading={isLoading || isFetching}
          exportFileName="discounts"
          emptyTitle="No Discounts Found"
          emptyDescription={canChange ? 'Try a different search, or add the first discount.' : 'Try a different search.'}
          server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
        />
        <ConfirmDialog
          id="dlgDeleteDiscount"
          open={toDelete !== null}
          title="Delete Discount"
          message="Are you sure to delete this Discount? This cannot be undone."
          recordName={toDelete?.code}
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
