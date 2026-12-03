import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { Show, Stack } from '@app/components/layout'
import { Alert, LinkButton } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { formatMoney } from '@app/utilities/money'
import { formatPhoneDisplay } from '@app/utilities/phoneFormat'
import { DonationTotal } from '../../components/DonationTotal'
import { useInHandDonations } from '../../hooks/useDonations'
import type { DonationListFilter, DonationListQuery, InHandDonation } from '../../types/Donation.types'
import { eventOrCategory, inHandRowKey, orDash, toPageQuery, yesNo } from '../../utils/donationUtils'

interface InHandDonationsTableProps {
  /** The applied filters of the list. */
  filter: DonationListFilter
  pageTitle: string
  /** Opens the single donor view of a donor. */
  onOpenDonor: (donorId: number) => void
}

/**
 * The In-Hand Cash/Gifts tab of Donation Details (legacy in-hand grid): one row per cash donation, gift line and approved cheque, paged and
 * sorted on the server (`date`, the default newest first, `event`, `donor`, `amount`), with the total of the whole filter (a gift counts with its estimate).
 */
export function InHandDonationsTable({ filter, pageTitle, onOpenDonor }: InHandDonationsTableProps) {
  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const query: DonationListQuery = { ...toPageQuery(state), ...filter }
  const { data, isLoading, isFetching, error } = useInHandDonations(query)
  const isGroup = filter.donorTypeId === 2
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<InHandDonation>[]>(() => [
    { id: 'event', header: 'Event / Category', accessorFn: (row) => eventOrCategory(row) },
    ...(isGroup ? [{ id: 'groupName', header: 'Group Name', accessorFn: (row: InHandDonation) => orDash(row.groupName), enableSorting: false }] : []),
    {
      id: 'donor',
      header: 'Donor Name',
      accessorFn: (row) => orDash(row.donorName),
      cell: ({ row }) => (row.original.donorId > 0 && row.original.donorName
        ? <LinkButton id={`lnkInHandDonor${row.id}`} onClick={() => { onOpenDonor(row.original.donorId) }}>{row.original.donorName}</LinkButton>
        : orDash(row.original.donorName)),
    },
    { id: 'email', header: 'Email', accessorFn: (row) => orDash(row.email), enableSorting: false },
    { id: 'phone', header: 'Phone Number', accessorFn: (row) => orDash(formatPhoneDisplay(row.phoneNumber)), enableSorting: false, meta: { nowrap: true } },
    { id: 'inKind', header: 'In Kind', accessorFn: (row) => yesNo(row.isInKind), enableSorting: false },
    { id: 'gift', header: 'Gift', accessorFn: (row) => orDash(row.giftName), enableSorting: false },
    { id: 'description', header: 'Description', accessorFn: (row) => orDash(row.description), enableSorting: false },
    { id: 'date', header: 'Donated On', accessorFn: (row) => formatDate(row.donatedOn) },
    { id: 'quantity', header: 'Quantity', accessorFn: (row) => orDash(row.quantity), enableSorting: false, meta: { align: 'right' } },
    { id: 'amount', header: 'Amount', accessorFn: (row) => formatMoney(row.amount), meta: { align: 'right' } },
  ], [isGroup, onOpenDonor])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblInHandDonations"
        columns={columns}
        data={data?.items ?? []}
        getRowId={inHandRowKey}
        loading={isLoading || isFetching}
        searchable={false}
        exportFileName="in-hand-donations"
        emptyTitle="No In-Hand Donations Found"
        emptyDescription="Try different filters or dates."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <DonationTotal id="txtTotalInHand" label="Total" amount={data?.totalAmount} />
    </Stack>
  )
  //#endregion
}
