import { useMemo, useState } from 'react'
import { Filter, Archive, ArrowDown, ArrowUp, SlidersHorizontal, RotateCcw, Layers } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { InputField, Select } from '@app/components/formControls'
import { FilterAction, Show, Stack } from '@app/components/layout'
import { FigureBand } from '@app/components/portal'
import { Alert, Button, Icon } from '@app/components/ui'
import { useMovementReport, useStoreItemOptions } from '../../hooks/useVirtualStore'
import type { StoreMovementReportRow } from '../../types/VirtualStore.types'
import { emptyStoreReportFilters, toMovementReportQuery } from '../../utils/storeInventoryUtils'
import { lookupOptions } from '../../utils/virtualStoreUtils'

export interface MovementReportTabProps {
  pageTitle: string
}

/**
 * The Movement Report tab: for a period (this month up to today by default), per item the opening balance, the receipts (opening stock and Stock In), the issues (Stock Out), the
 * adjustments, the reversals and the closing balance, with the totals of every matching item. Bound on the server (search by name or code, filter by category, sorted by name,
 * code or closing balance).
 */
export function MovementReportTab({ pageTitle }: MovementReportTabProps) {
  //#region Hooks
  const options = useStoreItemOptions()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [filters, setFilters] = useState(emptyStoreReportFilters)
  const { data, isLoading, isFetching, error } = useMovementReport(toMovementReportQuery(filters, state))
  const hasFilter = filters.categoryId !== '' || filters.dateFrom !== '' || filters.dateTo !== ''
  const totals = data?.totals
  //#endregion

  //#region Handlers
  const changeFilters = (patch: Partial<typeof filters>) => {
    setFilters((current) => ({ ...current, ...patch }))
    setState((current) => ({ ...current, pageIndex: 0 }))
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<StoreMovementReportRow>[]>(() => [
    { id: 'code', header: 'Item Code', accessorFn: (row) => row.code ?? '-' },
    { id: 'name', header: 'Item Name', accessorKey: 'name' },
    { id: 'category', header: 'Category', accessorKey: 'categoryName', enableSorting: false },
    { id: 'opening', header: 'Opening Stock', accessorKey: 'openingBalance', enableSorting: false },
    { id: 'receipts', header: 'Stock Received', accessorKey: 'receipts', enableSorting: false },
    { id: 'issues', header: 'Stock Issued', accessorKey: 'issues', enableSorting: false },
    { id: 'adjustments', header: 'Adjustments', accessorKey: 'adjustments', enableSorting: false },
    { id: 'reversals', header: 'Reversals', accessorKey: 'reversals', enableSorting: false },
    { id: 'closing', header: 'Closing Stock', accessorKey: 'closingBalance' },
  ], [])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={error ?? options.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error ?? options.error)}</Alert>
      </Show>
      <Alert id="txtMovementReportNote" tone="info">Closing Stock = Opening Stock + Stock Received - Stock Issued + Adjustments + Reversals. Sales and delivery dispatches count as stock issued; returns and delivery returns as stock received. Leave the dates empty for this month up to today.</Alert>
      <FigureBand
        id="secMovementFigures"
        items={[
          { id: 'cardMovementOpening', label: 'Opening Stock', value: String(totals?.openingBalance ?? 0), icon: <Icon as={Archive} />, tone: 'info', zero: (totals?.openingBalance ?? 0) === 0 },
          { id: 'cardMovementReceived', label: 'Stock Received', value: String(totals?.receipts ?? 0), icon: <Icon as={ArrowDown} />, tone: 'success', zero: (totals?.receipts ?? 0) === 0 },
          { id: 'cardMovementIssued', label: 'Stock Issued', value: String(totals?.issues ?? 0), icon: <Icon as={ArrowUp} />, tone: 'warning', zero: (totals?.issues ?? 0) === 0 },
          { id: 'cardMovementAdjustments', label: 'Adjustments', value: String(totals?.adjustments ?? 0), icon: <Icon as={SlidersHorizontal} />, tone: 'info', zero: (totals?.adjustments ?? 0) === 0 },
          { id: 'cardMovementReversals', label: 'Reversals', value: String(totals?.reversals ?? 0), icon: <Icon as={RotateCcw} />, tone: 'info', zero: (totals?.reversals ?? 0) === 0 },
          { id: 'cardMovementClosing', label: 'Closing Stock', value: String(totals?.closingBalance ?? 0), icon: <Icon as={Layers} />, tone: 'primary', zero: (totals?.closingBalance ?? 0) === 0 },
        ]}
      />
      <DataTable
        id="tblMovementReport"
        filters={(
          <>
            <Select id="filterMovementReportCategory" label="Category" placeholder="All" value={filters.categoryId} onChange={(value) => { changeFilters({ categoryId: value ?? '' }) }} options={lookupOptions(options.data?.categories ?? [])} />
            <InputField id="dtpMovementReportFrom" label="From" type="date" placeholder="Select start date" value={filters.dateFrom} onChange={(e) => { changeFilters({ dateFrom: e.target.value }) }} />
            <InputField id="dtpMovementReportTo" label="To" type="date" placeholder="Select end date" value={filters.dateTo} onChange={(e) => { changeFilters({ dateTo: e.target.value }) }} />
            <FilterAction>
              <Button id="btnClearMovementReportFilters" variant="outline" startIcon={<Icon as={Filter} />} disabled={!hasFilter} onClick={() => { setFilters(emptyStoreReportFilters()); setState((current) => ({ ...current, pageIndex: 0 })) }}>Clear Filters</Button>
            </FilterAction>
          </>
        )}
        columns={columns}
        data={data?.page.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        emptyTitle="No Movements In This Period"
        emptyDescription="No stock moved in the period. Try a different period or category."
        server={{ total: data?.page.totalCount ?? 0, state, onStateChange: setState }}
      />
    </Stack>
  )
  //#endregion
}
