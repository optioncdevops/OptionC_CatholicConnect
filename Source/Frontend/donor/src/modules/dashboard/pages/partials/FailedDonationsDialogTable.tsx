import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { Show, Stack } from '@app/components/layout'
import { Alert } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { formatMoney } from '@app/utilities/money'
import { useDashboardFailedDonations } from '../../hooks/useDashboard'
import type { DashboardFailedDonation } from '../../types/Dashboard.types'
import { FAILED_LIST_IDS, orDash, toPageQuery } from '../../utils/dashboardUtils'

interface FailedDonationsDialogTableProps {
  /** The tab: 1 Online Donations, 2 Inhand Checks. */
  listKind: number
  pageTitle: string
}

/**
 * One tab of the failed donations dialog, paged, sorted (`date`, the default newest first, `event`, `amount`) and searched on the server, with
 * the columns of the Failed Donations page of phase 3 (an organisation donation shows "Organization").
 */
export function FailedDonationsDialogTable({ listKind, pageTitle }: FailedDonationsDialogTableProps) {
  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const { data, isLoading, isFetching, error } = useDashboardFailedDonations({ ...toPageQuery(state), listKind })
  const isOnline = listKind === FAILED_LIST_IDS.online
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<DashboardFailedDonation>[]>(() => [
    { id: 'event', header: 'Event Name', accessorFn: (row) => (row.eventId > 0 ? orDash(row.eventName) : 'Organization') },
    { id: 'category', header: 'Donation Category', accessorFn: (row) => orDash(row.categoryName), enableSorting: false },
    ...(isOnline
      ? [
          { id: 'referenceId', header: 'Reference Id', accessorFn: (row: DashboardFailedDonation) => orDash(row.referenceId), enableSorting: false },
          { id: 'failedReason', header: 'Failed Reason', accessorFn: (row: DashboardFailedDonation) => orDash(row.failedReason), enableSorting: false },
          { id: 'date', header: 'Failed Date', accessorFn: (row: DashboardFailedDonation) => formatDate(row.failedOn) },
        ]
      : [
          { id: 'date', header: 'Check Date', accessorFn: (row: DashboardFailedDonation) => formatDate(row.chequeDate) },
          { id: 'chequeNumber', header: 'Check Number', accessorFn: (row: DashboardFailedDonation) => orDash(row.chequeNumber), enableSorting: false },
          { id: 'failedReason', header: 'Reason', accessorFn: (row: DashboardFailedDonation) => orDash(row.failedReason), enableSorting: false },
        ]),
    { id: 'amount', header: isOnline ? 'Amount' : 'Check Amount', accessorFn: (row) => formatMoney(row.amount), meta: { align: 'right' } },
  ], [isOnline])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id={isOnline ? 'tblDialogFailedOnline' : 'tblDialogFailedCheques'}
        level="secondary"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.recordId)}
        loading={isLoading || isFetching}
        searchPlaceholder="Search event or organization"
        columnMenu={false}
        emptyTitle={isOnline ? 'No Failed Online Donations' : 'No Rejected Checks'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
    </Stack>
  )
  //#endregion
}
