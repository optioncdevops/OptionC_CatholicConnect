import { ArrowLeftRight } from 'lucide-react'
import { useMemo, useState } from 'react'
import { useSearchParams } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Icon } from '@app/components/ui'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { formatAmount } from '@app/utilities/format'
import { EventBand, EventMoreMenu } from '@modules/event-context'
import { useOrderList } from '../hooks/useOrders'
import type { Order } from '../types/Order.types'
import { eventIdFromQuery, statusLabel, statusTone, toOrderQuery } from '../utils/orderUtils'
import { ORDER_SORT_KEYS } from '../validators/Order.validator'
import { OrderEventPicker } from './partials/OrderEventPicker'

const PAGE_TITLE = 'Orders'

/**
 * Orders: the bookings of one event of the signed-in user's parish, read only. The event comes from the address (`/orders?eventId=12`); without it
 * the page shows the event picker (searched on the server). The list is paged, searched (start of the booking code or the buyer's e-mail) and
 * sorted on the server (the column ids `createdAt`, `buyer` and `amount` are the sort keys the API whitelists). The right is the one of the
 * Registration Form feature (decision P5-16), which the API checks again.
 */
export default function OrderListPage() {
  //#region Hooks
  const [params, setParams] = useSearchParams()
  //#endregion

  //#region States
  const eventId = eventIdFromQuery(params.get('eventId'))
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const { data, isLoading, isFetching, error } = useOrderList(toOrderQuery(eventId, state))
  //#endregion

  //#region Handlers
  const pickEvent = (id: number) => {
    setState(INITIAL_TABLE_STATE)
    setParams({ eventId: String(id) })
  }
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
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <Show when={eventId !== undefined}>
            <EventMoreMenu id="menuOrderMore" items={[{ key: 'chooseEvent', id: 'menuItemChooseAnotherEvent', label: 'Choose Another Event', icon: <Icon as={ArrowLeftRight} />, onSelect: () => { setParams({}) } }]} />
          </Show>
        }
      />
      <Show when={eventId === undefined}>
        <OrderEventPicker pageTitle={PAGE_TITLE} onPick={pickEvent} />
      </Show>
      <Show when={eventId !== undefined}>
        <Show when={error}>
          <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
        </Show>
        <Show when={data}>
          <EventBand id="txtOrderEventName" eventId={eventId} name={data?.eventName} />
        </Show>
        <DataTable
          id="tblOrders"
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
      </Show>
    </Stack>
  )
  //#endregion
}
