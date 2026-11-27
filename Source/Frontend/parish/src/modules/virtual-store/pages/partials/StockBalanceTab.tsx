import { useMemo, useState } from 'react'
import { ClipboardList, Download, FileSpreadsheet, Plus, Printer, Upload } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Select } from '@app/components/formControls'
import { FilterBar, Grid, Row, Show, Stack, StatCard } from '@app/components/layout'
import { Alert, Button, Icon } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { saveFile } from '@app/utilities/fileDownload'
import { useStockBalance, useStockBalanceExport, useStockSummary, useStoreItemOptions } from '../../hooks/useVirtualStore'
import type { StoreInventoryTab, StoreStockBalanceRow } from '../../types/VirtualStore.types'
import { STORE_INVENTORY_EXPORT_FILE, STORE_INVENTORY_PATHS, emptyStoreBalanceFilters, toStockBalanceQuery } from '../../utils/storeInventoryUtils'
import { lookupOptions, quantityText } from '../../utils/virtualStoreUtils'
import { StoreAvailabilityBadge } from './StoreStatusBadges'

export interface StockBalanceTabProps {
  pageTitle: string
  canWrite: boolean
  /** Opens a posting tab for an item (Stock In, Stock Out or Adjustments). */
  onOpen: (tab: StoreInventoryTab, itemId?: number) => void
}

/**
 * The Stock Balance tab of the Inventory tab: the three cards (Total Items, Low Stock, Out Of Stock) and the balance of every item that is not archived, bound on the server
 * (search by name or code; filters Category and Availability; sorted by name, code, category or quantity), with Stock In, Print and Export To Excel, and a row menu for the
 * postings of one item.
 */
export function StockBalanceTab({ pageTitle, canWrite, onOpen }: StockBalanceTabProps) {
  //#region Hooks
  const navigate = useNavigate()
  const options = useStoreItemOptions()
  const summary = useStockSummary()
  const exportBalance = useStockBalanceExport()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [filters, setFilters] = useState(emptyStoreBalanceFilters)
  const query = toStockBalanceQuery(filters, state)
  const { data, isLoading, isFetching, error } = useStockBalance(query)
  //#endregion

  //#region Handlers
  const changeFilters = (patch: Partial<typeof filters>) => {
    setFilters((current) => ({ ...current, ...patch }))
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

  const print = () => { void navigate(STORE_INVENTORY_PATHS.print, { state: { kind: 'balance', query, backTo: '/virtual-store' } }) }

  const download = () => {
    exportBalance.mutate(query, { onSuccess: (file) => { saveFile(file, STORE_INVENTORY_EXPORT_FILE.balance) }, onError: (e) => { notify.failure(pageTitle, e) } })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<StoreStockBalanceRow>[]>(() => [
    { id: 'code', header: 'Item Code', accessorFn: (row) => row.code ?? '-' },
    { id: 'name', header: 'Item Name', accessorKey: 'name' },
    { id: 'category', header: 'Category', accessorKey: 'categoryName' },
    { id: 'quantity', header: 'Available Quantity', accessorFn: (row) => quantityText(row.quantity, row.unitName) },
    { id: 'lowStockLevel', header: 'Low Stock Level', accessorFn: (row) => row.lowStockLevel ?? '-', enableSorting: false },
    { id: 'status', header: 'Status', accessorFn: (row) => row.availabilityId, cell: ({ row }) => <StoreAvailabilityBadge availabilityId={row.original.availabilityId} />, enableSorting: false },
    { id: 'updated', header: 'Last Updated', accessorFn: (row) => formatDate(row.lastUpdated), enableSorting: false },
    actionsColumn<StoreStockBalanceRow>((row) => (canWrite
      ? [
          { key: 'stockIn', id: 'menuItemStockInItem', label: 'Stock In', icon: <Icon as={Download} />, onSelect: () => { onOpen('stockIn', row.id) } },
          { key: 'stockOut', id: 'menuItemStockOutItem', label: 'Stock Out', icon: <Icon as={Upload} />, onSelect: () => { onOpen('stockOut', row.id) } },
          { key: 'adjust', id: 'menuItemAdjustItem', label: 'Adjust Stock', icon: <Icon as={ClipboardList} />, onSelect: () => { onOpen('adjustments', row.id) } },
        ]
      : []), (row) => row.name),
  ], [canWrite, onOpen])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={error ?? options.error ?? summary.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error ?? options.error ?? summary.error)}</Alert>
      </Show>
      <Grid cols={3} gap={4}>
        <StatCard label="Total Items" value={String(summary.data?.totalItems ?? 0)} tone="primary" />
        <StatCard label="Low Stock" value={String(summary.data?.lowStockItems ?? 0)} tone="warning" muted={(summary.data?.lowStockItems ?? 0) === 0} />
        <StatCard label="Out Of Stock" value={String(summary.data?.outOfStockItems ?? 0)} tone="danger" muted={(summary.data?.outOfStockItems ?? 0) === 0} />
      </Grid>
      <FilterBar>
        <Select id="filterStockBalanceCategory" label="Category" placeholder="All" value={filters.categoryId} onChange={(value) => { changeFilters({ categoryId: value ?? '' }) }} options={lookupOptions(options.data?.categories ?? [])} />
        <Select id="filterStockBalanceAvailability" label="Availability" placeholder="All" value={filters.availabilityId} onChange={(value) => { changeFilters({ availabilityId: value ?? '' }) }} options={lookupOptions(options.data?.availabilities ?? [])} />
      </FilterBar>
      <DataTable
        id="tblStockBalance"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        emptyTitle="No Items Found"
        emptyDescription="Try a different search or filter, or add the first item."
        toolbarActions={(
          <Row gap={2} wrap>
            <Show when={canWrite}>
              <Button id="btnStockBalanceStockIn" size="sm" startIcon={<Icon as={Plus} />} onClick={() => { onOpen('stockIn') }}>Stock In</Button>
            </Show>
            <Button id="btnPrintStockBalance" size="sm" variant="outline" startIcon={<Icon as={Printer} />} disabled={!data || data.totalCount === 0} onClick={print}>Print</Button>
            <Button id="btnExportStockBalance" size="sm" variant="outline" startIcon={<Icon as={FileSpreadsheet} />} disabled={!data || data.totalCount === 0} loading={exportBalance.isPending} onClick={download}>Export To Excel</Button>
          </Row>
        )}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
    </Stack>
  )
  //#endregion
}
