import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { Show, Stack } from '@app/components/layout'
import { Alert } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { formatMoney } from '@app/utilities/money'
import { useFailedDonations } from '../../hooks/useGiving'
import type { FailedDonation } from '../../types/Giving.types'
import { eventOrOrganization, orDash, toPageQuery } from '../../utils/givingUtils'
import { FAILED_LIST_IDS } from '../../validators/Giving.validator'

interface FailedDonationsTableProps {
  /** The tab: 1 Online Donations, 2 In-Hand Checks. */
  listKind: number
  pageTitle: string
}

/**
 * One tab of Failed Donations (legacy grids), paged, sorted (`date`, the default newest first, `event`, `amount`) and searched (event or
 * organisation name) on the server. Online Donations: Event Name, Donation Category, Reference Id, Failed Reason, Failed Date, Amount. In-Hand
 * Checks: Event Name, Donation Category, Check Date, Check Number, Reason, Check Amount.
 */
export function FailedDonationsTable({ listKind, pageTitle }: FailedDonationsTableProps) {
  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const { data, isLoading, isFetching, error } = useFailedDonations({ ...toPageQuery(state), listKind })
  const isOnline = listKind === FAILED_LIST_IDS.online
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<FailedDonation>[]>(() => [
    { id: 'event', header: 'Event Name', accessorFn: (row) => eventOrOrganization(row) },
    { id: 'category', header: 'Donation Category', accessorFn: (row) => orDash(row.categoryName), enableSorting: false },
    ...(isOnline
      ? [
          { id: 'referenceId', header: 'Reference Id', accessorFn: (row: FailedDonation) => orDash(row.referenceId), enableSorting: false },
          { id: 'failedReason', header: 'Failed Reason', accessorFn: (row: FailedDonation) => orDash(row.failedReason), enableSorting: false },
          { id: 'date', header: 'Failed Date', accessorFn: (row: FailedDonation) => formatDate(row.failedOn) },
        ]
      : [
          { id: 'date', header: 'Check Date', accessorFn: (row: FailedDonation) => formatDate(row.chequeDate) },
          { id: 'chequeNumber', header: 'Check Number', accessorFn: (row: FailedDonation) => orDash(row.chequeNumber), enableSorting: false },
          { id: 'failedReason', header: 'Reason', accessorFn: (row: FailedDonation) => orDash(row.failedReason), enableSorting: false },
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
        id={isOnline ? 'tblFailedOnline' : 'tblFailedCheques'}
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.recordId)}
        loading={isLoading || isFetching}
        searchPlaceholder="Search event or organization"
        exportFileName={isOnline ? 'failed-online-donations' : 'failed-in-hand-checks'}
        emptyTitle={isOnline ? 'No Failed Online Donations' : 'No Rejected Checks'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
    </Stack>
  )
  //#endregion
}
