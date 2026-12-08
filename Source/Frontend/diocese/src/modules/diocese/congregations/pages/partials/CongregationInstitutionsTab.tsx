import { useMemo, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { Select } from '@app/components/formControls'
import { FilterBar, Show, Stack } from '@app/components/layout'
import { Alert, Badge } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { useCongregationInstitutions } from '../../hooks/useCongregationDetails'
import type { CongregationDetailTabProps, CongregationInstitutionSummary } from '../../types/Congregation.types'
import { INSTITUTION_DETAIL_PATH, INSTITUTION_STATUS_OPTIONS, toInstitutionQuery } from '../../utils/congregationUtils'

/**
 * The Institutions tab (IN1, replaced the Works tab of RC5): the institutions of the register the presence owns (kind 3 Congregation, decision IN6: the congregation writes them in
 * its portal, the diocese reads them here), paged, sorted and searched on the server with a Status filter. A row opens the Diocese institution details page.
 */
export function CongregationInstitutionsTab({ kind, presence }: Pick<CongregationDetailTabProps, 'kind' | 'presence'>) {
  //#region Hooks
  const navigate = useNavigate()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [status, setStatus] = useState<string | null>(null)
  //#endregion

  //#region Functions
  const { data, isLoading, isFetching, error } = useCongregationInstitutions(kind, toInstitutionQuery(presence.id, state, status))
  //#endregion

  //#region Handlers
  const handleStatusChange = (value: string | null) => {
    setStatus(value)
    setState({ ...state, pageIndex: 0 })
  }

  const handleOpen = (row: CongregationInstitutionSummary) => {
    void navigate(INSTITUTION_DETAIL_PATH, { state: { id: row.id } })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<CongregationInstitutionSummary>[]>(() => [
    { id: 'name', header: 'Name', accessorKey: 'name' },
    { id: 'type', header: 'Type', accessorKey: 'institutionTypeName' },
    { id: 'parish', header: 'Lies In Parish', accessorFn: (row) => row.locatedInParishName ?? '-' },
    { id: 'establishedOn', header: 'Established On', accessorFn: (row) => formatDate(row.establishedOn) },
    { id: 'staff', header: 'Staff', accessorKey: 'staffCount', enableSorting: false },
    { id: 'admin', header: 'Admin', accessorFn: (row) => row.adminName ?? '-', enableSorting: false },
    {
      id: 'status',
      header: 'Status',
      accessorFn: (row) => (row.isActive ? 'Active' : 'Closed'),
      cell: ({ row }) => <Badge tone={row.original.isActive ? 'success' : 'neutral'} dot>{row.original.isActive ? 'Active' : 'Closed'}</Badge>,
    },
  ], [])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <FilterBar>
        <Select id={`filter${kind.label}InstitutionStatus`} label="Status" placeholder="All" clearable searchable={false} options={[...INSTITUTION_STATUS_OPTIONS]} value={status} onChange={handleStatusChange} />
      </FilterBar>
      <Show when={error}>
        <Alert tone="danger" title={kind.title}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id={`tbl${kind.label}Institutions`}
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        exportFileName={`${kind.exportFileName}-institutions`}
        emptyTitle="No Institutions Found"
        emptyDescription="The congregation adds its institutions in its own portal."
        onRowClick={handleOpen}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
    </Stack>
  )
  //#endregion
}
