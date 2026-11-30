import { useMemo } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable } from '@app/components/dataTable'
import { Show, Stack } from '@app/components/layout'
import { Alert, Modal } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { formatMoney } from '@app/utilities/money'
import { idToText } from '@app/utilities/valueConvert'
import { DonationTotal } from '../../components/DonationTotal'
import { useOnlineHistory } from '../../hooks/useDonations'
import type { OnlineHistoryItem, OnlineHistoryQuery } from '../../types/Donation.types'
import { orDash } from '../../utils/donationUtils'

interface OnlineHistoryModalProps {
  /** The Online Cash row (donor, group, event) and the list's dates; `undefined` closes the dialog. */
  query: OnlineHistoryQuery | undefined
  pageTitle: string
  onClose: () => void
}

/** Donation History (legacy dialog of "Funds Given"): the paid online donations behind one Online Cash row, oldest first, returned whole, with the grand total. */
export function OnlineHistoryModal({ query, pageTitle, onClose }: OnlineHistoryModalProps) {
  //#region Hooks
  const history = useOnlineHistory(query)
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<OnlineHistoryItem>[]>(() => [
    { id: 'donatedOn', header: 'Donated On', accessorFn: (row) => formatDate(row.donatedOn), enableSorting: false },
    { id: 'paymentMethod', header: 'Transaction Type', accessorFn: (row) => orDash(row.paymentMethod), enableSorting: false },
    { id: 'amount', header: 'Donated Amount', accessorFn: (row) => formatMoney(row.amount), enableSorting: false, meta: { align: 'right' } },
  ], [])
  //#endregion

  //#region Render
  return (
    <Modal id="dlgDonationHistory" open={query !== undefined} onClose={onClose} title="Donation History" size="lg">
      <Stack gap={4}>
        <Show when={history.error}>
          <Alert tone="danger" title={pageTitle}>{errorMessage(history.error)}</Alert>
        </Show>
        <DataTable
          id="tblDonationHistory"
          columns={columns}
          data={history.data?.items ?? []}
          getRowId={(row) => idToText(row.donationId)}
          loading={history.isLoading}
          searchable={false}
          columnMenu={false}
          emptyTitle="No Donations Found"
        />
        <DonationTotal id="txtDonationHistoryTotal" label="Grand Total" amount={history.data?.totalAmount} />
      </Stack>
    </Modal>
  )
  //#endregion
}
