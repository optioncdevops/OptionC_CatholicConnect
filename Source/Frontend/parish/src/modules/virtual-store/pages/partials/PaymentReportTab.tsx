import { useMemo, useState } from 'react'
import { Filter, CreditCard, Undo2, Wallet, CircleX } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable } from '@app/components/dataTable'
import { InputField } from '@app/components/formControls'
import { FilterAction, FilterBar, Show, Stack } from '@app/components/layout'
import { FigureBand } from '@app/components/portal'
import { Alert, Button, Icon } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { usePaymentReport } from '../../hooks/useStorePayment'
import type { StorePaymentReportDay } from '../../types/StorePayment.types'
import { toPaymentReportQuery } from '../../utils/storePaymentUtils'
import { moneyText } from '../../utils/storeSalesUtils'
import { paymentDateRangeError } from '../../validators/StorePayment.validator'

export interface PaymentReportTabProps {
  pageTitle: string
}

/**
 * The Payment Report (feature 126): for a day range (the last 30 days by default, at most a year) the card payments received, the refunds paid back, the net amount and the failed payments,
 * by day and in total. Card is the only method the store takes online, so the figures are by status (paid, refunded, failed).
 */
export function PaymentReportTab({ pageTitle }: PaymentReportTabProps) {
  //#region States
  const [dateFrom, setDateFrom] = useState('')
  const [dateTo, setDateTo] = useState('')
  const rangeError = paymentDateRangeError(dateFrom, dateTo)
  const { data, isLoading, isFetching, error } = usePaymentReport(rangeError ? toPaymentReportQuery('', '') : toPaymentReportQuery(dateFrom, dateTo))
  const totals = data?.totals
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<StorePaymentReportDay>[]>(() => [
    { id: 'day', header: 'Day', accessorFn: (row) => formatDate(row.day) },
    { id: 'paid', header: 'Paid', accessorFn: (row) => `${String(row.paidCount)} - ${moneyText(row.paidAmount, null)}` },
    { id: 'refunded', header: 'Refunded', accessorFn: (row) => `${String(row.refundedCount)} - ${moneyText(row.refundedAmount, null)}` },
    { id: 'net', header: 'Net', accessorFn: (row) => moneyText(row.netAmount, null) },
    { id: 'failed', header: 'Failed Payments', accessorKey: 'failedCount' },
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
      <Alert id="txtPaymentReportNote" tone="info">Leave the dates empty for the last 30 days. Days are UTC days. Net = Paid - Refunded.</Alert>
      <FilterBar>
        <InputField id="dtpPaymentReportFrom" label="From" type="date" placeholder="Select start date" value={dateFrom} onChange={(e) => { setDateFrom(e.target.value) }} />
        <InputField id="dtpPaymentReportTo" label="To" type="date" placeholder="Select end date" value={dateTo} onChange={(e) => { setDateTo(e.target.value) }} />
        <FilterAction>
          <Button id="btnClearPaymentReportFilters" variant="outline" startIcon={<Icon as={Filter} />} disabled={dateFrom === '' && dateTo === ''} onClick={() => { setDateFrom(''); setDateTo('') }}>Clear Filters</Button>
        </FilterAction>
      </FilterBar>
      <FigureBand
        id="secPaymentFigures"
        items={[
          { id: 'cardPaymentPaid', label: 'Paid', value: moneyText(totals?.paidAmount ?? 0, null), icon: <Icon as={CreditCard} />, tone: 'success', hint: `${String(totals?.paidCount ?? 0)} Payments`, zero: (totals?.paidAmount ?? 0) === 0 },
          { id: 'cardPaymentRefunded', label: 'Refunded', value: moneyText(totals?.refundedAmount ?? 0, null), icon: <Icon as={Undo2} />, tone: 'danger', hint: `${String(totals?.refundedCount ?? 0)} Refunds`, zero: (totals?.refundedAmount ?? 0) === 0 },
          { id: 'cardPaymentNet', label: 'Net', value: moneyText(totals?.netAmount ?? 0, null), icon: <Icon as={Wallet} />, tone: 'primary', zero: (totals?.netAmount ?? 0) === 0 },
          { id: 'cardPaymentFailed', label: 'Failed Payments', value: String(totals?.failedCount ?? 0), icon: <Icon as={CircleX} />, tone: 'warning', zero: (totals?.failedCount ?? 0) === 0 },
        ]}
      />
      <DataTable
        id="tblPaymentReport"
        columns={columns}
        data={data?.days ?? []}
        getRowId={(row) => row.day}
        loading={isLoading || isFetching}
        searchable={false}
        hidePrint
        emptyTitle="No Payments In This Period"
        emptyDescription="No payment was recorded in the period. Try a different period."
      />
    </Stack>
  )
  //#endregion
}
