import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Modal } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { formatMoney } from '@app/utilities/money'
import { useGroupDonations } from '../../hooks/useDonors'
import type { DonorGroup, GroupDonation } from '../../types/Donor.types'
import { groupDonationFor, groupDonationGiftType, groupDonationRowKey, toPageQuery } from '../../utils/donorUtils'

interface GroupDonationsModalProps {
  /** The group whose donations are shown; `null` closes the dialog. */
  group: DonorGroup | null
  pageTitle: string
  onClose: () => void
}

/** The table of the dialog; mounted only while the dialog is open, so every opening starts on page one. */
function GroupDonationsTable({ group, pageTitle }: { group: DonorGroup; pageTitle: string }) {
  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const { data, isLoading, isFetching, error } = useGroupDonations({ ...toPageQuery(state), groupId: group.groupId })
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<GroupDonation>[]>(() => [
    { id: 'memberName', header: 'Member Name', accessorFn: (row) => row.donorName || '-', enableSorting: false },
    { id: 'email', header: 'Email', accessorFn: (row) => row.email || '-', enableSorting: false },
    { id: 'eventOrCategory', header: 'Event / Category', accessorFn: (row) => groupDonationFor(row), enableSorting: false },
    { id: 'giftType', header: 'Gift Type', accessorFn: (row) => groupDonationGiftType(row), enableSorting: false },
    { id: 'date', header: 'Donated On', accessorFn: (row) => formatDate(row.donatedOn) },
    { id: 'amount', header: 'Amount', accessorFn: (row) => formatMoney(row.amount), enableSorting: false, meta: { align: 'right' } },
    { id: 'quantity', header: 'Quantity', accessorFn: (row) => row.quantity ?? '-', enableSorting: false, meta: { align: 'right' } },
  ], [])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblGroupDonations"
        columns={columns}
        data={data?.items ?? []}
        getRowId={groupDonationRowKey}
        loading={isLoading || isFetching}
        searchable={false}
        columnMenu={false}
        emptyTitle="No Donations Found"
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <Row justify="end" gap={2}>
        <Text weight="semibold">Total:</Text>
        <Text id="txtGroupDonationsTotal" weight="semibold">{formatMoney(data?.totalAmount ?? 0)}</Text>
      </Row>
    </Stack>
  )
  //#endregion
}

/** The donations made for one group of the organisation (legacy group donations modal of Donor Details): paged on the server, newest first, with the total. */
export function GroupDonationsModal({ group, pageTitle, onClose }: GroupDonationsModalProps) {
  return (
    <Modal id="dlgGroupDonations" open={group !== null} onClose={onClose} title={group?.groupName ?? 'Group Donations'} description="Group Donations" size="xl">
      {group && <GroupDonationsTable group={group} pageTitle={pageTitle} />}
    </Modal>
  )
}
