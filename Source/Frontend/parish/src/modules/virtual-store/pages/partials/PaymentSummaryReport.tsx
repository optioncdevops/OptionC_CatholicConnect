import { useMemo, useState } from 'react'
import { FileSpreadsheet, Filter, ArrowDown, Undo2, Wallet } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { InputField } from '@app/components/formControls'
import { FilterAction, FilterBar, Row, Show, Stack } from '@app/components/layout'
import { FigureBand } from '@app/components/portal'
import { Alert, Button, Icon } from '@app/components/ui'
import { saveFile } from '@app/utilities/fileDownload'
import { usePaymentSummary, usePaymentSummaryExport } from '../../hooks/useStoreSales'
import type { StorePaymentSummaryRow } from '../../types/StoreSales.types'
import { STORE_PAYMENT_METHOD_LABEL, STORE_SALES_EXPORT_FILE, moneyText, toPeriodQuery } from '../../utils/storeSalesUtils'
import { STORE_PAYMENT_METHOD } from '../../validators/StoreSales.validator'

export interface PaymentSummaryReportProps {
  pageTitle: string
}

/**
 * The Payment Summary report (feature 122, the Admin and the Pastor by default): for each payment method (Cash, Card, Check, Other) the payments received, the refunds paid back and the
 * net amount in the period (this month up to today by default), with the totals and Export To Excel. The four methods are a short fixed list, so the table is not paged.
 */
export function PaymentSummaryReport({ pageTitle }: PaymentSummaryReportProps) {
  //#region Hooks
  const exportPayments = usePaymentSummaryExport()
  //#endregion

  //#region States
  const [dateFrom, setDateFrom] = useState('')
  const [dateTo, setDateTo] = useState('')
  const query = toPeriodQuery(dateFrom, dateTo)
  const { data, isLoading, isFetching, error } = usePaymentSummary(query)
  const totals = data?.totals
  //#endregion

  //#region Handlers
  const download = () => {
    exportPayments.mutate(query, { onSuccess: (file) => { saveFile(file, STORE_SALES_EXPORT_FILE.payments) }, onError: (e) => { notify.failure(pageTitle, e) } })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<StorePaymentSummaryRow>[]>(() => [
    { id: 'method', header: 'Payment Method', accessorFn: (row) => STORE_PAYMENT_METHOD_LABEL[row.method] ?? '-' },
    { id: 'payments', header: 'Payments', accessorKey: 'paymentsCount' },
    { id: 'received', header: 'Received', accessorFn: (row) => moneyText(row.received, null) },
    { id: 'refunds', header: 'Refunds', accessorFn: (row) => moneyText(row.refunds, null) },
    { id: 'net', header: 'Net', accessorFn: (row) => moneyText(row.net, null) },
  ], [])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <Alert id="txtPaymentSummaryNote" tone="info">Leave the dates empty for this month up to today. Net = Received - Refunds.</Alert>
      <FilterBar>
        <InputField id="dtpPaymentSummaryFrom" label="From" type="date" placeholder="Select start date" value={dateFrom} onChange={(e) => { setDateFrom(e.target.value) }} />
        <InputField id="dtpPaymentSummaryTo" label="To" type="date" placeholder="Select end date" value={dateTo} onChange={(e) => { setDateTo(e.target.value) }} />
        <FilterAction>
          <Button id="btnClearPaymentSummaryFilters" variant="outline" startIcon={<Icon as={Filter} />} disabled={dateFrom === '' && dateTo === ''} onClick={() => { setDateFrom(''); setDateTo('') }}>Clear Filters</Button>
        </FilterAction>
      </FilterBar>
      <FigureBand
        id="secPaymentSummaryFigures"
        items={[
          { id: 'cardPaymentSummaryReceived', label: 'Received', value: moneyText(totals?.received ?? 0, null), icon: <Icon as={ArrowDown} />, tone: 'success', zero: (totals?.received ?? 0) === 0 },
          { id: 'cardPaymentSummaryRefunds', label: 'Refunds', value: moneyText(totals?.refunds ?? 0, null), icon: <Icon as={Undo2} />, tone: 'danger', zero: (totals?.refunds ?? 0) === 0 },
          { id: 'cardPaymentSummaryNet', label: 'Net', value: moneyText(totals?.net ?? 0, null), icon: <Icon as={Wallet} />, tone: 'primary', zero: (totals?.net ?? 0) === 0 },
        ]}
      />
      <DataTable
        id="tblPaymentSummary"
        columns={columns}
        data={(data?.rows ?? []).filter((row) => row.method === STORE_PAYMENT_METHOD.card)}
        getRowId={(row) => String(row.method)}
        loading={isLoading || isFetching}
        searchable={false}
        hidePrint
        emptyTitle="No Payments In This Period"
        emptyDescription="No payment was recorded in the period. Try a different period."
        toolbarActions={(
          <Row gap={2} wrap>
            <Button id="btnExportPaymentSummary" size="sm" variant="outline" startIcon={<Icon as={FileSpreadsheet} />} disabled={!data || data.rows.length === 0} loading={exportPayments.isPending} onClick={download}>Export To Excel</Button>
          </Row>
        )}
      />
    </Stack>
  )
  //#endregion
}
