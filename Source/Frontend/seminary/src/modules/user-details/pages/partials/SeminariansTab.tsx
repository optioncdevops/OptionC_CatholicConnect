import { useMemo, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { Eye } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { Select } from '@app/components/formControls'
import { FilterBar, Show, Stack, Text } from '@app/components/layout'
import { Alert, Avatar, Badge, Icon } from '@app/components/ui'
import { useSeminarianLookups, useSeminarians } from '../../hooks/useSeminarians'
import type { SeminarianFilters, SeminarianRow } from '../../types/Seminarians.types'
import { EMPTY_FILTERS, SEMINARIANS_PATHS, STATUS_OPTIONS, USER_DETAILS_TITLE, pathLabel, sponsorTypeLabel, sponsorTypeTone, statusLabel, statusTone, toSeminarianQuery } from '../../utils/seminariansUtils'

/**
 * The Seminarians tab of User Details: the seminarians of the seminary, paged, sorted and searched on the server: an Admin sees everyone, a Formator his assigned seminarians only, Faculty a
 * read-only summary of everyone. Filters by stage and status; a row opens the profile.
 */
export function SeminariansTab() {
  //#region Hooks
  const navigate = useNavigate()
  const { data: lookups } = useSeminarianLookups()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [filters, setFilters] = useState<SeminarianFilters>(EMPTY_FILTERS)
  //#endregion

  //#region Functions
  const { data, isLoading, isFetching, error, refetch } = useSeminarians(toSeminarianQuery(state, filters))
  const stageOptions = useMemo(() => (lookups?.stages ?? []).map((stage) => ({ value: String(stage.id), label: stage.name })), [lookups])
  const setFilter = (key: keyof SeminarianFilters) => (value: string | null) => { setFilters((current) => ({ ...current, [key]: value })); setState((current) => ({ ...current, pageIndex: 0 })) }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<SeminarianRow>[]>(() => [
    { id: 'photo', header: 'Photo', enableSorting: false, meta: { title: 'Photo' }, cell: ({ row }) => <Avatar name={row.original.name} size="sm" /> },
    { id: 'name', header: 'Name', accessorKey: 'name', cell: ({ row }) => <Stack gap={0}><Text weight="semibold">{row.original.name}</Text><Text size="xs" tone="muted">{row.original.seminarianNumber}</Text></Stack> },
    { id: 'sponsor', header: 'Sponsor', accessorFn: (row) => row.sponsorName ?? '', enableSorting: false },
    { id: 'sponsorType', header: 'Sponsor Type', accessorFn: (row) => sponsorTypeLabel(row.sponsorType), enableSorting: false, cell: ({ row }) => <Badge tone={sponsorTypeTone(row.original.sponsorType)}>{sponsorTypeLabel(row.original.sponsorType)}</Badge> },
    { id: 'path', header: 'Path', accessorFn: (row) => pathLabel(row.path), enableSorting: false },
    { id: 'stage', header: 'Stage', accessorFn: (row) => row.stageName ?? '', cell: ({ row }) => (row.original.stageName ? <Badge tone="primary">{row.original.stageName}</Badge> : <Text tone="muted">-</Text>) },
    { id: 'yearLevel', header: 'Year Level', accessorFn: (row) => row.yearLevel ?? '', enableSorting: false },
    { id: 'formator', header: 'Formator', accessorFn: (row) => row.formatorName ?? '', enableSorting: false },
    { id: 'status', header: 'Status', accessorFn: (row) => statusLabel(row.status, row.leaveAwaitingSponsor), cell: ({ row }) => <Badge tone={statusTone(row.original.status)} dot>{statusLabel(row.original.status, row.original.leaveAwaitingSponsor)}</Badge> },
    actionsColumn<SeminarianRow>((person) => [
      { key: 'view', id: 'menuItemViewSeminarian', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { void navigate(SEMINARIANS_PATHS.profile, { state: { id: person.id } }) } },
    ], (person) => person.name),
  ], [navigate])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={error}>
        <Alert tone="danger" title={USER_DETAILS_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblSeminarians"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        error={error ? errorMessage(error) : undefined}
        onRetry={() => { void refetch() }}
        exportFileName="seminarians"
        onRowClick={(row) => { void navigate(SEMINARIANS_PATHS.profile, { state: { id: row.id } }) }}
        filters={(
          <FilterBar>
            <Select id="filterStage" label="Stage" placeholder="All stages" options={stageOptions} value={filters.stage} onChange={setFilter('stage')} searchable={false} />
            <Select id="filterStatus" label="Status" placeholder="All statuses" options={STATUS_OPTIONS} value={filters.status} onChange={setFilter('status')} searchable={false} />
          </FilterBar>
        )}
        emptyTitle="No Seminarians Found"
        emptyDescription="Try another filter or search."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
    </Stack>
  )
  //#endregion
}
