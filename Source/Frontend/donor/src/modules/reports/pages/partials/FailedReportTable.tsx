import { useMemo } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, type TableState } from '@app/components/dataTable'
import { Show, Stack } from '@app/components/layout'
import { Alert } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { formatMoney } from '@app/utilities/money'
import { formatPhoneDisplay } from '@app/utilities/phoneFormat'
import { EventOrCategoryCell } from '../../components/EventOrCategoryCell'
import { ReportTotal } from '../../components/ReportTotal'
import { useFailedDonationReport } from '../../hooks/useReports'
import type { FailedReportFilter, FailedReportRow } from '../../types/Report.types'
import { FAILED_REPORT_LIST_IDS, orDash, paymentTypeLabel, toPageQuery } from '../../utils/reportUtils'

interface FailedReportTableProps {
  /** The applied tab and dates. */
  filter: FailedReportFilter
  state: TableState
  onStateChange: (state: TableState) => void
  pageTitle: string
}

/**
 * One tab of the Admin Failed Donations report, paged, sorted (`date` default newest first, `donor`, `amount`) and searched (donor name) on the
 * server, with the grand total. Online Donations: Donor Name, Email, Phone Number, Event Name, Group Name, Donated On, Payment Type, Payment
 * Status, Failed Reason, Amount. Check Donations: Donor Name, Email, Phone Number, Event Name, Group Name, Donated On, Check Number, Rejected
 * Reason, Amount. Organisation donations carry the "Organization" badge.
 */
export function FailedReportTable({ filter, state, onStateChange, pageTitle }: FailedReportTableProps) {
  //#region States
  const { data, isLoading, isFetching, error } = useFailedDonationReport({ ...toPageQuery(state), ...filter })
  const isOnline = filter.listKind === FAILED_REPORT_LIST_IDS.online
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<FailedReportRow>[]>(() => [
    { id: 'donor', header: 'Donor Name', accessorFn: (row) => orDash(row.donorName) },
    { id: 'email', header: 'Email', accessorFn: (row) => orDash(row.email), enableSorting: false },
    { id: 'phone', header: 'Phone Number', accessorFn: (row) => orDash(formatPhoneDisplay(row.phoneNumber)), enableSorting: false, meta: { nowrap: true } },
    { id: 'event', header: 'Event Name', accessorFn: (row) => orDash(row.eventName ?? row.categoryName), cell: ({ row }) => <EventOrCategoryCell row={row.original} />, enableSorting: false },
    { id: 'group', header: 'Group Name', accessorFn: (row) => orDash(row.groupName), enableSorting: false },
    { id: 'date', header: 'Donated On', accessorFn: (row) => formatDate(row.donatedOn) },
    ...(isOnline
      ? [
          { id: 'paymentType', header: 'Payment Type', accessorFn: (row: FailedReportRow) => paymentTypeLabel(row.paymentType), enableSorting: false },
          { id: 'paymentStatus', header: 'Payment Status', accessorFn: (row: FailedReportRow) => orDash(row.paymentStatusName), enableSorting: false },
          { id: 'failedReason', header: 'Failed Reason', accessorFn: (row: FailedReportRow) => orDash(row.failedReason), enableSorting: false },
        ]
      : [
          { id: 'chequeNumber', header: 'Check Number', accessorFn: (row: FailedReportRow) => orDash(row.chequeNumber), enableSorting: false },
          { id: 'failedReason', header: 'Rejected Reason', accessorFn: (row: FailedReportRow) => orDash(row.failedReason), enableSorting: false },
        ]),
    { id: 'amount', header: 'Amount', accessorFn: (row) => formatMoney(row.amount), meta: { align: 'right' } },
  ], [isOnline])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id={isOnline ? 'tblFailedOnlineReport' : 'tblFailedChequeReport'}
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.recordId)}
        loading={isLoading || isFetching}
        emptyTitle={isOnline ? 'No Failed Online Donations' : 'No Rejected Checks'}
        emptyDescription="Try different dates."
        server={{ total: data?.totalCount ?? 0, state, onStateChange }}
      />
      <ReportTotal id="txtGrandTotal" label="Grand Total" amount={data?.totalAmount} />
    </Stack>
  )
  //#endregion
}
