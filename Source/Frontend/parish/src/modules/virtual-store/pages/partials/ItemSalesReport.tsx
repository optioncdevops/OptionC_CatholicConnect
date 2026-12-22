import { useMemo, useState } from 'react'
import { FileSpreadsheet, Filter, ArrowUp, Undo2, Wallet } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { InputField, Select } from '@app/components/formControls'
import { FilterAction, FilterBar, Row, Show, Stack } from '@app/components/layout'
import { FigureBand } from '@app/components/portal'
import { Alert, Button, Icon } from '@app/components/ui'
import { saveFile } from '@app/utilities/fileDownload'
import { useItemSales, useItemSalesExport } from '../../hooks/useStoreSales'
import { useStoreItemOptions } from '../../hooks/useVirtualStore'
import type { StoreItemSalesRow } from '../../types/StoreSales.types'
import { STORE_SALES_EXPORT_FILE, emptyStoreSalesReportFilters, moneyText, toItemSalesQuery } from '../../utils/storeSalesUtils'
import { lookupOptions } from '../../utils/virtualStoreUtils'

export interface ItemSalesReportProps {
  pageTitle: string
}

/**
 * The Item Sales report (feature 122, the Admin and the Pastor by default): for each item sold in the period (this month up to today by default) the quantity sold, the quantity
 * returned, the net quantity and the net amount, with the totals of every matching item. Bound on the server (search by name or code, filter by category, sorted by name, code,
 * quantity or amount) with Export To Excel.
 */
export function ItemSalesReport({ pageTitle }: ItemSalesReportProps) {
  //#region Hooks
  const options = useStoreItemOptions()
  const exportItems = useItemSalesExport()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [filters, setFilters] = useState(emptyStoreSalesReportFilters)
  const query = toItemSalesQuery(filters, state)
  const { data, isLoading, isFetching, error } = useItemSales(query)
  const totals = data?.totals
  const hasFilter = filters.dateFrom !== '' || filters.dateTo !== '' || filters.categoryId !== ''
  //#endregion

  //#region Handlers
  const changeFilters = (patch: Partial<typeof filters>) => {
    setFilters((current) => ({ ...current, ...patch }))
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

  const download = () => {
    exportItems.mutate(query, { onSuccess: (file) => { saveFile(file, STORE_SALES_EXPORT_FILE.items) }, onError: (e) => { notify.failure(pageTitle, e) } })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<StoreItemSalesRow>[]>(() => [
    { id: 'code', header: 'Item Code', accessorFn: (row) => row.itemCode ?? '-' },
    { id: 'name', header: 'Item Name', accessorKey: 'itemName' },
    { id: 'category', header: 'Category', accessorFn: (row) => row.categoryName ?? '-', enableSorting: false },
    { id: 'sold', header: 'Quantity Sold', accessorKey: 'quantitySold' },
    { id: 'returned', header: 'Quantity Returned', accessorKey: 'quantityReturned', enableSorting: false },
    { id: 'net', header: 'Net Quantity', accessorKey: 'netQuantity', enableSorting: false },
    { id: 'amount', header: 'Net Amount', accessorFn: (row) => moneyText(row.netAmount, null) },
  ], [])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={error ?? options.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error ?? options.error)}</Alert>
      </Show>
      <Alert id="txtItemSalesNote" tone="info">Leave the dates empty for this month up to today. Net Quantity = Quantity Sold - Quantity Returned.</Alert>
      <FilterBar>
        <Select id="filterItemSalesCategory" label="Category" placeholder="All" value={filters.categoryId} onChange={(value) => { changeFilters({ categoryId: value ?? '' }) }} options={lookupOptions(options.data?.categories ?? [])} />
        <InputField id="dtpItemSalesFrom" label="From" type="date" placeholder="Select start date" value={filters.dateFrom} onChange={(e) => { changeFilters({ dateFrom: e.target.value }) }} />
        <InputField id="dtpItemSalesTo" label="To" type="date" placeholder="Select end date" value={filters.dateTo} onChange={(e) => { changeFilters({ dateTo: e.target.value }) }} />
        <FilterAction>
          <Button id="btnClearItemSalesFilters" variant="outline" startIcon={<Icon as={Filter} />} disabled={!hasFilter} onClick={() => { setFilters(emptyStoreSalesReportFilters()); setState((current) => ({ ...current, pageIndex: 0 })) }}>Clear Filters</Button>
        </FilterAction>
      </FilterBar>
      <FigureBand
        id="secItemSalesFigures"
        items={[
          { id: 'cardItemSalesSold', label: 'Quantity Sold', value: String(totals?.quantitySold ?? 0), icon: <Icon as={ArrowUp} />, tone: 'primary', zero: (totals?.quantitySold ?? 0) === 0 },
          { id: 'cardItemSalesReturned', label: 'Quantity Returned', value: String(totals?.quantityReturned ?? 0), icon: <Icon as={Undo2} />, tone: 'danger', zero: (totals?.quantityReturned ?? 0) === 0 },
          { id: 'cardItemSalesNet', label: 'Net Amount', value: moneyText(totals?.netAmount ?? 0, null), icon: <Icon as={Wallet} />, tone: 'success', zero: (totals?.netAmount ?? 0) === 0 },
        ]}
      />
      <DataTable
        id="tblItemSales"
        columns={columns}
        data={data?.page.items ?? []}
        getRowId={(row) => String(row.itemId)}
        loading={isLoading || isFetching}
        hidePrint
        emptyTitle="No Items Sold In This Period"
        emptyDescription="No item was sold in the period. Try a different period or category."
        toolbarActions={(
          <Row gap={2} wrap>
            <Button id="btnExportItemSales" size="sm" variant="outline" startIcon={<Icon as={FileSpreadsheet} />} disabled={!data || data.page.totalCount === 0} loading={exportItems.isPending} onClick={download}>Export To Excel</Button>
          </Row>
        )}
        server={{ total: data?.page.totalCount ?? 0, state, onStateChange: setState }}
      />
    </Stack>
  )
  //#endregion
}
