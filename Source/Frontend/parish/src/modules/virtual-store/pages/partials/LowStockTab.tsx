import { useMemo, useState } from 'react'
import { ClipboardList, Download } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'

import { Select } from '@app/components/formControls'
import { FilterBar, Show, Stack } from '@app/components/layout'
import { Alert, Icon } from '@app/components/ui'
import { formatUsDateTime } from '@app/utilities/dateFormat'

import { useLowStock, useStoreItemOptions } from '../../hooks/useVirtualStore'
import type { StoreInventoryTab, StoreStockBalanceRow } from '../../types/VirtualStore.types'
import { toLowStockQuery } from '../../utils/storeInventoryUtils'
import { lookupOptions, quantityText } from '../../utils/virtualStoreUtils'
import { StoreAvailabilityBadge } from './StoreStatusBadges'

export interface LowStockTabProps {
  pageTitle: string
  canWrite: boolean
  /** Opens a posting tab for an item (Stock In or Adjustments). */
  onOpen: (tab: StoreInventoryTab, itemId?: number, search?: string) => void
}

/**
 * The Low Stock tab of the Inventory tab: the items at or below their low stock level (the item's own, else the store's default), the out of stock items included, bound on the
 * server (search by name or code, filter by category, sorted by name or quantity), with Print and Export To Excel and a row menu to receive stock or count an item.
 */
export function LowStockTab({ pageTitle, canWrite, onOpen }: LowStockTabProps) {
  //#region Hooks
  const options = useStoreItemOptions()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [categoryId, setCategoryId] = useState('')
  const query = toLowStockQuery(categoryId, state)
  const { data, isLoading, isFetching, error } = useLowStock(query)
  //#endregion

  //#region Handlers

  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<StoreStockBalanceRow>[]>(() => [
    { id: 'code', header: 'Item Code', accessorFn: (row) => row.code ?? '-', enableSorting: false },
    { id: 'name', header: 'Item Name', accessorKey: 'name' },
    { id: 'category', header: 'Category', accessorKey: 'categoryName', enableSorting: false },
    { id: 'quantity', header: 'Available Quantity', accessorFn: (row) => quantityText(row.quantity, row.unitName) },
    { id: 'lowStockLevel', header: 'Low Stock Level', accessorFn: (row) => row.lowStockLevel ?? '-', enableSorting: false },
    { id: 'status', header: 'Status', accessorFn: (row) => row.availabilityId, cell: ({ row }) => <StoreAvailabilityBadge availabilityId={row.original.availabilityId} />, enableSorting: false },
    { id: 'updated', header: 'Last Updated', accessorFn: (row) => formatUsDateTime(row.lastUpdated), enableSorting: false },
    actionsColumn<StoreStockBalanceRow>((row) => (canWrite
      ? [
          { key: 'stockIn', id: 'menuItemLowStockIn', label: 'Stock In', icon: <Icon as={Download} />, onSelect: () => { onOpen('stockIn', row.id, row.name) } },
          { key: 'adjust', id: 'menuItemLowAdjust', label: 'Adjust Stock', icon: <Icon as={ClipboardList} />, onSelect: () => { onOpen('adjustments', row.id, row.name) } },
        ]
      : []), (row) => row.name),
  ], [canWrite, onOpen])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={error ?? options.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error ?? options.error)}</Alert>
      </Show>
      <FilterBar>
        <Select id="filterLowStockCategory" label="Category" placeholder="All" value={categoryId} onChange={(value) => { setCategoryId(value ?? ''); setState((current) => ({ ...current, pageIndex: 0 })) }} options={lookupOptions(options.data?.categories ?? [])} />
      </FilterBar>
      <DataTable
        id="tblLowStock"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        emptyTitle="No Low Stock Items"
        emptyDescription="Every item is above its low stock level."
        exportFileName="low-stock"
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
    </Stack>
  )
  //#endregion
}
