import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { Show, Stack } from '@app/components/layout'
import { Alert, Badge, PrimaryCard } from '@app/components/ui'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { formatAmount } from '@app/utilities/format'
import { useOrderList } from '../../hooks/useOrders'
import type { Order } from '../../types/Order.types'
import { statusLabel, statusTone, toOrderQuery } from '../../utils/orderUtils'
import { ORDER_SORT_KEYS } from '../../validators/Order.validator'

export interface OrdersPanelProps {
  /** The event whose orders are shown. */
  eventId: number
  /** The title of the page the panel sits on: the title of every alert (rule F-11). */
  pageTitle: string
}

/**
 * The Orders section of the Registrations page: the bookings of one event, read only. The list is paged, searched (start of the booking code or the buyer's e-mail) and sorted on the
 * server (the column ids `createdAt`, `buyer` and `amount` are the sort keys the API whitelists). The right is the one of the Registration Form feature (decision P5-16), which the API
 * checks again.
 */
export function OrdersPanel({ eventId, pageTitle }: OrdersPanelProps) {
  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const { data, isLoading, isFetching, error } = useOrderList(toOrderQuery(eventId, state))
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<Order>[]>(() => [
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
  ], [])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <PrimaryCard id="sectionOrders" title="Orders" flush>
        <DataTable
          id="tblOrders"
          embedded
          columns={columns}
          data={data?.items ?? []}
          getRowId={(row) => String(row.id)}
          loading={isLoading || isFetching}
          searchPlaceholder="Search By Booking Code Or E-Mail"
          exportFileName="orders"
          emptyTitle="No Orders Found"
          emptyDescription={state.search === '' ? 'No bookings yet for this event.' : 'Try a different search.'}
          server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
        />
      </PrimaryCard>
    </Stack>
  )
  //#endregion
}
