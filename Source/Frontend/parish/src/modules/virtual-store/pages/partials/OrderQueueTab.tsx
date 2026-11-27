import { useMemo, useState } from 'react'
import { Eye, FileSpreadsheet, Filter } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { CommonSwitch, InputField, Select } from '@app/components/formControls'
import { FilterAction, FilterBar, Grid, Row, Show, Stack, StatCard } from '@app/components/layout'
import { Alert, Badge, Button, Icon } from '@app/components/ui'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { saveFile } from '@app/utilities/fileDownload'
import { useOrderSummary, useOrders, useOrdersExport } from '../../hooks/useStoreOrders'
import type { StoreOrderRow } from '../../types/StoreOrders.types'
import { STORE_FULFILMENT_LABEL, deliveryPlaceText } from '../../utils/storeDeliveryUtils'
import { STORE_ORDERS_EXPORT_FILE, STORE_ORDER_STATUS_OPTIONS, STORE_ORDER_STATUS_VIEW, emptyStoreOrderFilters, heldUntilText, toOrderQuery } from '../../utils/storeOrdersUtils'
import { orderPaymentLabel } from '../../utils/storePaymentUtils'
import { moneyText } from '../../utils/storeSalesUtils'
import { OrderDetailModal } from './OrderDetailModal'

export interface OrderQueueTabProps {
  pageTitle: string
  /** True with Read/Write on the Store Orders feature (123). */
  canWrite: boolean
}

/**
 * The Order Queue (feature 123): the cards by status, the orders of the parish newest first (search by order number or the first letters of the member's name; filters Status, a day range and
 * Expiring Soon), bound on the server, with Export To Excel and the order dialog, where the office confirms, packs, hands over, extends or cancels the order.
 */
export function OrderQueueTab({ pageTitle, canWrite }: OrderQueueTabProps) {
  //#region Hooks
  const exportOrders = useOrdersExport()
  const summary = useOrderSummary()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [filters, setFilters] = useState(emptyStoreOrderFilters)
  const [orderId, setOrderId] = useState<number>()
  const query = toOrderQuery(filters, state)
  const { data, isLoading, isFetching, error } = useOrders(query)
  const hasFilter = filters.orderStatus !== '' || filters.dateFrom !== '' || filters.dateTo !== '' || filters.expiring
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
    actionsColumn<StoreOrderRow>((row) => [{ key: 'view', id: 'menuItemViewOrder', label: 'View Order', icon: <Icon as={Eye} />, onSelect: () => { setOrderId(row.orderId) } }], (row) => row.orderNumber),
  ], [])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={error ?? summary.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error ?? summary.error)}</Alert>
      </Show>
      <Grid cols={3} gap={4}>
        <StatCard label="New" value={String(cards?.newCount ?? 0)} tone="info" muted={(cards?.newCount ?? 0) === 0} />
        <StatCard label="Confirmed" value={String(cards?.confirmedCount ?? 0)} tone="primary" muted={(cards?.confirmedCount ?? 0) === 0} />
        <StatCard label="Packed" value={String(cards?.packedCount ?? 0)} tone="primary" muted={(cards?.packedCount ?? 0) === 0} />
        <StatCard label="Ready For Pickup" value={String(cards?.readyCount ?? 0)} tone="warning" muted={(cards?.readyCount ?? 0) === 0} />
        <StatCard label="Completed" value={String(cards?.completedCount ?? 0)} tone="primary" muted={(cards?.completedCount ?? 0) === 0} />
        <StatCard label="Expiring Within A Day" value={String(cards?.expiringSoonCount ?? 0)} tone="danger" muted={(cards?.expiringSoonCount ?? 0) === 0} />
      </Grid>
      <FilterBar>
        <Select id="filterOrderStatus" label="Status" placeholder="All" value={filters.orderStatus} onChange={(value) => { changeFilters({ orderStatus: value ?? '' }) }} options={STORE_ORDER_STATUS_OPTIONS} />
        <InputField id="dtpOrderFrom" label="From" type="date" placeholder="Select start date" value={filters.dateFrom} onChange={(e) => { changeFilters({ dateFrom: e.target.value }) }} />
        <InputField id="dtpOrderTo" label="To" type="date" placeholder="Select end date" value={filters.dateTo} onChange={(e) => { changeFilters({ dateTo: e.target.value }) }} />
        <FilterAction>
          <Row gap={3} wrap>
            <CommonSwitch name="chkOrderExpiring" label="Expiring Soon" checked={filters.expiring} onCheckedChange={(checked) => { changeFilters({ expiring: checked }) }} />
            <Button id="btnClearOrderFilters" variant="outline" startIcon={<Icon as={Filter} />} disabled={!hasFilter} onClick={() => { setFilters(emptyStoreOrderFilters()); setState((current) => ({ ...current, pageIndex: 0 })) }}>Clear Filters</Button>
          </Row>
        </FilterAction>
      </FilterBar>
      <DataTable
        id="tblOrders"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.orderId)}
        loading={isLoading || isFetching}
        emptyTitle="No Orders Found"
        emptyDescription="Try a different search or filter. Orders members place from the Shop tab appear here."
        hidePrint
        toolbarActions={(
          <Row gap={2} wrap>
            <Button id="btnExportOrders" size="sm" variant="outline" startIcon={<Icon as={FileSpreadsheet} />} disabled={!data || data.totalCount === 0} loading={exportOrders.isPending} onClick={download}>Export To Excel</Button>
          </Row>
        )}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <OrderDetailModal orderId={orderId} pageTitle={pageTitle} canWrite={canWrite} onClose={() => { setOrderId(undefined) }} />
    </Stack>
  )
  //#endregion
}
