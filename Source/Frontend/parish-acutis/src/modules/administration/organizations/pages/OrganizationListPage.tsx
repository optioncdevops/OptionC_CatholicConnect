import { useMemo, useState } from 'react'
import { Pencil, Plus } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDate } from '@app/utilities/dateFormat'
import { idToText } from '@app/utilities/valueConvert'
import { loadAllOrganizations, useOrganizationList } from '../hooks/useOrganizations'
import type { OrganizationListQuery, OrganizationSummary } from '../types/Organization.types'
import { ORGANIZATION_PATHS, accessLabel } from '../utils/organizationUtils'

const PAGE_TITLE = 'Organizations'

/**
 * The Donor and Event organisations, moved from the Donor SuperAdmin: paged, sorted and searched on the server (the search matches every column shown).
 * The columns, the Add Organization button and the Edit action are the Donor list's (both only with Read/Write); the column ids `id`, `name` and `endDate` are the
 * sort keys the API whitelists.
 */
export default function OrganizationListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(ORGANIZATION_PATHS.list)
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  //#endregion

  //#region Functions
  const query: OrganizationListQuery = {
    pageNumber: state.pageIndex + 1,
    pageSize: state.pageSize,
    search: state.search || undefined,
    sortBy: state.sorting[0]?.id,
    sortDescending: state.sorting[0]?.desc,
  }
  const { data, isLoading, isFetching, error } = useOrganizationList(query)
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<OrganizationSummary>[]>(() => [
    { id: 'id', header: 'Org ID', accessorKey: 'organizationId' },
    { id: 'name', header: 'Organization Name', accessorKey: 'organizationName' },
    { id: 'city', header: 'City', accessorFn: (row) => row.city || '-', enableSorting: false },
    { id: 'state', header: 'State', accessorFn: (row) => row.state || '-', enableSorting: false },
    {
      id: 'dmsAccess',
      header: 'DMS Access',
      enableSorting: false,
      accessorFn: (row) => accessLabel(row.isDmsAccess),
      cell: ({ row }) => <Badge tone={row.original.isDmsAccess ? 'success' : 'neutral'} dot>{accessLabel(row.original.isDmsAccess)}</Badge>,
    },
    {
      id: 'eventAccess',
      header: 'Event Access',
      enableSorting: false,
      accessorFn: (row) => accessLabel(row.isEventAccess),
      cell: ({ row }) => <Badge tone={row.original.isEventAccess ? 'success' : 'neutral'} dot>{accessLabel(row.original.isEventAccess)}</Badge>,
    },
    { id: 'startDate', header: 'Start Date', accessorFn: (row) => formatDate(row.dmsStartDate), enableSorting: false },
    { id: 'endDate', header: 'End Date', accessorFn: (row) => formatDate(row.dmsEndDate) },
    { id: 'activeDonorCount', header: 'Active Donors', accessorKey: 'activeDonorCount', enableSorting: false, meta: { align: 'right' } },
    ...(access.canWrite
      ? [actionsColumn<OrganizationSummary>((row) => [
          { key: 'edit', id: 'menuItemEditOrganization', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { void navigate(ORGANIZATION_PATHS.edit, { state: { id: row.organizationId } }) } },
        ])]
      : []),
  ], [navigate, access.canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={access.canWrite ? <Button id="btnAddOrganization" startIcon={<Icon as={Plus} />} onClick={() => { void navigate(ORGANIZATION_PATHS.add) }}>Add Organization</Button> : undefined}
      />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblOrganizations"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => idToText(row.organizationId)}
        loading={isLoading || isFetching}
        exportFileName="organizations"
        emptyTitle="No Organizations Found"
        emptyDescription="Try a different search."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
        exportAll={{ load: () => loadAllOrganizations(query), onError: (e) => { notify.failure(PAGE_TITLE, e) } }}
      />
    </Stack>
  )
  //#endregion
}
