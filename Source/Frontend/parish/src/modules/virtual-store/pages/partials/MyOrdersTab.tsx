import { useMemo, useState } from 'react'
import { CreditCard, Eye, Filter } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { FilterAction, FilterBar, Show, Stack } from '@app/components/layout'
import { Select } from '@app/components/formControls'
import { Alert, Badge, Button, Icon } from '@app/components/ui'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { notify } from '@app/components/feedback'
import { useMyOrders, useShopOptions } from '../../hooks/useStoreOrders'
import type { StoreMyOrderRow } from '../../types/StoreOrders.types'
import { STORE_FULFILMENT_LABEL } from '../../utils/storeDeliveryUtils'
import { STORE_ORDER_STATUS_OPTIONS, STORE_ORDER_STATUS_VIEW, heldUntilText, isAwaitingPayment, toMyOrderQuery } from '../../utils/storeOrdersUtils'
import { orderPaymentLabel } from '../../utils/storePaymentUtils'
import { moneyText } from '../../utils/storeSalesUtils'
import { MyOrderModal } from './MyOrderModal'
import { StorePayModal } from './StorePayModal'

export interface MyOrdersTabProps {
  pageTitle: string
}

/** My Orders: the orders of the signed-in member, newest first (search by order number, filter by status), bound on the server, with the order on screen and Cancel Order until it is packed. */
export function MyOrdersTab({ pageTitle }: MyOrdersTabProps) {
  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [orderStatus, setOrderStatus] = useState('')
  const [orderId, setOrderId] = useState<number>()
  const { data, isLoading, isFetching, error } = useMyOrders(toMyOrderQuery(orderStatus, state))
  const shopOptions = useShopOptions()
  const orderingEnabled = shopOptions.data === undefined || (shopOptions.data.orderingEnabled && shopOptions.data.onlinePaymentAvailable)
  const [payOrder, setPayOrder] = useState<{ orderId: number; totalText: string }>()
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<StoreMyOrderRow>[]>(() => [
    { id: 'number', header: 'Order Number', accessorKey: 'orderNumber' },
    { id: 'date', header: 'Placed On', accessorFn: (row) => formatUtcDateTime(row.createdAt) },
    { id: 'items', header: 'Items', accessorKey: 'unitCount', enableSorting: false },
    { id: 'fulfilment', header: 'Fulfilment', accessorFn: (row) => STORE_FULFILMENT_LABEL[row.fulfilmentType] ?? '-', enableSorting: false },
    { id: 'total', header: 'Total', accessorFn: (row) => moneyText(row.total, row.currency) },
    { id: 'status', header: 'Status', enableSorting: false, accessorFn: (row) => row.status, cell: ({ row }) => <Badge tone={STORE_ORDER_STATUS_VIEW[row.original.status]?.tone ?? 'neutral'}>{STORE_ORDER_STATUS_VIEW[row.original.status]?.label ?? '-'}</Badge> },
    { id: 'payment', header: 'Payment', accessorFn: (row) => orderPaymentLabel(row.paymentMode, row.paymentStatus), enableSorting: false },
    { id: 'expires', header: 'Held Until', accessorFn: (row) => heldUntilText(row.status, row.expiresAt), enableSorting: false },
    actionsColumn<StoreMyOrderRow>((row) => [
      { key: 'view', id: 'menuItemViewMyOrder', label: 'View Order', icon: <Icon as={Eye} />, onSelect: () => { setOrderId(row.orderId) } },
      ...(isAwaitingPayment(row.status) ? [{ key: 'pay', id: 'menuItemPayMyOrder', label: 'Pay Now', icon: <Icon as={CreditCard} />, onSelect: () => { setPayOrder({ orderId: row.orderId, totalText: moneyText(row.total, row.currency) }) } }] : []),
    ], (row) => row.orderNumber),
  ], [])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <FilterBar>
        <Select id="filterMyOrderStatus" label="Status" placeholder="All" value={orderStatus} onChange={(value) => { setOrderStatus(value ?? ''); setState((current) => ({ ...current, pageIndex: 0 })) }} options={STORE_ORDER_STATUS_OPTIONS} />
        <FilterAction>
          <Button id="btnClearMyOrderFilters" variant="outline" startIcon={<Icon as={Filter} />} disabled={orderStatus === ''} onClick={() => { setOrderStatus(''); setState((current) => ({ ...current, pageIndex: 0 })) }}>Clear Filters</Button>
        </FilterAction>
      </FilterBar>
      <DataTable
        id="tblMyOrders"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.orderId)}
        loading={isLoading || isFetching}
        emptyTitle="No Orders Found"
        emptyDescription={orderingEnabled ? 'Orders you place from the Shop tab appear here.' : 'Online ordering is not available yet. To buy an item, please visit the parish store.'}
        hidePrint
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <MyOrderModal orderId={orderId} pageTitle={pageTitle} onClose={() => { setOrderId(undefined) }} />
      <StorePayModal open={payOrder !== undefined} orderId={payOrder?.orderId ?? 0} totalText={payOrder?.totalText} pageTitle={pageTitle} onClose={() => { setPayOrder(undefined) }} onPaid={(result) => { setPayOrder(undefined); notify.result(pageTitle, result) }} />
    </Stack>
  )
  //#endregion
}
