import { useMemo, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { Eye } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { Select } from '@app/components/formControls'
import { PageHeader, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Avatar, Badge, Icon } from '@app/components/ui'
import { useSeminarianLookups, useSeminarians } from '../hooks/useSeminarians'
import type { SeminarianFilters, SeminarianRow } from '../types/Seminarians.types'
import { EMPTY_FILTERS, SEMINARIANS_PATHS, STATUS_TONE, filterSeminarians, toneOfStatus } from '../utils/seminariansUtils'

const PAGE_TITLE = 'Seminarians'

/**
 * The seminarians of the seminary: an Admin sees everyone, a Formator his assigned seminarians only, Faculty a read-only summary of everyone. Filters by
 * stage, year level, sponsor, Formator and status; a row opens the profile.
 */
export default function SeminariansListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const { data = [], isLoading, isFetching, error, refetch } = useSeminarians()
  const { data: lookups } = useSeminarianLookups()
  //#endregion

  //#region States
  const [filters, setFilters] = useState<SeminarianFilters>(EMPTY_FILTERS)
  //#endregion

  //#region Functions
  const rows = useMemo(() => filterSeminarians(data, filters), [data, filters])
  const setFilter = (key: keyof SeminarianFilters) => (value: string | null) => { setFilters((current) => ({ ...current, [key]: value })) }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<SeminarianRow>[]>(() => [
    { id: 'photo', header: 'Photo', enableSorting: false, meta: { title: 'Photo' }, cell: ({ row }) => <Avatar name={row.original.name} size="sm" /> },
    { id: 'name', header: 'Name', accessorKey: 'name', cell: ({ row }) => <Text weight="semibold">{row.original.name}</Text> },
    { id: 'sponsor', header: 'Sponsor', accessorKey: 'sponsor' },
    { id: 'sponsorType', header: 'Sponsor Type', accessorKey: 'sponsorType', cell: ({ row }) => <Badge tone={row.original.sponsorType === 'Religious' ? 'gold' : 'primary'}>{row.original.sponsorType}</Badge> },
    { id: 'path', header: 'Path', accessorKey: 'path' },
    { id: 'stage', header: 'Stage', accessorKey: 'stage', cell: ({ row }) => <Badge tone="primary">{row.original.stage}</Badge> },
    { id: 'yearLevel', header: 'Year Level', accessorKey: 'yearLevel' },
    { id: 'formator', header: 'Formator', accessorKey: 'formator' },
    { id: 'status', header: 'Status', accessorKey: 'statusLabel', cell: ({ row }) => <Badge tone={STATUS_TONE[row.original.status]} dot>{row.original.statusLabel}</Badge> },
    {
      id: 'lastEvaluation',
      header: 'Last Evaluation',
      accessorKey: 'lastEvaluation',
      cell: ({ row }) => {
        const [year, status] = row.original.lastEvaluation.split(' · ')
        return status ? <Row gap={2}><Text>{year}</Text><Badge tone={toneOfStatus(status)}>{status}</Badge></Row> : <Text tone="muted">-</Text>
      },
    },
    actionsColumn<SeminarianRow>((person) => [
      { key: 'view', id: 'menuItemViewSeminarian', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { void navigate(SEMINARIANS_PATHS.profile, { state: { id: person.id } }) } },
    ], (person) => person.name),
  ], [navigate])
  //#endregion

  //#region Render
  return (
    <Stack gap={5}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblSeminarians"
        columns={columns}
        data={rows}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        error={error ? errorMessage(error) : undefined}
        onRetry={() => { void refetch() }}
        exportFileName="seminarians"
        onRowClick={(row) => { void navigate(SEMINARIANS_PATHS.profile, { state: { id: row.id } }) }}
        filters={(
          <Row gap={3} wrap align="end">
            <Select id="filterStage" label="Stage" placeholder="All stages" options={lookups?.stages ?? []} value={filters.stage} onChange={setFilter('stage')} searchable={false} />
            <Select id="filterYearLevel" label="Year Level" placeholder="All year levels" options={lookups?.yearLevels ?? []} value={filters.yearLevel} onChange={setFilter('yearLevel')} />
            <Select id="filterSponsor" label="Sponsor" placeholder="All sponsors" options={lookups?.sponsors ?? []} value={filters.sponsor} onChange={setFilter('sponsor')} />
            <Select id="filterFormator" label="Formator" placeholder="All formators" options={lookups?.formators ?? []} value={filters.formator} onChange={setFilter('formator')} />
            <Select id="filterStatus" label="Status" placeholder="All statuses" options={lookups?.statuses ?? []} value={filters.status} onChange={setFilter('status')} searchable={false} />
          </Row>
        )}
        emptyTitle="No Seminarians Found"
        emptyDescription="Try another filter or search."
      />
    </Stack>
  )
  //#endregion
}
