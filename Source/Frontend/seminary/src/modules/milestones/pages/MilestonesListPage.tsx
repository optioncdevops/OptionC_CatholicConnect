import { useMemo, useState, type ReactNode } from 'react'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { CheckCircle2, Clock, Eye, FileText, List, Megaphone, Send, ThumbsUp, XCircle } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { Select } from '@app/components/formControls'
import { PageHeader, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, ButtonNavbar, Icon } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { intToText, toPascalCase } from '@app/utilities/valueConvert'
import { usePetitions } from '../hooks/useMilestones'
import type { MilestoneFilters, MilestonesTab, PetitionRow } from '../types/Milestones.types'
import { EMPTY_FILTERS, MILESTONES_PATHS, MILESTONES_TABS, MILESTONE_OPTIONS, PETITION_TONE, countOfTab, filterPetitions, yearOptions } from '../utils/milestonesUtils'

/** The icon at the end of each status button. */
const MILESTONE_TAB_ICONS: Record<string, ReactNode> = {
  All: <Icon as={List} />,
  Petitioned: <Icon as={FileText} />,
  Voting: <Icon as={ThumbsUp} />,
  'Sent To Sponsor': <Icon as={Send} />,
  Called: <Icon as={Megaphone} />,
  Deferred: <Icon as={Clock} />,
  'Not Called': <Icon as={XCircle} />,
  Received: <Icon as={CheckCircle2} />,
}

const PAGE_TITLE = 'Milestones'

/**
 * Milestones: one row per petition for Candidacy, Lector, Acolyte, Diaconate or Priesthood, with the canonical checks passed, the votes, the status, the
 * sponsor's decision and the ceremony. The detail page holds the votes, Send To Sponsor, the decision and the ceremony.
 */
export default function MilestonesListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const { data = [], isLoading, isFetching, error, refetch } = usePetitions()
  //#endregion

  //#region States
  const [tab, setTab] = useState<MilestonesTab>('All')
  const [filters, setFilters] = useState<MilestoneFilters>(EMPTY_FILTERS)
  //#endregion

  //#region Functions
  const rows = useMemo(() => filterPetitions(data, tab, filters), [data, tab, filters])
  const years = useMemo(() => yearOptions(data), [data])
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<PetitionRow>[]>(() => [
    { id: 'seminarian', header: 'Seminarian', accessorKey: 'seminarian', cell: ({ row }) => <Text weight="semibold">{row.original.seminarian}</Text> },
    { id: 'sponsor', header: 'Sponsor', accessorKey: 'sponsor' },
    { id: 'sponsorType', header: 'Diocesan Or Religious', accessorKey: 'sponsorType', cell: ({ row }) => <Badge tone={row.original.sponsorType === 'Religious' ? 'gold' : 'primary'}>{row.original.sponsorType}</Badge> },
    { id: 'milestone', header: 'Milestone', accessorKey: 'milestone' },
    { id: 'petitionDate', header: 'Petition Date', accessorKey: 'petitionDate', cell: ({ row }) => formatDate(row.original.petitionDate) },
    {
      id: 'checks',
      header: 'Checks',
      accessorFn: (row) => `${intToText(row.checksPassed)}/${intToText(row.checksTotal)}`,
      cell: ({ row }) => <Badge tone={row.original.checksFailed ? 'danger' : 'success'} dot>{intToText(row.original.checksPassed)}/{intToText(row.original.checksTotal)}</Badge>,
    },
    { id: 'votes', header: 'Votes', accessorFn: (row) => `${intToText(row.votes)}/${intToText(row.voters)}` },
    { id: 'status', header: 'Status', accessorKey: 'status', cell: ({ row }) => <Badge tone={PETITION_TONE[row.original.status]} dot>{row.original.status}</Badge> },
    { id: 'decision', header: 'Decision', accessorFn: (row) => row.decision ?? '-' },
    { id: 'ceremonyDate', header: 'Ceremony Date', accessorFn: (row) => row.ceremonyDate ?? '', cell: ({ row }) => formatDate(row.original.ceremonyDate) || '-' },
    actionsColumn<PetitionRow>((petition) => [
      { key: 'open', id: 'menuItemOpenPetition', label: 'Open', icon: <Icon as={Eye} />, onSelect: () => { void navigate(MILESTONES_PATHS.details, { state: { id: petition.id } }) } },
    ], (petition) => `${petition.seminarian} ${petition.milestone}`),
  ], [navigate])
  //#endregion

  //#region Render
  return (
    <Stack gap={5}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <ButtonNavbar
        id="navMilestones"
        ariaLabel="Choose Status"
        value={tab}
        onChange={setTab}
        items={MILESTONES_TABS.map((item) => ({ key: item, id: `tab${toPascalCase(item)}`, label: <>{item}<Badge tone={item === 'All' ? 'neutral' : PETITION_TONE[item]}>{intToText(countOfTab(data, item))}</Badge></>, icon: MILESTONE_TAB_ICONS[item] }))}
      />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblPetitions"
        columns={columns}
        data={rows}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        error={error ? errorMessage(error) : undefined}
        onRetry={() => { void refetch() }}
        exportFileName="milestone-petitions"
        onRowClick={(row) => { void navigate(MILESTONES_PATHS.details, { state: { id: row.id } }) }}
        filters={(
          <Row gap={3} wrap align="end">
            <Select id="filterMilestone" label="Milestone" placeholder="All milestones" options={MILESTONE_OPTIONS} value={filters.milestone} onChange={(milestone) => { setFilters((current) => ({ ...current, milestone })) }} searchable={false} />
            <Select id="filterYear" label="Year" placeholder="All years" options={years} value={filters.year} onChange={(year) => { setFilters((current) => ({ ...current, year })) }} searchable={false} />
          </Row>
        )}
        emptyTitle="No Petitions"
        emptyDescription="A seminarian petitions from his own pages; the petitions arrive here."
      />
    </Stack>
  )
  //#endregion
}
