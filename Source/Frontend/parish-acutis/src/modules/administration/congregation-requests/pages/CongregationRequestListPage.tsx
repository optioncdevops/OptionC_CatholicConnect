import { useMemo, useState } from 'react'
import { ClipboardCheck, Eye } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Select } from '@app/components/formControls'
import { FilterBar, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDate } from '@app/utilities/dateFormat'
import { toPositiveInt } from '@app/utilities/valueConvert'
import { loadAllCongregationRequests, useCongregationRequestList } from '../hooks/useCongregationRequests'
import type { CongregationRequestListQuery, CongregationRequestSummary } from '../types/CongregationRequest.types'
import { CONGREGATION_REQUEST_PATHS, CONGREGATION_REQUEST_STATUS_OPTIONS, CONGREGATION_REQUEST_STATUS_TONE, CONGREGATION_REQUEST_TYPE_OPTIONS, requestStatusLabel, requestTypeLabel, statedRightLabel } from '../utils/congregationRequestUtils'

const PAGE_TITLE = 'Congregation Requests'

/**
 * The requests of every diocese for a new congregation: paged, sorted and searched on the server, pending first by default, with the status
 * and type filters. The column ids are the sort keys the API whitelists (`diocese`, `type`, `name`, `requestedAt`, `status`).
 */
export default function CongregationRequestListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(CONGREGATION_REQUEST_PATHS.list)
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [status, setStatus] = useState<string | null>(null)
  const [congregationType, setCongregationType] = useState<string | null>(null)
  //#endregion

  //#region Functions
  const query: CongregationRequestListQuery = {
    pageNumber: state.pageIndex + 1,
    pageSize: state.pageSize,
    search: state.search || undefined,
    sortBy: state.sorting[0]?.id,
    sortDescending: state.sorting[0]?.desc,
    status: toPositiveInt(status),
    congregationType: toPositiveInt(congregationType),
  }
  const { data, isLoading, isFetching, error } = useCongregationRequestList(query)
  //#endregion

  //#region Handlers
  const handleStatusChange = (value: string | null) => {
    setStatus(value)
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

  const handleTypeChange = (value: string | null) => {
    setCongregationType(value)
    setState((current) => ({ ...current, pageIndex: 0 }))
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<CongregationRequestSummary>[]>(() => [
    { id: 'diocese', header: 'Diocese', accessorKey: 'dioceseName' },
    { id: 'type', header: 'Type', accessorFn: (row) => requestTypeLabel(row.congregationType) },
    { id: 'name', header: 'Name', accessorKey: 'name' },
    { id: 'canonicalRight', header: 'Canonical Right', accessorFn: (row) => statedRightLabel(row.canonicalRight), enableSorting: false },
    { id: 'requestedAt', header: 'Requested On', accessorFn: (row) => formatDate(row.requestedAt) },
    {
      id: 'status',
      header: 'Status',
      accessorFn: (row) => requestStatusLabel(row.status),
      cell: ({ row }) => <Badge tone={CONGREGATION_REQUEST_STATUS_TONE[row.original.status]} dot>{requestStatusLabel(row.original.status)}</Badge>,
    },
    actionsColumn<CongregationRequestSummary>((row) => [
      { key: 'review', id: 'menuItemReviewRequest', label: access.canWrite && row.status === 1 ? 'Review' : 'View', icon: <Icon as={access.canWrite && row.status === 1 ? ClipboardCheck : Eye} />, onSelect: () => { void navigate(CONGREGATION_REQUEST_PATHS.review, { state: { id: row.id } }) } },
    ]),
  ], [navigate, access.canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <FilterBar>
        <Select id="filterStatus" label="Status" placeholder="All Statuses" value={status} options={[...CONGREGATION_REQUEST_STATUS_OPTIONS]} searchable={false} onChange={handleStatusChange} />
        <Select id="filterCongregationType" label="Type" placeholder="All Types" value={congregationType} options={[...CONGREGATION_REQUEST_TYPE_OPTIONS]} searchable={false} onChange={handleTypeChange} />
      </FilterBar>
      <DataTable
        id="tblCongregationRequests"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        exportFileName="congregation-requests"
        emptyTitle="No Requests Found"
        emptyDescription="Try a different search or status."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
        exportAll={{ load: () => loadAllCongregationRequests(query), onError: (e) => { notify.failure(PAGE_TITLE, e) } }}
      />
    </Stack>
  )
  //#endregion
}
