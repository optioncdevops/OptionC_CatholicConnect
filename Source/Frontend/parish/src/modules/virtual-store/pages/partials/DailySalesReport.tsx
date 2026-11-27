import { useMemo, useState } from 'react'
import { FileSpreadsheet, Filter } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { InputField } from '@app/components/formControls'
import { FilterAction, FilterBar, Grid, Row, Show, Stack, StatCard, Text } from '@app/components/layout'
import { Alert, Button, Icon } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { saveFile } from '@app/utilities/fileDownload'
import { useDailySales, useDailySalesExport } from '../../hooks/useStoreSales'
import type { StoreDailySalesRow } from '../../types/StoreSales.types'
import { STORE_SALES_EXPORT_FILE, emptyStoreSalesReportFilters, moneyText, toDailySalesQuery } from '../../utils/storeSalesUtils'

export interface DailySalesReportProps {
  pageTitle: string
}

/**
 * The Daily Sales report (feature 122, the Admin and the Pastor by default): for each day of the period (this month up to today by default) the number of sales, the subtotal, the
 * discounts, the tax, the total, the returns and the net sales, with the totals of the period, bound on the server (newest day first; sorted by date or total) and Export To Excel.
 */
export function DailySalesReport({ pageTitle }: DailySalesReportProps) {
  //#region Hooks
  const exportDaily = useDailySalesExport()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [filters, setFilters] = useState(emptyStoreSalesReportFilters)
  const query = toDailySalesQuery(filters, state)
  const { data, isLoading, isFetching, error } = useDailySales(query)
  const totals = data?.totals
  const hasFilter = filters.dateFrom !== '' || filters.dateTo !== ''
  //#endregion

  //#region Handlers
  const changeFilters = (patch: Partial<typeof filters>) => {
    setFilters((current) => ({ ...current, ...patch }))
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

  const download = () => {
    exportDaily.mutate(query, { onSuccess: (file) => { saveFile(file, STORE_SALES_EXPORT_FILE.daily) }, onError: (e) => { notify.failure(pageTitle, e) } })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<StoreDailySalesRow>[]>(() => [
    { id: 'date', header: 'Date', accessorFn: (row) => formatDate(row.reportDate) },
    { id: 'sales', header: 'Sales', accessorKey: 'salesCount', enableSorting: false },
    { id: 'subtotal', header: 'Subtotal', accessorFn: (row) => moneyText(row.subtotal, null), enableSorting: false },
    { id: 'discount', header: 'Discounts', accessorFn: (row) => moneyText(row.discount, null), enableSorting: false },
    { id: 'tax', header: 'Tax', accessorFn: (row) => moneyText(row.tax, null), enableSorting: false },
    { id: 'total', header: 'Total', accessorFn: (row) => moneyText(row.total, null) },
    { id: 'returns', header: 'Returns', accessorFn: (row) => moneyText(row.returnsAmount, null), enableSorting: false },
    { id: 'net', header: 'Net Sales', accessorFn: (row) => moneyText(row.netSales, null), enableSorting: false },
  ], [])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <Text id="txtDailySalesNote" tone="muted">Leave the dates empty for this month up to today. Net Sales = Total - Returns.</Text>
      <FilterBar>
        <InputField id="dtpDailySalesFrom" label="From" type="date" placeholder="Select start date" value={filters.dateFrom} onChange={(e) => { changeFilters({ dateFrom: e.target.value }) }} />
        <InputField id="dtpDailySalesTo" label="To" type="date" placeholder="Select end date" value={filters.dateTo} onChange={(e) => { changeFilters({ dateTo: e.target.value }) }} />
        <FilterAction>
          <Button id="btnClearDailySalesFilters" variant="outline" startIcon={<Icon as={Filter} />} disabled={!hasFilter} onClick={() => { setFilters(emptyStoreSalesReportFilters()); setState((current) => ({ ...current, pageIndex: 0 })) }}>Clear Filters</Button>
        </FilterAction>
      </FilterBar>
      <Grid cols={3} gap={4}>
        <StatCard label="Sales" value={String(totals?.salesCount ?? 0)} tone="primary" />
        <StatCard label="Total Sales" value={moneyText(totals?.total ?? 0, null)} tone="info" />
        <StatCard label="Returns" value={moneyText(totals?.returnsAmount ?? 0, null)} tone="danger" muted={(totals?.returnsAmount ?? 0) === 0} />
        <StatCard label="Discounts" value={moneyText(totals?.discount ?? 0, null)} tone="warning" muted={(totals?.discount ?? 0) === 0} />
        <StatCard label="Tax" value={moneyText(totals?.tax ?? 0, null)} tone="info" muted={(totals?.tax ?? 0) === 0} />
        <StatCard label="Net Sales" value={moneyText(totals?.netSales ?? 0, null)} tone="primary" />
      </Grid>
      <DataTable
        id="tblDailySales"
        columns={columns}
        data={data?.page.items ?? []}
        getRowId={(row) => row.reportDate}
        loading={isLoading || isFetching}
        searchable={false}
        hidePrint
        emptyTitle="No Sales In This Period"
        emptyDescription="No sale was recorded in the period. Try a different period."
        toolbarActions={(
          <Row gap={2} wrap>
            <Button id="btnExportDailySales" size="sm" variant="outline" startIcon={<Icon as={FileSpreadsheet} />} disabled={!data || data.page.totalCount === 0} loading={exportDaily.isPending} onClick={download}>Export To Excel</Button>
          </Row>
        )}
        server={{ total: data?.page.totalCount ?? 0, state, onStateChange: setState }}
      />
    </Stack>
  )
  //#endregion
}
