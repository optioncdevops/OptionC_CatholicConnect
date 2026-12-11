import { useMemo, useState } from 'react'
import { Eye } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Select } from '@app/components/formControls'
import { FilterBar, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Icon } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { toPositiveInt } from '@app/utilities/valueConvert'
import { loadAllInstitutions, useInstitutionList, useInstitutionOptions } from '../hooks/useInstitutions'
import type { InstitutionListQuery, InstitutionSummaryRow } from '../types/Institution.types'
import { INSTITUTION_PATHS, INSTITUTION_STATUS_OPTIONS, headLabel, institutionStatusLabel, statusFilterValue, toSelectOptions } from '../utils/institutionUtils'
import { institutionOwnerKind, institutionSortBy } from '../validators/Institution.validator'

const PAGE_TITLE = 'Institutions'

/**
 * The institutions of every diocese, read only (Institutions phase IN4): paged, sorted and searched (prefix of the name or the code) on the server, with the
 * diocese, owner kind, type and status filters and the export of the whole filtered list. The column ids are the sort keys the procedure whitelists
 * (`INSTITUTION_SORT_KEYS` of the validator); the head and the staff count are not sortable.
 */
export default function InstitutionListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const options = useInstitutionOptions()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [dioceseId, setDioceseId] = useState<string | null>(null)
  const [sponsorKind, setSponsorKind] = useState<string | null>(null)
  const [institutionTypeId, setInstitutionTypeId] = useState<string | null>(null)
  const [status, setStatus] = useState<string | null>(null)
  //#endregion

  //#region Functions
  const query: InstitutionListQuery = {
    pageNumber: state.pageIndex + 1,
    pageSize: state.pageSize,
    search: state.search || undefined,
    sortBy: institutionSortBy(state.sorting[0]?.id),
    sortDescending: state.sorting[0]?.desc,
    dioceseId: toPositiveInt(dioceseId),
    sponsorKind: institutionOwnerKind(toPositiveInt(sponsorKind)),
    institutionTypeId: toPositiveInt(institutionTypeId),
    isActive: statusFilterValue(status),
  }
  const { data, isLoading, isFetching, error } = useInstitutionList(query)
  const dioceseOptions = useMemo(() => toSelectOptions(options.data?.dioceses), [options.data])
  const ownerKindOptions = useMemo(() => toSelectOptions(options.data?.ownerKinds), [options.data])
  const typeOptions = useMemo(() => toSelectOptions(options.data?.institutionTypes), [options.data])
  const firstPage = (setter: (value: string | null) => void) => (value: string | null) => {
    setter(value)
    setState((current) => ({ ...current, pageIndex: 0 }))
  }
  //#endregion

  //#region Handlers
  const handleDioceseChange = firstPage(setDioceseId)
  const handleOwnerKindChange = firstPage(setSponsorKind)
  const handleTypeChange = firstPage(setInstitutionTypeId)
  const handleStatusChange = firstPage(setStatus)
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<InstitutionSummaryRow>[]>(() => [
    { id: 'diocese', header: 'Diocese', accessorKey: 'dioceseName' },
    { id: 'name', header: 'Name', accessorKey: 'name' },
    { id: 'code', header: 'Code', accessorFn: (row) => row.code ?? '' },
    { id: 'type', header: 'Type', accessorKey: 'institutionTypeName' },
    { id: 'owner', header: 'Owned By', accessorFn: (row) => row.ownerName ?? '' },
    { id: 'parish', header: 'Located In', accessorFn: (row) => row.locatedInParishName ?? '' },
    { id: 'head', header: 'Head', accessorFn: (row) => headLabel(row.headName, row.headJobRoleName), enableSorting: false },
    { id: 'staffCount', header: 'Staff', accessorKey: 'staffCount', enableSorting: false },
    { id: 'establishedOn', header: 'Established On', accessorFn: (row) => formatDate(row.establishedOn) },
    {
      id: 'status',
      header: 'Status',
      accessorFn: (row) => institutionStatusLabel(row.isActive),
      cell: ({ row }) => <Badge tone={row.original.isActive ? 'success' : 'neutral'} dot>{institutionStatusLabel(row.original.isActive)}</Badge>,
    },
    actionsColumn<InstitutionSummaryRow>((row) => [
      { key: 'view', id: 'menuItemViewInstitution', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { void navigate(INSTITUTION_PATHS.view, { state: { id: row.id } }) } },
    ]),
  ], [navigate])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Show when={error ?? options.error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error ?? options.error)}</Alert>
      </Show>
      <FilterBar>
        <Select id="filterDiocese" label="Diocese" placeholder="All Dioceses" value={dioceseId} options={dioceseOptions} loading={options.isLoading} onChange={handleDioceseChange} />
        <Select id="filterOwnerKind" label="Owned By" placeholder="All Owners" value={sponsorKind} options={ownerKindOptions} searchable={false} loading={options.isLoading} onChange={handleOwnerKindChange} />
        <Select id="filterInstitutionType" label="Type" placeholder="All Types" value={institutionTypeId} options={typeOptions} loading={options.isLoading} onChange={handleTypeChange} />
        <Select id="filterStatus" label="Status" placeholder="All Statuses" value={status} options={[...INSTITUTION_STATUS_OPTIONS]} searchable={false} onChange={handleStatusChange} />
      </FilterBar>
      <DataTable
        id="tblInstitutions"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        exportFileName="institutions"
        emptyTitle="No Institutions Found"
        emptyDescription="Try a different search or filter."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
        exportAll={{ load: () => loadAllInstitutions(query), onError: (e) => { notify.failure(PAGE_TITLE, e) } }}
      />
    </Stack>
  )
  //#endregion
}
