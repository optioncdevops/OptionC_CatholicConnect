import { FigureBand } from '@app/components/portal'
import { useMemo, useState } from 'react'
import { Eye, FileSpreadsheet, Filter, Layers, CircleCheck, TriangleAlert } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { DateRangeField, Select } from '@app/components/formControls'
import { FilterAction, FilterBar, Row, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, Icon } from '@app/components/ui'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { saveFile } from '@app/utilities/fileDownload'
import { useOrderSummary, useOrders, useOrdersExport } from '../../hooks/useStoreOrders'
import type { StoreOrderRow } from '../../types/StoreOrders.types'
import { STORE_FULFILMENT_LABEL, deliveryPlaceText } from '../../utils/storeDeliveryUtils'
import { STORE_ORDERS_EXPORT_FILE, STORE_ORDER_STATUS_VIEW, STORE_STAFF_ORDER_STATUS_OPTIONS, emptyStoreOrderFilters, heldUntilText, toOrderQuery } from '../../utils/storeOrdersUtils'
import { orderPaymentLabel } from '../../utils/storePaymentUtils'
import { STORE_FULFILMENT } from '../../validators/StoreOrders.validator'
import { moneyText } from '../../utils/storeSalesUtils'
import { DeliveryDetailModal } from './DeliveryDetailModal'
import { OrderDetailModal } from './OrderDetailModal'

export interface OrderQueueTabProps {
  pageTitle: string
  /** True with Read/Write on the Store Orders feature (123). */
  canWrite: boolean
  /** True with Read on the Store Delivery feature (125): a delivery order opens in the delivery dialog. */
  canOpenDelivery?: boolean
  /** True with Write on the Store Delivery feature (125). */
  canWriteDelivery?: boolean
}

/**
 * The Order Queue (feature 123): the cards by status, the orders of the parish newest first (search by order number or the first letters of the member's name; filters Status, a day range and
 * Expiring Soon), bound on the server, with Export To Excel and the order dialog, where the office confirms, packs, hands over, extends or cancels the order.
 */
export function OrderQueueTab({ pageTitle, canWrite, canOpenDelivery = false, canWriteDelivery = false }: OrderQueueTabProps) {
  //#region Hooks
  const exportOrders = useOrdersExport()
  const summary = useOrderSummary()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [filters, setFilters] = useState(emptyStoreOrderFilters)
  const [orderId, setOrderId] = useState<number>()
  const [deliveryOrderId, setDeliveryOrderId] = useState<number>()
  const query = toOrderQuery(filters, state)
  const { data, isLoading, isFetching, error } = useOrders(query)
  const hasFilter = filters.orderStatus !== '' || filters.dateFrom !== '' || filters.dateTo !== ''
  const cards = summary.data
  //#endregion

  //#region Handlers
  const changeFilters = (patch: Partial<typeof filters>) => {
    setFilters((current) => ({ ...current, ...patch }))
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

  const download = () => {
    exportOrders.mutate(query, { onSuccess: (file) => { saveFile(file, STORE_ORDERS_EXPORT_FILE) }, onError: (e) => { notify.failure(pageTitle, e) } })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<StoreOrderRow>[]>(() => [
    { id: 'number', header: 'Order Number', accessorKey: 'orderNumber' },
    { id: 'date', header: 'Placed On', accessorFn: (row) => formatUtcDateTime(row.createdAt) },
    { id: 'member', header: 'Member', accessorKey: 'memberName', enableSorting: false },
    { id: 'items', header: 'Items', accessorKey: 'unitCount', enableSorting: false },
    { id: 'fulfilment', header: 'Fulfilment', enableSorting: false, accessorFn: (row) => (row.city ? `${STORE_FULFILMENT_LABEL[row.fulfilmentType] ?? '-'} - ${deliveryPlaceText(row.city, row.zip)}` : (STORE_FULFILMENT_LABEL[row.fulfilmentType] ?? '-')) },
    { id: 'total', header: 'Total', accessorFn: (row) => moneyText(row.total, row.currency) },
    { id: 'status', header: 'Status', enableSorting: false, accessorFn: (row) => row.status, cell: ({ row }) => <Badge tone={STORE_ORDER_STATUS_VIEW[row.original.status]?.tone ?? 'neutral'}>{STORE_ORDER_STATUS_VIEW[row.original.status]?.label ?? '-'}</Badge> },
    { id: 'payment', header: 'Payment', enableSorting: false, accessorFn: (row) => orderPaymentLabel(row.paymentMode, row.paymentStatus) },
    { id: 'expires', header: 'Held Until', accessorFn: (row) => heldUntilText(row.status, row.expiresAt) },
    actionsColumn<StoreOrderRow>((row) => [{ key: 'view', id: 'menuItemViewOrder', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { if (canOpenDelivery && row.fulfilmentType === STORE_FULFILMENT.delivery) setDeliveryOrderId(row.orderId); else setOrderId(row.orderId) } }], (row) => row.orderNumber),
  ], [canOpenDelivery])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={error ?? summary.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error ?? summary.error)}</Alert>
      </Show>
      <FigureBand
        id="secOrderQueueTabFigures"
        items={[
          { id: 'crdOrderQueueNew', label: 'New', value: String((cards?.newCount ?? 0) + (cards?.confirmedCount ?? 0)), icon: <Icon as={Layers} />, tone: 'info', zero: (cards?.newCount ?? 0) + (cards?.confirmedCount ?? 0) === 0 },
          { id: 'crdOrderQueueReadyForPickup', label: 'Ready For Pickup', value: String(cards?.readyCount ?? 0), icon: <Icon as={CircleCheck} />, tone: 'warning', zero: (cards?.readyCount ?? 0) === 0 },
          { id: 'crdOrderQueueCompleted', label: 'Completed', value: String(cards?.completedCount ?? 0), icon: <Icon as={CircleCheck} />, tone: 'primary', zero: (cards?.completedCount ?? 0) === 0 },
          { id: 'crdOrderQueueExpiringWithinADay', label: 'Expiring Within A Day', value: String(cards?.expiringSoonCount ?? 0), icon: <Icon as={TriangleAlert} />, tone: 'danger', zero: (cards?.expiringSoonCount ?? 0) === 0 },
        ]}
      />
      <FilterBar tight>
        <DateRangeField id="filterOrderDate" value={{ from: filters.dateFrom, to: filters.dateTo }} onChange={(range) => { changeFilters({ dateFrom: range.from, dateTo: range.to }) }} />
        <Select id="filterOrderStatus" label="Status" placeholder="All" value={filters.orderStatus} onChange={(value) => { changeFilters({ orderStatus: value ?? '' }) }} options={STORE_STAFF_ORDER_STATUS_OPTIONS} />
        <FilterAction>
          <Button id="btnClearOrderFilters" variant="outline" startIcon={<Icon as={Filter} />} disabled={!hasFilter} onClick={() => { setFilters(emptyStoreOrderFilters()); setState((current) => ({ ...current, pageIndex: 0 })) }}>Clear Filters</Button>
        </FilterAction>
      </FilterBar>
      <DataTable
        id="tblOrders"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.orderId)}
        loading={isLoading || isFetching}
        emptyTitle="No Orders Found"
        emptyDescription="Try a different search or filter. Orders members place in the shop and the sales you record appear here."
        hidePrint
        toolbarActions={(
          <Row gap={2} wrap>
            <Button id="btnExportOrders" size="sm" variant="outline" startIcon={<Icon as={FileSpreadsheet} />} disabled={!data || data.totalCount === 0} loading={exportOrders.isPending} onClick={download}>Export To Excel</Button>
          </Row>
        )}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <DeliveryDetailModal orderId={deliveryOrderId} pageTitle={pageTitle} canWrite={canWriteDelivery} onClose={() => { setDeliveryOrderId(undefined) }} />
      <OrderDetailModal orderId={orderId} pageTitle={pageTitle} canWrite={canWrite} onClose={() => { setOrderId(undefined) }} />
    </Stack>
  )
  //#endregion
}
