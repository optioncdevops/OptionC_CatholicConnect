import { useMemo } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable } from '@app/components/dataTable'
import { Show } from '@app/components/layout'
import { Alert, Badge, Modal } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { formatPhoneMask } from '@app/utilities/phoneFormat'
import { idToText } from '@app/utilities/valueConvert'
import { useGroup } from '../../hooks/useGroups'
import type { GroupMember, GroupSummary } from '../../types/Group.types'

interface GroupMembersModalProps {
  /** The group whose members are shown; `null` closes the dialog. */
  group: GroupSummary | null
  pageTitle: string
  onClose: () => void
}

/** The members of one group (legacy members modal: name "Last, First", status, joined and exit dates): a bounded list, paged in the browser. */
export function GroupMembersModal({ group, pageTitle, onClose }: GroupMembersModalProps) {
  //#region Hooks
  const detail = useGroup(group?.groupId)
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<GroupMember>[]>(() => [
    { id: 'name', header: 'Name', accessorKey: 'name' },
    { id: 'email', header: 'Email', accessorKey: 'email' },
    { id: 'phone', header: 'Phone Number', accessorFn: (row) => formatPhoneMask(row.phoneNumber) || '-' },
    ...(group?.isFamilyGroup ? [{ id: 'relation', header: 'Relation Type', accessorFn: (row: GroupMember) => row.relationTypeName || '-' }] : []),
    { id: 'status', header: 'Status', accessorKey: 'statusName' },
    { id: 'joinedOn', header: 'Joined On', accessorFn: (row) => formatDate(row.joinedOn) },
    { id: 'exitDate', header: 'Exit Date', accessorFn: (row) => formatDate(row.exitDate) },
    {
      id: 'groupAdmin',
      header: 'Group Admin',
      accessorFn: (row) => (row.isGroupAdmin ? 'Yes' : 'No'),
      cell: ({ row }) => (row.original.isGroupAdmin ? <Badge tone="info">Group Admin</Badge> : '-'),
    },
  ], [group?.isFamilyGroup])
  //#endregion

  //#region Render
  return (
    <Modal id="dlgGroupMembers" open={group !== null} onClose={onClose} title={group?.groupName ?? 'Group Members'} description="Group Members" size="xl">
      <Show when={detail.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(detail.error)}</Alert>
      </Show>
      <DataTable
        id="tblGroupMembers"
        columns={columns}
        data={detail.data?.members ?? []}
        getRowId={(row) => idToText(row.memberId)}
        loading={detail.isLoading}
        searchPlaceholder="Search members..."
        emptyTitle="No Members Found"
      />
    </Modal>
  )
  //#endregion
}
