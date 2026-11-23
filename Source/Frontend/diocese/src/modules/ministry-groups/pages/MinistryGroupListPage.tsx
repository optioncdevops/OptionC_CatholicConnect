import { useCallback, useMemo, useState } from 'react'
import { Eye, Pencil } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Icon } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { useMinistryGroupList } from '../hooks/useMinistryGroups'
import type { MinistryGroupSummary } from '../types/MinistryGroup.types'
import { MINISTRY_GROUP_PATHS, MINISTRY_GROUP_TITLE, groupEditPath, groupKindLabel, groupStatusLabel, toGroupQuery } from '../utils/ministryGroupUtils'

/** The groups of the signed-in user (legacy `/minitries-groups`): the ministry bodies the user is an active member of, paged, sorted and searched on the server. */
export default function MinistryGroupListPage() {
  //#region Hooks
  const navigate = useNavigate()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  //#endregion

  //#region Functions
  const { data, isLoading, isFetching, error, refetch } = useMinistryGroupList(toGroupQuery(state))
  const openGroup = useCallback((group: MinistryGroupSummary) => { void navigate(MINISTRY_GROUP_PATHS.view, { state: { id: group.id } }) }, [navigate])
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<MinistryGroupSummary>[]>(() => [
    { id: 'name', header: 'Group', accessorKey: 'name' },
    { id: 'kind', header: 'Type', accessorFn: (group) => groupKindLabel(group.kind) },
    { id: 'establishedOn', header: 'Establishment Date', accessorFn: (group) => formatDate(group.establishedOn) },
    { id: 'activeMemberCount', header: 'Members', accessorKey: 'activeMemberCount', enableSorting: false, meta: { align: 'right' } },
    { id: 'activityCount', header: 'Activities', accessorKey: 'activityCount', enableSorting: false, meta: { align: 'right' } },
    {
      id: 'status',
      header: 'Status',
      accessorFn: (group) => groupStatusLabel(group.isActive),
      cell: ({ row }) => <Badge tone={row.original.isActive ? 'success' : 'neutral'} dot>{groupStatusLabel(row.original.isActive)}</Badge>,
      enableSorting: false,
    },
    actionsColumn<MinistryGroupSummary>((group) => {
      const editPath = groupEditPath(group.kind)
      return [
        { key: 'view', id: 'menuItemViewGroup', label: 'View Details', icon: <Icon as={Eye} />, onSelect: () => { openGroup(group) } },
        ...(group.canEdit && editPath ? [{ key: 'edit', id: 'menuItemEditGroup', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { void navigate(editPath, { state: { id: group.id } }) } }] : []),
      ]
    }, (group) => group.name),
  ], [navigate, openGroup])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={MINISTRY_GROUP_TITLE} />
      <Show when={error}>
        <Alert tone="danger" title={MINISTRY_GROUP_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblMinistryGroups"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        error={error ? errorMessage(error) : undefined}
        onRetry={() => { void refetch() }}
        searchPlaceholder="Search by name..."
        exportFileName="ministry-groups"
        onRowClick={openGroup}
        emptyTitle="No Groups Found"
        emptyDescription="You are not an active member of any council, commission, association or community."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
    </Stack>
  )
  //#endregion
}
