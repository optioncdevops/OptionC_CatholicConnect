import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { Show, Stack } from '@app/components/layout'
import { Alert } from '@app/components/ui'
import { useBaseCommunityMembers } from '../../hooks/useBaseCommunities'
import type { BaseCommunityMember } from '../../types/BaseCommunity.types'
import { genderText, maritalStatusText, toBaseCommunityMemberQuery } from '../../utils/baseCommunityUtils'

export interface BaseCommunityMembersCardProps {
  baseCommunityId: number
  pageTitle: string
}

/**
 * The Members card of the base community form (legacy "Base Community Members List"): the members of its families, paged, searched (prefix of the last or first
 * name) and sorted on the server (`name`, `familyName`).
 */
export function BaseCommunityMembersCard({ baseCommunityId, pageTitle }: BaseCommunityMembersCardProps) {
  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const members = useBaseCommunityMembers(toBaseCommunityMemberQuery(baseCommunityId, state))
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<BaseCommunityMember>[]>(() => [
    { id: 'familyName', header: 'Family Name', accessorKey: 'familyName' },
    { id: 'name', header: 'Member Name', accessorKey: 'name' },
    { id: 'code', header: 'Member Id', accessorKey: 'code', enableSorting: false },
    { id: 'gender', header: 'Gender', accessorFn: (row) => genderText(row.gender), enableSorting: false },
    { id: 'maritalStatus', header: 'Marital Status', accessorFn: (row) => maritalStatusText(row.maritalStatus), enableSorting: false },
  ], [])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={members.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(members.error)}</Alert>
      </Show>
      <DataTable level="secondary"
        id="tblBaseCommunityMembers"
        columns={columns}
        data={members.data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={members.isLoading || members.isFetching}
        searchPlaceholder="Search by last or first name"
        exportFileName="base-community-members"
        emptyTitle="No Members Found"
        emptyDescription="The members of the families of the community are listed here."
        server={{ total: members.data?.totalCount ?? 0, state, onStateChange: setState }}
      />
    </Stack>
  )
  //#endregion
}
