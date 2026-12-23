import { FigureBand } from '@app/components/portal'
import { useMemo, useState } from 'react'
import { Eye, FileSpreadsheet, Filter, Wallet, CreditCard, CircleX, Undo2, TriangleAlert, RotateCcw } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { InputField, Select } from '@app/components/formControls'
import { FilterAction, FilterBar, Row, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, Icon } from '@app/components/ui'
import { notify } from '@app/components/feedback'
import { saveFile } from '@app/utilities/fileDownload'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { usePayments, usePaymentsExport } from '../../hooks/useStorePayment'
import type { StorePaymentRow } from '../../types/StorePayment.types'
import { STORE_ATTEMPT_STATUS_OPTIONS, STORE_ATTEMPT_STATUS_VIEW, STORE_PAYMENT_FAILURE_LABEL, STORE_PAYMENTS_EXPORT_FILE, emptyStorePaymentFilters, toPaymentQuery } from '../../utils/storePaymentUtils'
import { moneyText } from '../../utils/storeSalesUtils'
import { paymentDateRangeError } from '../../validators/StorePayment.validator'
import { PaymentDetailModal } from './PaymentDetailModal'

export interface PaymentQueueTabProps {
  pageTitle: string
  /** True with Read/Write on the Store Online Payment feature (126) and on Store Returns (121): refunds can be requested, sent again or closed by hand. */
  canRefund: boolean
}

/**
 * The Payment Queue (feature 126): the cards by status, the payments of the parish newest first (search by order number `O-`, payment number `PA-` or the first letters of the member's
 * name; filters Status and a day range), bound on the server, with the payment dialog where the office sees the events, the refunds and the history. Staff with Read Only see the data and no action.
 */
export function PaymentQueueTab({ pageTitle, canRefund }: PaymentQueueTabProps) {
  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [filters, setFilters] = useState(emptyStorePaymentFilters)
  const [attemptId, setAttemptId] = useState<number>()
  const rangeError = paymentDateRangeError(filters.dateFrom, filters.dateTo)
  const query = toPaymentQuery(rangeError ? { ...filters, dateFrom: '', dateTo: '' } : filters, state)
  const { data, isLoading, isFetching, error } = usePayments(query)
  const exportPayments = usePaymentsExport()
  const hasFilter = filters.attemptStatus !== '' || filters.dateFrom !== '' || filters.dateTo !== ''
  const cards = data?.cards
  //#endregion

  //#region Handlers
  const changeFilters = (patch: Partial<typeof filters>) => {
    setFilters((current) => ({ ...current, ...patch }))
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

  const download = () => {
    exportPayments.mutate(query, { onSuccess: (file) => { saveFile(file, STORE_PAYMENTS_EXPORT_FILE) }, onError: (e) => { notify.failure(pageTitle, e) } })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<StorePaymentRow>[]>(() => [
    { id: 'date', header: 'Started On', accessorFn: (row) => formatUtcDateTime(row.createdAt) },
    { id: 'number', header: 'Payment Number', accessorKey: 'paymentNumber', enableSorting: false },
    { id: 'order', header: 'Order Number', accessorKey: 'orderNumber', enableSorting: false },
    { id: 'member', header: 'Member', accessorKey: 'memberName', enableSorting: false },
    { id: 'amount', header: 'Amount', accessorFn: (row) => moneyText(row.amount, row.currency) },
    {
      id: 'status',
      header: 'Status',
      accessorFn: (row) => row.status,
      cell: ({ row }) => (
        <Stack gap={1}>
          <Badge tone={STORE_ATTEMPT_STATUS_VIEW[row.original.status]?.tone ?? 'neutral'}>{STORE_ATTEMPT_STATUS_VIEW[row.original.status]?.label ?? '-'}</Badge>
          {row.original.failureCode ? <Badge tone="danger">{STORE_PAYMENT_FAILURE_LABEL[row.original.failureCode] ?? '-'}</Badge> : null}
          {row.original.isExtra ? <Badge tone="warning">Extra Payment</Badge> : null}
          {row.original.hasMismatch ? <Badge tone="danger">Amount Mismatch</Badge> : null}
        </Stack>
      ),
    },
    { id: 'refunded', header: 'Refunded', enableSorting: false, accessorFn: (row) => (row.refundedAmount > 0 || row.openRefundCount > 0 ? `${moneyText(row.refundedAmount, row.currency)}${row.openRefundCount > 0 ? ` (${String(row.openRefundCount)} Open)` : ''}` : '-') },
    actionsColumn<StorePaymentRow>((row) => [{ key: 'view', id: 'menuItemViewPayment', label: 'View Payment', icon: <Icon as={Eye} />, onSelect: () => { setAttemptId(row.attemptId) } }], (row) => row.paymentNumber),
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
      <FigureBand
        id="secPaymentQueueTabFigures"
        items={[
          { id: 'crdPaymentQueueAwaitingPayment', label: 'Awaiting Payment', value: String(cards?.awaitingCount ?? 0), icon: <Icon as={Wallet} />, tone: 'warning', zero: (cards?.awaitingCount ?? 0) === 0 },
          { id: 'crdPaymentQueuePaid', label: 'Paid', value: String(cards?.paidCount ?? 0), icon: <Icon as={CreditCard} />, tone: 'primary', zero: (cards?.paidCount ?? 0) === 0 },
          { id: 'crdPaymentQueueFailed', label: 'Failed', value: String(cards?.failedCount ?? 0), icon: <Icon as={CircleX} />, tone: 'danger', zero: (cards?.failedCount ?? 0) === 0 },
          { id: 'crdPaymentQueueRefundPending', label: 'Refund Pending', value: String(cards?.refundPendingCount ?? 0), icon: <Icon as={Undo2} />, tone: 'info', zero: (cards?.refundPendingCount ?? 0) === 0 },
          { id: 'crdPaymentQueueManualRefundNeeded', label: 'Manual Refund Needed', value: String(cards?.manualPendingCount ?? 0), icon: <Icon as={TriangleAlert} />, tone: 'danger', zero: (cards?.manualPendingCount ?? 0) === 0 },
          { id: 'crdPaymentQueueDisputedOrReversed', label: 'Disputed Or Reversed', value: String((cards?.disputedCount ?? 0) + (cards?.reversedCount ?? 0)), icon: <Icon as={RotateCcw} />, tone: 'danger', zero: (cards?.disputedCount ?? 0) + (cards?.reversedCount ?? 0) === 0 },
        ]}
      />
      <FilterBar tight>
        <Select id="filterPaymentStatus" label="Status" placeholder="All Payment Statuses" value={filters.attemptStatus} onChange={(value) => { changeFilters({ attemptStatus: value ?? '' }) }} options={STORE_ATTEMPT_STATUS_OPTIONS} />
        <InputField id="dtpPaymentFrom" label="From" type="date" placeholder="Select start date" value={filters.dateFrom} onChange={(e) => { changeFilters({ dateFrom: e.target.value }) }} />
        <InputField id="dtpPaymentTo" label="To" type="date" placeholder="Select end date" value={filters.dateTo} onChange={(e) => { changeFilters({ dateTo: e.target.value }) }} />
        <FilterAction>
          <Button id="btnClearPaymentFilters" variant="outline" startIcon={<Icon as={Filter} />} disabled={!hasFilter} onClick={() => { setFilters(emptyStorePaymentFilters()); setState((current) => ({ ...current, pageIndex: 0 })) }}>Clear Filters</Button>
        </FilterAction>
      </FilterBar>
      <DataTable
        id="tblPayments"
        columns={columns}
        data={data?.page.items ?? []}
        getRowId={(row) => String(row.attemptId)}
        loading={isLoading || isFetching}
        emptyTitle="No Payments Found"
        emptyDescription="Try a different search or filter. Payments members start from My Cart or My Orders appear here."
        hidePrint
        toolbarActions={(
          <Row gap={2} wrap>
            <Button id="btnExportPayments" size="sm" variant="outline" startIcon={<Icon as={FileSpreadsheet} />} disabled={!data || data.page.totalCount === 0} loading={exportPayments.isPending} onClick={download}>Export To Excel</Button>
          </Row>
        )}
        server={{ total: data?.page.totalCount ?? 0, state, onStateChange: setState }}
      />
      <PaymentDetailModal attemptId={attemptId} pageTitle={pageTitle} canRefund={canRefund} onClose={() => { setAttemptId(undefined) }} />
    </Stack>
  )
  //#endregion
}
