import { useMemo, useState } from 'react'
import { Ban, Check } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { actionsColumn, DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Show, Stack } from '@app/components/layout'
import { Alert, Badge, ConfirmDialog, Icon, LinkButton } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { formatMoney } from '@app/utilities/money'
import { idToText } from '@app/utilities/valueConvert'
import { DonationTotal } from '../../components/DonationTotal'
import { useCheques, useSetChequeStatus } from '../../hooks/useDonations'
import type { Cheque, DonationListFilter, DonationListQuery } from '../../types/Donation.types'
import { canChangeCheque, chequeStatusLabel, chequeStatusTone, eventOrCategory, orDash, toPageQuery } from '../../utils/donationUtils'
import { ChequeRejectModal } from './ChequeRejectModal'

interface ChequesTableProps {
  /** The applied filters of the list. */
  filter: DonationListFilter
  pageTitle: string
  /** False when the Admin may only read: no Approve or Reject. */
  canWrite: boolean
  /** Opens the single donor view of a donor. */
  onOpenDonor: (donorId: number) => void
}

/**
 * The Checks Cleared tab of Donation Details (legacy cheque grid): every cheque in any status, paged and sorted on the server (`submitted`, the
 * default newest first, `donor`, `amount`, `status`), with the total of the whole filter. A Submitted cheque can be approved (confirmed) or
 * rejected with a reason; the list refreshes and the API's message is shown.
 */
export function ChequesTable({ filter, pageTitle, canWrite, onOpenDonor }: ChequesTableProps) {
  //#region Hooks
  const setStatus = useSetChequeStatus()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [toApprove, setToApprove] = useState<Cheque | null>(null)
  const [toReject, setToReject] = useState<Cheque | null>(null)
  const query: DonationListQuery = { ...toPageQuery(state), ...filter }
  const { data, isLoading, isFetching, error } = useCheques(query)
  const isGroup = filter.donorTypeId === 2
  //#endregion

  //#region Handlers
  const confirmApprove = () => {
    if (!toApprove) return
    setStatus.mutate({ chequeId: toApprove.chequeId, approve: true, reason: '' }, {
      onSuccess: (result) => { notify.result(pageTitle, result); setToApprove(null) },
      onError: (e) => { notify.failure(pageTitle, e); setToApprove(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<Cheque>[]>(() => {
    const action = actionsColumn<Cheque>((row) => (canChangeCheque(row)
      ? [
          { key: 'approve', id: 'menuItemApproveCheck', label: 'Approve', icon: <Icon as={Check} />, onSelect: () => { setToApprove(row) } },
          { key: 'reject', id: 'menuItemRejectCheck', label: 'Reject', icon: <Icon as={Ban} />, tone: 'danger' as const, onSelect: () => { setToReject(row) } },
        ]
      : []))
    return [
      ...(canWrite ? [action] : []),
      { id: 'event', header: 'Event / Category', accessorFn: (row) => eventOrCategory(row), enableSorting: false },
      ...(isGroup ? [{ id: 'groupName', header: 'Group Name', accessorFn: (row: Cheque) => orDash(row.groupName), enableSorting: false }] : []),
      {
        id: 'donor',
        header: 'Donor Name',
        accessorFn: (row) => orDash(row.donorName),
        cell: ({ row }) => (row.original.donorId > 0 && row.original.donorName
          ? <LinkButton id={`lnkChequeDonor${row.id}`} onClick={() => { onOpenDonor(row.original.donorId) }}>{row.original.donorName}</LinkButton>
          : orDash(row.original.donorName)),
      },
      { id: 'email', header: 'Email', accessorFn: (row) => orDash(row.email), enableSorting: false },
      { id: 'chequeNumber', header: 'Check Number', accessorFn: (row) => orDash(row.chequeNumber), enableSorting: false },
      { id: 'submitted', header: 'Submitted', accessorFn: (row) => formatDate(row.submittedOn) },
      { id: 'chequeDate', header: 'Check Date', accessorFn: (row) => formatDate(row.chequeDate), enableSorting: false },
      { id: 'description', header: 'Description', accessorFn: (row) => orDash(row.description), enableSorting: false },
      { id: 'amount', header: 'Amount', accessorFn: (row) => formatMoney(row.amount), meta: { align: 'right' } },
      {
        id: 'status',
        header: 'Status',
        accessorFn: (row) => chequeStatusLabel(row.statusId),
        cell: ({ row }) => <Badge tone={chequeStatusTone(row.original.statusId)}>{chequeStatusLabel(row.original.statusId)}</Badge>,
      },
      { id: 'reason', header: 'Reason', accessorFn: (row) => orDash(row.reason), enableSorting: false },
    ]
  }, [canWrite, isGroup, onOpenDonor])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblCheques"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => idToText(row.chequeId)}
        loading={isLoading || isFetching}
        searchable={false}
        exportFileName="checks"
        emptyTitle="No Checks Found"
        emptyDescription="Try different filters or dates."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <DonationTotal id="txtTotalCheques" label="Total" amount={data?.totalAmount} />
      <ConfirmDialog
        id="dlgApproveCheque"
        open={toApprove !== null}
        title="Approve Check"
        message="Are you sure to approve this Check?"
        recordName={toApprove?.chequeNumber}
        confirmLabel="Approve"
        loading={setStatus.isPending}
        onConfirm={confirmApprove}
        onCancel={() => { setToApprove(null) }}
      />
      <ChequeRejectModal cheque={toReject} pageTitle={pageTitle} onClose={() => { setToReject(null) }} />
    </Stack>
  )
  //#endregion
}
