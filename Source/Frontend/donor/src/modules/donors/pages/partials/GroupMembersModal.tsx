import { useMemo } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable } from '@app/components/dataTable'
import { Show } from '@app/components/layout'
import { Alert, Badge, Modal } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { useDonorGroupMembers } from '../../hooks/useDonors'
import type { DonorGroup, DonorGroupMember } from '../../types/Donor.types'

interface GroupMembersModalProps {
  /** The group whose members are shown; `null` closes the dialog. */
  group: DonorGroup | null
  pageTitle: string
  onClose: () => void
}

/** The members of one group of the organisation (legacy members modal): a bounded list, so it is paged in the browser. */
export function GroupMembersModal({ group, pageTitle, onClose }: GroupMembersModalProps) {
  const members = useDonorGroupMembers(group?.groupId)

  const columns = useMemo<ColumnDef<DonorGroupMember>[]>(() => [
    { id: 'name', header: 'Name', accessorFn: (row) => row.name || '-' },
    { id: 'email', header: 'Email', accessorKey: 'email' },
    { id: 'status', header: 'Status', accessorKey: 'statusName' },
    { id: 'joinedOn', header: 'Joined On', accessorFn: (row) => formatDate(row.joinedOn) },
    {
      id: 'groupAdmin',
      header: 'Group Admin',
      accessorFn: (row) => (row.isGroupAdmin ? 'Yes' : 'No'),
      cell: ({ row }) => (row.original.isGroupAdmin ? <Badge tone="info">Group Admin</Badge> : '-'),
    },
  ], [])

  return (
    <Modal id="dlgGroupMembers" open={group !== null} onClose={onClose} title={group?.groupName ?? 'Group Members'} description="Group Members" size="xl">
      <Show when={members.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(members.error)}</Alert>
      </Show>
      <DataTable
        id="tblGroupMembers"
        columns={columns}
        data={members.data ?? []}
        getRowId={(row) => row.email}
        loading={members.isLoading}
        searchPlaceholder="Search members..."
        emptyTitle="No Members Found"
      />
    </Modal>
  )
}
