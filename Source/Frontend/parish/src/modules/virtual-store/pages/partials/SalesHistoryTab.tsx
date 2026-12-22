import { FigureBand } from '@app/components/portal'
import { useCallback, useMemo, useState } from 'react'
import { FileSpreadsheet, Filter, Eye, Printer, Layers, TrendingUp, Undo2 } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { DateRangeField, Select } from '@app/components/formControls'
import { FilterAction, FilterBar, Row, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, Icon } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { saveFile } from '@app/utilities/fileDownload'
import { useSales, useSalesExport, useSalesSummary } from '../../hooks/useStoreSales'
import type { StoreSaleRow } from '../../types/StoreSales.types'
import {
  STORE_PAYMENT_METHOD_OPTIONS, STORE_SALES_EXPORT_FILE, STORE_SALES_PATHS, STORE_SALE_STATUS_OPTIONS, STORE_SALE_STATUS_VIEW, emptyStoreSaleFilters, moneyText, toPeriodQuery, toSaleQuery,
} from '../../utils/storeSalesUtils'
import { SaleReceiptModal } from './SaleReceiptModal'

export interface SalesHistoryTabProps {
  pageTitle: string
  /** A sale to open when the tab shows (the one just recorded). */
  initialSaleId?: number
}

/**
 * The Sales History tab: the sales of the parish, newest first (search by receipt number or customer; filters Payment Method, Status and a day range; sorted by date, receipt, customer
 * or total), bound on the server, with the cards of the period (sales, net sales and returns), the receipt on screen, the print page of a
 * receipt and Export To Excel. A sale is never edited or deleted: a mistake is corrected by a return.
 */
export function SalesHistoryTab({ pageTitle, initialSaleId }: SalesHistoryTabProps) {
  //#region Hooks
  const navigate = useNavigate()
  const exportSales = useSalesExport()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [filters, setFilters] = useState(emptyStoreSaleFilters)
  const [receiptId, setReceiptId] = useState<number | undefined>(initialSaleId)
  const query = toSaleQuery(filters, state)
  const { data, isLoading, isFetching, error } = useSales(query)
  const summary = useSalesSummary(toPeriodQuery(filters.dateFrom, filters.dateTo))
  const hasFilter = filters.dateFrom !== '' || filters.dateTo !== '' || filters.paymentMethod !== '' || filters.saleStatus !== ''
  const totals = summary.data
  //#endregion

  //#region Handlers
  const changeFilters = (patch: Partial<typeof filters>) => {
    setFilters((current) => ({ ...current, ...patch }))
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

  const print = useCallback((saleId: number) => { void navigate(STORE_SALES_PATHS.print, { state: { saleId, backTo: '/virtual-store' } }) }, [navigate])

  const download = () => {
    exportSales.mutate(query, { onSuccess: (file) => { saveFile(file, STORE_SALES_EXPORT_FILE.sales) }, onError: (e) => { notify.failure(pageTitle, e) } })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<StoreSaleRow>[]>(() => [
    { id: 'receipt', header: 'Receipt Number', accessorKey: 'receiptNumber' },
    { id: 'date', header: 'Date', accessorFn: (row) => formatDate(row.saleDate) },
    { id: 'customer', header: 'Customer', accessorFn: (row) => row.customerName ?? 'Walk-In Customer' },
    { id: 'items', header: 'Items', accessorKey: 'itemCount', enableSorting: false },
    { id: 'total', header: 'Total', accessorFn: (row) => moneyText(row.total, null) },
    { id: 'status', header: 'Status', enableSorting: false, accessorFn: (row) => row.status, cell: ({ row }) => <Badge tone={STORE_SALE_STATUS_VIEW[row.original.status]?.tone ?? 'neutral'}>{STORE_SALE_STATUS_VIEW[row.original.status]?.label ?? '-'}</Badge> },
    { id: 'methods', header: 'Payment Methods', accessorFn: (row) => row.paymentMethods ?? '-', enableSorting: false },
    actionsColumn<StoreSaleRow>((row) => [
      { key: 'view', id: 'menuItemViewReceipt', label: 'View Receipt', icon: <Icon as={Eye} />, onSelect: () => { setReceiptId(row.saleId) } },
      { key: 'print', id: 'menuItemPrintReceipt', label: 'Print Receipt', icon: <Icon as={Printer} />, onSelect: () => { print(row.saleId) } },
    ], (row) => row.receiptNumber),
  ], [print])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={error ?? summary.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error ?? summary.error)}</Alert>
      </Show>
      <FigureBand
        id="secSalesHistoryTabFigures"
        items={[
          { id: 'crdSalesHistorySales', label: 'Sales', value: String(totals?.salesCount ?? 0), icon: <Icon as={Layers} />, tone: 'primary' },
          { id: 'crdSalesHistoryNetSales', label: 'Net Sales', value: moneyText(totals?.netSales ?? 0, null), icon: <Icon as={TrendingUp} />, tone: 'primary' },
          { id: 'crdSalesHistoryReturns', label: 'Returns', value: moneyText(totals?.returnsTotal ?? 0, null), icon: <Icon as={Undo2} />, tone: 'danger', zero: (totals?.returnsTotal ?? 0) === 0 },
        ]}
      />
      <FilterBar tight>
        <Select id="filterSalePaymentMethod" label="Payment Method" placeholder="All" value={filters.paymentMethod} onChange={(value) => { changeFilters({ paymentMethod: value ?? '' }) }} options={STORE_PAYMENT_METHOD_OPTIONS} />
        <Select id="filterSaleStatus" label="Status" placeholder="All" value={filters.saleStatus} onChange={(value) => { changeFilters({ saleStatus: value ?? '' }) }} options={STORE_SALE_STATUS_OPTIONS} />
        <DateRangeField id="filterSaleDate" label="Sale Date" value={{ from: filters.dateFrom, to: filters.dateTo }} onChange={(range) => { changeFilters({ dateFrom: range.from, dateTo: range.to }) }} />
        <FilterAction>
          <Button id="btnClearSaleFilters" variant="outline" startIcon={<Icon as={Filter} />} disabled={!hasFilter} onClick={() => { setFilters(emptyStoreSaleFilters()); setState((current) => ({ ...current, pageIndex: 0 })) }}>Clear Filters</Button>
        </FilterAction>
      </FilterBar>
      <DataTable
        id="tblSalesHistory"
        level="secondary"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.saleId)}
        loading={isLoading || isFetching}
        emptyTitle="No Sales Found"
        emptyDescription="Try a different search or filter, or record the first sale."
        hidePrint
        toolbarActions={(
          <Row gap={2} wrap>
            <Button id="btnExportSales" size="sm" variant="outline" startIcon={<Icon as={FileSpreadsheet} />} disabled={!data || data.totalCount === 0} loading={exportSales.isPending} onClick={download}>Export To Excel</Button>
          </Row>
        )}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <SaleReceiptModal saleId={receiptId} pageTitle={pageTitle} onPrint={print} onClose={() => { setReceiptId(undefined) }} />
    </Stack>
  )
  //#endregion
}
