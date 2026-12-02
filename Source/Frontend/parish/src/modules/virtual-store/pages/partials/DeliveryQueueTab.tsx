import { useMemo, useState } from 'react'
import { Eye, Filter } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { InputField, Select } from '@app/components/formControls'
import { FilterAction, FilterBar, Grid, Show, Stack, StatCard } from '@app/components/layout'
import { Alert, Badge, Button, Icon } from '@app/components/ui'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { useDeliveries, useDeliveryZones } from '../../hooks/useStoreDelivery'
import type { StoreDeliveryRow } from '../../types/StoreDelivery.types'
import { STORE_DELIVERY_STATUS_OPTIONS, deliveryPlaceText, deliveryZoneOptionsQuery, emptyStoreDeliveryFilters, toDeliveryQuery } from '../../utils/storeDeliveryUtils'
import { STORE_ORDER_STATUS_VIEW } from '../../utils/storeOrdersUtils'
import { moneyText } from '../../utils/storeSalesUtils'
import { DeliveryDetailModal } from './DeliveryDetailModal'

export interface DeliveryQueueTabProps {
  pageTitle: string
  /** True with Read/Write on the Store Delivery feature (125). */
  canWrite: boolean
}

/**
 * The Delivery Queue (feature 125): the cards by status, the delivery orders of the parish newest first (search by order number, which starts with O-, or the first letters of the recipient's name;
 * filters Status, Zone and a day range), bound on the server, and the delivery dialog, where the office packs, ships, hands over, records a failure or returns the order to the parish.
 */
export function DeliveryQueueTab({ pageTitle, canWrite }: DeliveryQueueTabProps) {
  //#region Hooks
  const zones = useDeliveryZones(deliveryZoneOptionsQuery())
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [filters, setFilters] = useState(emptyStoreDeliveryFilters)
  const [orderId, setOrderId] = useState<number>()
  const { data, isLoading, isFetching, error } = useDeliveries(toDeliveryQuery(filters, state))
  const hasFilter = filters.orderStatus !== '' || filters.zoneId !== '' || filters.dateFrom !== '' || filters.dateTo !== ''
  const cards = data?.cards
  const zoneOptions = useMemo(() => (zones.data?.items ?? []).map((zone) => ({ value: String(zone.zoneId), label: zone.name })), [zones.data])
  //#endregion

  //#region Handlers
  const changeFilters = (patch: Partial<typeof filters>) => {
    setFilters((current) => ({ ...current, ...patch }))
    setState((current) => ({ ...current, pageIndex: 0 }))
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<StoreDeliveryRow>[]>(() => [
    { id: 'number', header: 'Order Number', accessorKey: 'orderNumber' },
    { id: 'date', header: 'Placed On', accessorFn: (row) => formatUtcDateTime(row.createdAt) },
    { id: 'recipient', header: 'Recipient', accessorKey: 'recipientName', enableSorting: false },
    { id: 'place', header: 'City And ZIP', accessorFn: (row) => deliveryPlaceText(row.city, row.zip), enableSorting: false },
    { id: 'zone', header: 'Zone', accessorFn: (row) => row.zoneName ?? '-', enableSorting: false },
    { id: 'items', header: 'Items', accessorKey: 'unitCount', enableSorting: false },
    { id: 'total', header: 'Total', accessorFn: (row) => moneyText(row.total, row.currency), enableSorting: false },
    { id: 'status', header: 'Status', accessorFn: (row) => row.status, cell: ({ row }) => <Badge tone={STORE_ORDER_STATUS_VIEW[row.original.status]?.tone ?? 'neutral'}>{STORE_ORDER_STATUS_VIEW[row.original.status]?.label ?? '-'}</Badge> },
    { id: 'tracking', header: 'Carrier And Tracking', accessorFn: (row) => [row.carrier, row.trackingNumber].filter((part) => part).join(' - ') || '-', enableSorting: false },
    actionsColumn<StoreDeliveryRow>((row) => [{ key: 'view', id: 'menuItemViewDelivery', label: 'View Delivery', icon: <Icon as={Eye} />, onSelect: () => { setOrderId(row.orderId) } }], (row) => row.orderNumber),
  ], [])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <Grid cols={5} gap={4}>
        <StatCard label="New" value={String(cards?.newCount ?? 0)} tone="info" muted={(cards?.newCount ?? 0) === 0} />
        <StatCard label="Confirmed" value={String(cards?.confirmedCount ?? 0)} tone="primary" muted={(cards?.confirmedCount ?? 0) === 0} />
        <StatCard label="Packed" value={String(cards?.packedCount ?? 0)} tone="primary" muted={(cards?.packedCount ?? 0) === 0} />
        <StatCard label="Shipped" value={String(cards?.shippedCount ?? 0)} tone="primary" muted={(cards?.shippedCount ?? 0) === 0} />
        <StatCard label="Out For Delivery" value={String(cards?.outForDeliveryCount ?? 0)} tone="warning" muted={(cards?.outForDeliveryCount ?? 0) === 0} />
        <StatCard label="Delivered" value={String(cards?.deliveredCount ?? 0)} tone="primary" muted={(cards?.deliveredCount ?? 0) === 0} />
        <StatCard label="Delivery Failed" value={String(cards?.deliveryFailedCount ?? 0)} tone="danger" muted={(cards?.deliveryFailedCount ?? 0) === 0} />
        <StatCard label="Returned To Parish" value={String(cards?.returnedCount ?? 0)} tone="warning" muted={(cards?.returnedCount ?? 0) === 0} />
        <StatCard label="Open Deliveries" value={String(cards?.openCount ?? 0)} tone="info" muted={(cards?.openCount ?? 0) === 0} />
      </Grid>
      <FilterBar tight>
        <Select id="filterDeliveryStatus" label="Status" placeholder="All" value={filters.orderStatus} onChange={(value) => { changeFilters({ orderStatus: value ?? '' }) }} options={STORE_DELIVERY_STATUS_OPTIONS} />
        <Select id="filterDeliveryZone" label="Zone" placeholder="All" value={filters.zoneId} onChange={(value) => { changeFilters({ zoneId: value ?? '' }) }} options={zoneOptions} />
        <InputField id="dtpDeliveryFrom" label="From" type="date" placeholder="Select start date" value={filters.dateFrom} onChange={(e) => { changeFilters({ dateFrom: e.target.value }) }} />
        <InputField id="dtpDeliveryTo" label="To" type="date" placeholder="Select end date" value={filters.dateTo} onChange={(e) => { changeFilters({ dateTo: e.target.value }) }} />
        <FilterAction>
          <Button id="btnClearDeliveryFilters" variant="outline" startIcon={<Icon as={Filter} />} disabled={!hasFilter} onClick={() => { setFilters(emptyStoreDeliveryFilters()); setState((current) => ({ ...current, pageIndex: 0 })) }}>Clear Filters</Button>
        </FilterAction>
      </FilterBar>
      <DataTable
        id="tblDeliveries"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.orderId)}
        loading={isLoading || isFetching}
        emptyTitle="No Deliveries Found"
        emptyDescription="Try a different search or filter. Orders members place with Delivery appear here."
        hidePrint
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <DeliveryDetailModal orderId={orderId} pageTitle={pageTitle} canWrite={canWrite} onClose={() => { setOrderId(undefined) }} />
    </Stack>
  )
  //#endregion
}
