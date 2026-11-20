import { useMemo, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { Select } from '@app/components/formControls'
import { FilterBar, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Badge } from '@app/components/ui'
import { featureAccess } from '@app/hooks/useFeatureAccess'
import { useSession } from '@app/stores/sessionStore'
import { formatDate } from '@app/utilities/dateFormat'
import { useMinistryOverview } from '../hooks/useMinistries'
import type { MinistryOverviewRow } from '../types/Ministry.types'
import { MINISTRY_KIND_OPTIONS, MINISTRY_OVERVIEW_TITLE, ministryKindFromNumber, statusLabel, toMinistryOverviewQuery } from '../utils/ministryUtils'

/**
 * Every ministry body of the diocese in one list (menu "Ministries" > "Ministries", feature 50, owner decision O10): associations, councils,
 * commissions and communities, paged, sorted and searched on the server with a kind filter. Read only: a row opens the body on the page of its
 * kind when the role may change that kind.
 */
export default function MinistryOverviewPage() {
  //#region Hooks
  const navigate = useNavigate()
  const menu = useSession((state) => state.menu)
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [kind, setKind] = useState<string | null>(null)
  //#endregion

  //#region Functions
  const { data, isLoading, isFetching, error } = useMinistryOverview(toMinistryOverviewQuery(state, kind))
  //#endregion

  //#region Handlers
  const handleKindChange = (value: string | null) => {
    setKind(value)
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

  const handleRowClick = (row: MinistryOverviewRow) => {
    const config = ministryKindFromNumber(row.kind)
    if (config && featureAccess(menu, config.paths.list).canWrite) void navigate(config.paths.edit, { state: { id: row.id } })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<MinistryOverviewRow>[]>(() => [
    { id: 'kind', header: 'Kind', accessorFn: (ministry) => ministryKindFromNumber(ministry.kind)?.label ?? '-' },
    { id: 'name', header: 'Name', accessorKey: 'name' },
    { id: 'establishedOn', header: 'Establishment Date', accessorFn: (ministry) => formatDate(ministry.establishedOn) },
    { id: 'directorNames', header: 'Director', accessorFn: (ministry) => ministry.directorNames ?? '-', enableSorting: false },
    { id: 'activeMemberCount', header: 'Members', accessorKey: 'activeMemberCount', enableSorting: false },
    {
      id: 'status',
      header: 'Status',
      accessorFn: (ministry) => statusLabel(ministry.isActive),
      cell: ({ row }) => <Badge tone={row.original.isActive ? 'success' : 'neutral'} dot>{statusLabel(row.original.isActive)}</Badge>,
    },
  ], [])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={MINISTRY_OVERVIEW_TITLE} />
      <Show when={error}>
        <Alert tone="danger" title={MINISTRY_OVERVIEW_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <FilterBar>
        <Select id="filterKind" label="Kind" placeholder="All" clearable options={MINISTRY_KIND_OPTIONS} value={kind} onChange={handleKindChange} />
      </FilterBar>
      <DataTable
        id="tblMinistries"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        searchPlaceholder="Search by name..."
        exportFileName="ministries"
        onRowClick={handleRowClick}
        emptyTitle="No Ministries Found"
        emptyDescription="Try a different search or kind."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
    </Stack>
  )
  //#endregion
}
