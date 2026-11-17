import { useMemo, useState } from 'react'
import { HandCoins, Users } from 'lucide-react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { Show, Stack } from '@app/components/layout'
import { Alert, Badge, Icon } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { idToText } from '@app/utilities/valueConvert'
import { useDonorGroups } from '../../hooks/useDonors'
import type { DonorGroup } from '../../types/Donor.types'
import { toPageQuery } from '../../utils/donorUtils'
import { GroupDonationsModal } from './GroupDonationsModal'
import { GroupMembersModal } from './GroupMembersModal'

/** The Group Donors tab of Donor Details (legacy group grid): the organisation's groups, paged on the server (sort keys `name`, `created`); a row opens its members; Donations opens the donations made for the group. */
export function DonorGroupsTable({ pageTitle }: { pageTitle: string }) {
  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [membersOf, setMembersOf] = useState<DonorGroup | null>(null)
  const [donationsOf, setDonationsOf] = useState<DonorGroup | null>(null)
  const { data, isLoading, isFetching, error } = useDonorGroups(toPageQuery(state))
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<DonorGroup>[]>(() => [
    { id: 'name', header: 'Group Name', accessorKey: 'groupName' },
    {
      id: 'type',
      header: 'Type',
      enableSorting: false,
      accessorFn: (row) => (row.isFamilyGroup ? 'Family' : 'Group'),
      cell: ({ row }) => <Badge tone={row.original.isFamilyGroup ? 'info' : 'neutral'}>{row.original.isFamilyGroup ? 'Family' : 'Group'}</Badge>,
    },
    { id: 'purpose', header: 'Purpose', accessorFn: (row) => row.purpose ?? '-', enableSorting: false },
    { id: 'members', header: 'Active Members', accessorKey: 'activeMemberCount', enableSorting: false, meta: { align: 'right' } },
    { id: 'created', header: 'Created Date', accessorFn: (row) => formatDate(row.createdDate) },
    actionsColumn<DonorGroup>((row) => [
      { key: 'members', id: 'menuItemGroupMembers', label: 'View Members', icon: <Icon as={Users} />, onSelect: () => { setMembersOf(row) } },
      { key: 'donations', id: 'menuItemGroupDonations', label: 'Donations', icon: <Icon as={HandCoins} />, onSelect: () => { setDonationsOf(row) } },
    ]),
  ], [])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblDonorGroups"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => idToText(row.groupId)}
        loading={isLoading || isFetching}
        searchPlaceholder="Search by group name..."
        exportFileName="donor-groups"
        onRowClick={setMembersOf}
        emptyTitle="No Groups Found"
        emptyDescription="Groups appear here when donors of the organization create them."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <GroupMembersModal group={membersOf} pageTitle={pageTitle} onClose={() => { setMembersOf(null) }} />
      <GroupDonationsModal group={donationsOf} pageTitle={pageTitle} onClose={() => { setDonationsOf(null) }} />
    </Stack>
  )
  //#endregion
}
