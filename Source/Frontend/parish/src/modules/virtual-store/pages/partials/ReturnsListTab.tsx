import { FigureBand } from '@app/components/portal'
import { useMemo, useState } from 'react'
import { Eye, FileSpreadsheet, Filter, Undo2, Wallet } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { InputField } from '@app/components/formControls'
import { FilterAction, FilterBar, Row, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { saveFile } from '@app/utilities/fileDownload'
import { useReturns, useReturnsExport } from '../../hooks/useStoreSales'
import type { StoreReturnRow } from '../../types/StoreSales.types'
import { STORE_PAYMENT_METHOD_LABEL, STORE_SALES_EXPORT_FILE, emptyStoreReturnFilters, moneyText, toReturnQuery } from '../../utils/storeSalesUtils'
import { ReturnDetailModal } from './ReturnDetailModal'

export interface ReturnsListTabProps {
  pageTitle: string
}

/**
 * The Returns list (feature 121): every return and refund record, newest first (search by return or receipt number; a day range; sorted by date, number or amount), bound on the server,
 * with the number of returns and the refunded amount of everything that matches, the return on screen and Export To Excel. A return is never edited or deleted.
 */
export function ReturnsListTab({ pageTitle }: ReturnsListTabProps) {
  //#region Hooks
  const exportReturns = useReturnsExport()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [filters, setFilters] = useState(emptyStoreReturnFilters)
  const [returnId, setReturnId] = useState<number>()
  const query = toReturnQuery(filters, state)
  const { data, isLoading, isFetching, error } = useReturns(query)
  const hasFilter = filters.dateFrom !== '' || filters.dateTo !== ''
  //#endregion

  //#region Handlers
  const changeFilters = (patch: Partial<typeof filters>) => {
    setFilters((current) => ({ ...current, ...patch }))
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

  const download = () => {
    exportReturns.mutate(query, { onSuccess: (file) => { saveFile(file, STORE_SALES_EXPORT_FILE.returns) }, onError: (e) => { notify.failure(pageTitle, e) } })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<StoreReturnRow>[]>(() => [
    { id: 'number', header: 'Return Number', accessorKey: 'returnNumber' },
    { id: 'date', header: 'Date', accessorFn: (row) => formatDate(row.returnDate) },
    { id: 'receipt', header: 'Receipt Number', accessorKey: 'receiptNumber', enableSorting: false },
    { id: 'reason', header: 'Reason', accessorKey: 'reason', enableSorting: false },
    { id: 'method', header: 'Refund Method', accessorFn: (row) => STORE_PAYMENT_METHOD_LABEL[row.refundMethod] ?? '-', enableSorting: false },
    { id: 'amount', header: 'Refund', accessorFn: (row) => moneyText(row.refundAmount, null) },
    { id: 'approvedBy', header: 'Approved By', accessorFn: (row) => row.approvedByName ?? '-', enableSorting: false },
    actionsColumn<StoreReturnRow>((row) => [{ key: 'view', id: 'menuItemViewReturn', label: 'View Return', icon: <Icon as={Eye} />, onSelect: () => { setReturnId(row.returnId) } }], (row) => row.returnNumber),
  ], [])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <FigureBand
        id="secReturnsListTabFigures"
        items={[
          { id: 'crdReturnsListReturns', label: 'Returns', value: String(data?.totals.totalCount ?? 0), icon: <Icon as={Undo2} />, tone: 'primary' },
          { id: 'crdReturnsListRefunded', label: 'Refunded', value: moneyText(data?.totals.refundTotal ?? 0, null), icon: <Icon as={Wallet} />, tone: 'danger', zero: (data?.totals.refundTotal ?? 0) === 0 },
        ]}
      />
      <FilterBar>
        <InputField id="dtpReturnFrom" label="From" type="date" placeholder="Select start date" value={filters.dateFrom} onChange={(e) => { changeFilters({ dateFrom: e.target.value }) }} />
        <InputField id="dtpReturnTo" label="To" type="date" placeholder="Select end date" value={filters.dateTo} onChange={(e) => { changeFilters({ dateTo: e.target.value }) }} />
        <FilterAction>
          <Button id="btnClearReturnFilters" variant="outline" startIcon={<Icon as={Filter} />} disabled={!hasFilter} onClick={() => { setFilters(emptyStoreReturnFilters()); setState((current) => ({ ...current, pageIndex: 0 })) }}>Clear Filters</Button>
        </FilterAction>
      </FilterBar>
      <DataTable
        id="tblReturns"
        columns={columns}
        data={data?.page.items ?? []}
        getRowId={(row) => String(row.returnId)}
        loading={isLoading || isFetching}
        emptyTitle="No Returns Found"
        emptyDescription="Try a different search or filter, or record a return from the New Return tab."
        hidePrint
        toolbarActions={(
          <Row gap={2} wrap>
            <Button id="btnExportReturns" size="sm" variant="outline" startIcon={<Icon as={FileSpreadsheet} />} disabled={!data || data.page.totalCount === 0} loading={exportReturns.isPending} onClick={download}>Export To Excel</Button>
          </Row>
        )}
        server={{ total: data?.page.totalCount ?? 0, state, onStateChange: setState }}
      />
      <ReturnDetailModal returnId={returnId} pageTitle={pageTitle} onClose={() => { setReturnId(undefined) }} />
    </Stack>
  )
  //#endregion
}
