import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { Show, Stack } from '@app/components/layout'
import { Alert, LinkButton } from '@app/components/ui'
import { formatMoney } from '@app/utilities/money'
import { DonationTotal } from '../../components/DonationTotal'
import { useOnlineDonations } from '../../hooks/useDonations'
import type { DonationListFilter, DonationListQuery, OnlineDonation, OnlineHistoryQuery } from '../../types/Donation.types'
import { onlineEventName, onlineRowKey, orDash, toHistoryQuery, toPageQuery } from '../../utils/donationUtils'
import { OnlineHistoryModal } from './OnlineHistoryModal'

interface OnlineDonationsTableProps {
  /** The applied filters of the list. */
  filter: DonationListFilter
  pageTitle: string
  /** False when the Admin may only read: no Void / Refund in the Donation History. */
  canWrite: boolean
  /** Opens the single donor view of a donor. */
  onOpenDonor: (donorId: number) => void
}

/**
 * The Online Cash tab of Donation Details (legacy online grid): paid online donations summed per donor and event (Individual) or per group,
 * member and event (Group), paged and sorted on the server (`event`, the default, `donor`, `amount`), with the total of the whole filter.
 * Funds Given opens the Donation History of the row (with Void / Refund per payment).
 */
export function OnlineDonationsTable({ filter, pageTitle, canWrite, onOpenDonor }: OnlineDonationsTableProps) {
  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [history, setHistory] = useState<OnlineHistoryQuery>()
  const query: DonationListQuery = { ...toPageQuery(state), ...filter }
  const { data, isLoading, isFetching, error } = useOnlineDonations(query)
  const isGroup = filter.donorTypeId === 2
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<OnlineDonation>[]>(() => [
    { id: 'event', header: 'Event Name', accessorFn: (row) => onlineEventName(row) },
    ...(isGroup ? [{ id: 'groupName', header: 'Group Name', accessorFn: (row: OnlineDonation) => orDash(row.groupName), enableSorting: false }] : []),
    {
      id: 'donor',
      header: 'Donor Name',
      accessorFn: (row) => orDash(row.donorName),
      cell: ({ row }) => (row.original.donorId > 0 && row.original.donorName
        ? <LinkButton id={`lnkOnlineDonor${row.id}`} onClick={() => { onOpenDonor(row.original.donorId) }}>{row.original.donorName}</LinkButton>
        : orDash(row.original.donorName)),
    },
    { id: 'email', header: 'Email', accessorFn: (row) => orDash(row.email), enableSorting: false },
    {
      id: 'amount',
      header: 'Funds Given',
      meta: { align: 'right' },
      accessorFn: (row) => formatMoney(row.amount),
      cell: ({ row }) => (
        <LinkButton id={`lnkFundsGiven${row.id}`} onClick={() => { setHistory(toHistoryQuery(row.original, filter)) }}>{formatMoney(row.original.amount)}</LinkButton>
      ),
    },
  ], [isGroup, filter, onOpenDonor])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblOnlineDonations"
        columns={columns}
        data={data?.items ?? []}
        getRowId={onlineRowKey}
        loading={isLoading || isFetching}
        searchable={false}
        exportFileName="online-donations"
        emptyTitle="No Online Donations Found"
        emptyDescription="Try different filters or dates."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <DonationTotal id="txtTotalOnline" label="Total" amount={data?.totalAmount} />
      <OnlineHistoryModal query={history} pageTitle={pageTitle} canWrite={canWrite} onClose={() => { setHistory(undefined) }} />
    </Stack>
  )
  //#endregion
}
