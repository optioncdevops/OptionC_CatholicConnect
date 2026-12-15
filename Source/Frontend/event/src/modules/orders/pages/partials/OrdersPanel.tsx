import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { Ban } from '@app/components/icons/fontAwesome'
import { notify } from '@app/components/feedback'
import { Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, ConfirmDialog, Icon, SecondaryCard } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { formatAmount } from '@app/utilities/format'
import { useCancelOrder, useOrderList } from '../../hooks/useOrders'
import type { Order } from '../../types/Order.types'
import { statusLabel, statusTone, toOrderQuery } from '../../utils/orderUtils'
import { ORDER_SORT_KEYS, ORDER_STATUS } from '../../validators/Order.validator'
import { FormPanelSection } from '@app/components/form'

export interface OrdersPanelProps {
  /** The event whose orders are shown. */
  eventId: number
  /** The title of the page the panel sits on: the title of every alert (rule F-11). */
  pageTitle: string
}

/**
 * The Orders section of the Registrations page: the bookings of one event. A role with Read/Write on the Registration Form feature can cancel a Pending Payment or Confirmed booking after a confirmation (defect D77). The list is paged, searched (start of the booking code or the buyer's e-mail) and sorted on the
 * server (the column ids `createdAt`, `buyer` and `amount` are the sort keys the API whitelists). The right is the one of the Registration Form feature (decision P5-16), which the API
 * checks again.
 */
export function OrdersPanel({ eventId, pageTitle }: OrdersPanelProps) {
  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [toCancel, setToCancel] = useState<Order | null>(null)
  const { data, isLoading, isFetching, error } = useOrderList(toOrderQuery(eventId, state))
  //#endregion

  //#region Hooks
  const access = useFeatureAccess('/orders')
  const cancel = useCancelOrder()
  //#endregion

  //#region Handlers
  const confirmCancel = () => {
    if (!toCancel) return
    cancel.mutate(toCancel.id, {
      onSuccess: (result) => { notify.result(pageTitle, result); setToCancel(null) },
      onError: (e) => { notify.failure(pageTitle, e); setToCancel(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<Order>[]>(() => [
    actionsColumn<Order>((row) => (access.canWrite && row.status !== ORDER_STATUS.cancelled
      ? [{ key: 'cancel', id: 'menuItemCancelOrder', label: 'Cancel Booking', icon: <Icon as={Ban} />, tone: 'danger' as const, onSelect: () => { setToCancel(row) } }]
      : []), (row) => row.bookingCode),
    { id: 'bookingCode', header: 'Booking Code', accessorKey: 'bookingCode', enableSorting: false },
    { id: ORDER_SORT_KEYS.buyer, header: 'Participant', accessorFn: (row) => `${row.buyerName} (${row.buyerEmail})` },
    { id: 'tickets', header: 'Tickets', accessorFn: (row) => `${row.tickets} (${String(row.ticketCount)})`, enableSorting: false },
    { id: ORDER_SORT_KEYS.amount, header: 'Total Amount', accessorFn: (row) => formatAmount(row.totalAmount), meta: { align: 'right' } },
    { id: 'discountCodes', header: 'Discount Codes', accessorFn: (row) => row.discountCodes ?? '', enableSorting: false },
    {
      id: 'status',
      header: 'Status',
      accessorFn: (row) => statusLabel(row.status),
      enableSorting: false,
      cell: ({ row }) => <Badge tone={statusTone(row.original.status)}>{statusLabel(row.original.status)}</Badge>,
    },
    { id: ORDER_SORT_KEYS.createdAt, header: 'Booked On', accessorFn: (row) => formatUtcDateTime(row.bookedAt) },
  ], [access.canWrite])
  //#endregion

  //#region Render
  return (
    <FormPanelSection id="sectionOrders" title="Orders">
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <SecondaryCard flush>
        <DataTable
          id="tblOrders"
          embedded
          columns={columns}
          data={data?.items ?? []}
          getRowId={(row) => String(row.id)}
          loading={isLoading || isFetching}
          exportFileName="orders"
          emptyTitle="No Orders Found"
          emptyDescription={state.search === '' ? 'No bookings yet for this event.' : 'Try a different search.'}
          server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
        />
      </SecondaryCard>
      <ConfirmDialog
        id="dlgCancelOrder"
        open={toCancel !== null}
        title="Cancel Booking"
        message={
          <Stack gap={2}>
            <Text>The booking is cancelled: its tickets are free again and it no longer counts in the registrations or the revenue.</Text>
            <Text>The attendees and payments stay on record. No money is paid back by this action: refund the buyer outside the app if a payment was made.</Text>
            <Text>This cannot be undone.</Text>
          </Stack>
        }
        recordName={toCancel?.bookingCode}
        confirmLabel="Cancel Booking"
        cancelLabel="Keep Booking"
        tone="danger"
        loading={cancel.isPending}
        onConfirm={confirmCancel}
        onCancel={() => { setToCancel(null) }}
      />
    </FormPanelSection>
  )
  //#endregion
}
