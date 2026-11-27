import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { Show, Stack } from '@app/components/layout'
import { Alert, Badge } from '@app/components/ui'
import { useBaseCommunityFamilies } from '../../hooks/useBaseCommunities'
import type { BaseCommunityFamily } from '../../types/BaseCommunity.types'
import { toBaseCommunityFamilyQuery } from '../../utils/baseCommunityUtils'

export interface BaseCommunityFamiliesCardProps {
  baseCommunityId: number
  pageTitle: string
}

/**
 * The Families card of the base community form (legacy "Base Community Families List"): the live families that chose the community on the family form, paged,
 * searched (prefix of the name or the code) and sorted on the server (`code`, `name`, `status`).
 */
export function BaseCommunityFamiliesCard({ baseCommunityId, pageTitle }: BaseCommunityFamiliesCardProps) {
  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const families = useBaseCommunityFamilies(toBaseCommunityFamilyQuery(baseCommunityId, state))
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<BaseCommunityFamily>[]>(() => [
    { id: 'code', header: 'Family Id', accessorKey: 'code' },
    { id: 'name', header: 'Family Name', accessorKey: 'name' },
    { id: 'head', header: 'Head Of Family', accessorFn: (row) => row.headName || '-', enableSorting: false },
    { id: 'members', header: 'Family Members', accessorKey: 'memberCount', enableSorting: false },
    { id: 'status', header: 'Status', accessorFn: (row) => (row.isActive ? 'Active' : 'Inactive'), cell: ({ row }) => (
      <Badge tone={row.original.isActive ? 'success' : 'neutral'} dot>{row.original.isActive ? 'Active' : 'Inactive'}</Badge>
    ) },
  ], [])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={families.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(families.error)}</Alert>
      </Show>
      <DataTable level="secondary"
        id="tblBaseCommunityFamilies"
        columns={columns}
        data={families.data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={families.isLoading || families.isFetching}
        exportFileName="base-community-families"
        emptyTitle="No Families Found"
        emptyDescription="A family joins the community on the family form."
        server={{ total: families.data?.totalCount ?? 0, state, onStateChange: setState }}
      />
    </Stack>
  )
  //#endregion
}
