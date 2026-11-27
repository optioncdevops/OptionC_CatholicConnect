import { useMemo, useState } from 'react'
import { Filter } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable } from '@app/components/dataTable'
import { InputField } from '@app/components/formControls'
import { FilterAction, FilterBar, Grid, Show, Stack, StatCard, Text } from '@app/components/layout'
import { Alert, Button, Icon } from '@app/components/ui'
import { useDeliveryReport } from '../../hooks/useStoreDelivery'
import type { StoreDeliveryReportCarrier, StoreDeliveryReportZone } from '../../types/StoreDelivery.types'
import { toDeliveryReportQuery } from '../../utils/storeDeliveryUtils'
import { moneyText } from '../../utils/storeSalesUtils'
import { deliveryDateRangeError } from '../../validators/StoreDelivery.validator'

export interface DeliveryReportTabProps {
  pageTitle: string
}

/**
 * The Delivery Report (feature 125): for the delivery orders placed in a day range (the last 30 days by default, at most a year) the orders by outcome (delivered, failed, returned, cancelled,
 * still on the way), the delivery fees and the total of the delivered orders, the average hours from shipping to delivery, and the figures by zone and by carrier.
 */
export function DeliveryReportTab({ pageTitle }: DeliveryReportTabProps) {
  //#region States
  const [dateFrom, setDateFrom] = useState('')
  const [dateTo, setDateTo] = useState('')
  const rangeError = deliveryDateRangeError(dateFrom, dateTo)
  const { data, isLoading, isFetching, error } = useDeliveryReport(rangeError ? toDeliveryReportQuery('', '') : toDeliveryReportQuery(dateFrom, dateTo))
  const totals = data?.totals
  //#endregion

  //#region Columns
  const zoneColumns = useMemo<ColumnDef<StoreDeliveryReportZone>[]>(() => [
    { id: 'zone', header: 'Zone', accessorKey: 'zoneName' },
    { id: 'orders', header: 'Orders', accessorKey: 'ordersCount' },
    { id: 'delivered', header: 'Delivered', accessorKey: 'deliveredCount' },
    { id: 'failed', header: 'Failed', accessorKey: 'failedCount' },
    { id: 'returned', header: 'Returned To Parish', accessorKey: 'returnedCount' },
    { id: 'fees', header: 'Delivery Fees', accessorFn: (row) => moneyText(row.deliveryFeeAmount, null) },
  ], [])

  const carrierColumns = useMemo<ColumnDef<StoreDeliveryReportCarrier>[]>(() => [
    { id: 'carrier', header: 'Carrier', accessorFn: (row) => row.carrier ?? 'Not Set' },
    { id: 'shipped', header: 'Shipped', accessorKey: 'shippedCount' },
    { id: 'delivered', header: 'Delivered', accessorKey: 'deliveredCount' },
    { id: 'failed', header: 'Failed', accessorKey: 'failedCount' },
  ], [])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <Show when={rangeError}>
        <Alert tone="warning" title={pageTitle}>{rangeError}</Alert>
      </Show>
      <Text id="txtDeliveryReportNote" tone="muted">Leave the dates empty for the last 30 days. The orders are counted by the UTC day they were placed. Fees and amounts are those of the delivered orders.</Text>
      <FilterBar>
        <InputField id="dtpDeliveryReportFrom" label="From" type="date" placeholder="Select start date" value={dateFrom} onChange={(e) => { setDateFrom(e.target.value) }} />
        <InputField id="dtpDeliveryReportTo" label="To" type="date" placeholder="Select end date" value={dateTo} onChange={(e) => { setDateTo(e.target.value) }} />
        <FilterAction>
          <Button id="btnClearDeliveryReportFilters" variant="outline" startIcon={<Icon as={Filter} />} disabled={dateFrom === '' && dateTo === ''} onClick={() => { setDateFrom(''); setDateTo('') }}>Clear Filters</Button>
        </FilterAction>
      </FilterBar>
      <Grid cols={3} gap={4}>
        <StatCard label="Delivery Orders" value={String(totals?.ordersCount ?? 0)} hint={`${String(totals?.openCount ?? 0)} Still On The Way`} tone="info" />
        <StatCard label="Delivered" value={String(totals?.deliveredCount ?? 0)} hint={moneyText(totals?.deliveredAmount ?? 0, null)} tone="primary" muted={(totals?.deliveredCount ?? 0) === 0} />
        <StatCard label="Delivery Fees" value={moneyText(totals?.deliveryFeeAmount ?? 0, null)} tone="info" muted={(totals?.deliveryFeeAmount ?? 0) === 0} />
        <StatCard label="Failed" value={String(totals?.failedCount ?? 0)} tone="danger" muted={(totals?.failedCount ?? 0) === 0} />
        <StatCard label="Returned To Parish" value={String(totals?.returnedCount ?? 0)} hint={`${String(totals?.cancelledCount ?? 0)} Cancelled`} tone="warning" muted={(totals?.returnedCount ?? 0) === 0} />
        <StatCard label="Average Hours To Deliver" value={totals?.averageHoursToDeliver === null || totals === undefined ? '-' : String(totals.averageHoursToDeliver)} hint="From Shipping To Delivery" tone="info" muted={totals?.averageHoursToDeliver === null} />
      </Grid>
      <DataTable
        id="tblDeliveryReportZones"
        columns={zoneColumns}
        data={data?.zones ?? []}
        getRowId={(row) => String(row.zoneId ?? 'none')}
        loading={isLoading || isFetching}
        searchable={false}
        hidePrint
        emptyTitle="No Deliveries In This Period"
        emptyDescription="No delivery order was placed in the period. Try a different period."
      />
      <DataTable
        id="tblDeliveryReportCarriers"
        columns={carrierColumns}
        data={data?.carriers ?? []}
        getRowId={(row) => row.carrier ?? 'none'}
        loading={isLoading || isFetching}
        searchable={false}
        hidePrint
        emptyTitle="No Shipments In This Period"
        emptyDescription="No order was shipped in the period."
      />
    </Stack>
  )
  //#endregion
}
