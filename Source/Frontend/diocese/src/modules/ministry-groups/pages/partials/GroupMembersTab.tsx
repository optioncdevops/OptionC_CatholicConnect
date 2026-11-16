import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { Show, Stack } from '@app/components/layout'
import { Alert, Badge } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { useMinistryGroupMembers } from '../../hooks/useMinistryGroups'
import type { MinistryGroupMember } from '../../types/MinistryGroup.types'
import { MINISTRY_GROUP_TITLE, memberStatusLabel, memberStatusTone, toGroupQuery } from '../../utils/ministryGroupUtils'

export interface GroupMembersTabProps {
  ministryId: number
}

/** The Members tab of a group: its members with their role and dates, paged, sorted and searched on the server. */
export function GroupMembersTab({ ministryId }: GroupMembersTabProps) {
  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  //#endregion

  //#region Functions
  const { data, isLoading, isFetching, error } = useMinistryGroupMembers(ministryId, toGroupQuery(state))
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<MinistryGroupMember>[]>(() => [
    { id: 'name', header: 'Member', accessorKey: 'personName' },
    { id: 'managementRoleName', header: 'Role', accessorKey: 'managementRoleName', enableSorting: false },
    { id: 'dateFrom', header: 'Date Of Joining', accessorFn: (member) => formatDate(member.dateFrom) },
    { id: 'dateTo', header: 'Date Of Exit', accessorFn: (member) => formatDate(member.dateTo), enableSorting: false },
    {
      id: 'status',
      header: 'Status',
      accessorFn: (member) => memberStatusLabel(member.status),
      cell: ({ row }) => <Badge tone={memberStatusTone(row.original.status)} dot>{memberStatusLabel(row.original.status)}</Badge>,
    },
  ], [])
  //#endregion

  //#region Render
  return (
    <Stack gap={3}>
      <Show when={error}>
        <Alert tone="danger" title={MINISTRY_GROUP_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblGroupMembers"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(member) => String(member.id)}
        loading={isLoading || isFetching}
        searchPlaceholder="Search by member..."
        columnMenu={false}
        emptyTitle="No Members Found"
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
    </Stack>
  )
  //#endregion
}
