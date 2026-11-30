import { useCallback, useMemo, useState } from 'react'
import { FileSpreadsheet, Filter, Eye, Printer } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { InputField, Select } from '@app/components/formControls'
import { FilterAction, FilterBar, Grid, Row, Show, Stack, StatCard } from '@app/components/layout'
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
 * or total), bound on the server, with the cards of the period (sales, gross sales, discounts, tax, total sales, returns and net sales), the receipt on screen, the print page of a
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
    { id: 'discount', header: 'Discount', accessorFn: (row) => moneyText(row.discountAmount, null), enableSorting: false },
    { id: 'tax', header: 'Tax', accessorFn: (row) => moneyText(row.taxAmount, null), enableSorting: false },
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
      <Grid cols={3} gap={4}>
        <StatCard label="Sales" value={String(totals?.salesCount ?? 0)} tone="primary" />
        <StatCard label="Gross Sales" value={moneyText(totals?.grossSales ?? 0, null)} tone="info" />
        <StatCard label="Discounts" value={moneyText(totals?.discounts ?? 0, null)} tone="warning" muted={(totals?.discounts ?? 0) === 0} />
        <StatCard label="Tax" value={moneyText(totals?.tax ?? 0, null)} tone="info" muted={(totals?.tax ?? 0) === 0} />
        <StatCard label="Returns" value={moneyText(totals?.returnsTotal ?? 0, null)} tone="danger" muted={(totals?.returnsTotal ?? 0) === 0} />
        <StatCard label="Net Sales" value={moneyText(totals?.netSales ?? 0, null)} tone="primary" />
      </Grid>
      <FilterBar>
        <Select id="filterSalePaymentMethod" label="Payment Method" placeholder="All" value={filters.paymentMethod} onChange={(value) => { changeFilters({ paymentMethod: value ?? '' }) }} options={STORE_PAYMENT_METHOD_OPTIONS} />
        <Select id="filterSaleStatus" label="Status" placeholder="All" value={filters.saleStatus} onChange={(value) => { changeFilters({ saleStatus: value ?? '' }) }} options={STORE_SALE_STATUS_OPTIONS} />
        <InputField id="dtpSaleFrom" label="From" type="date" placeholder="Select start date" value={filters.dateFrom} onChange={(e) => { changeFilters({ dateFrom: e.target.value }) }} />
        <InputField id="dtpSaleTo" label="To" type="date" placeholder="Select end date" value={filters.dateTo} onChange={(e) => { changeFilters({ dateTo: e.target.value }) }} />
        <FilterAction>
          <Button id="btnClearSaleFilters" variant="outline" startIcon={<Icon as={Filter} />} disabled={!hasFilter} onClick={() => { setFilters(emptyStoreSaleFilters()); setState((current) => ({ ...current, pageIndex: 0 })) }}>Clear Filters</Button>
        </FilterAction>
      </FilterBar>
      <DataTable
        id="tblSalesHistory"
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
