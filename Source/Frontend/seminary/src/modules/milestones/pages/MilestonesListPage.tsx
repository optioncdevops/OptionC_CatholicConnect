import { useMemo, useState, type ReactNode } from 'react'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { CheckCircle2, Clock, Eye, FileText, List, Lock, Megaphone, Send, ThumbsUp, XCircle } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { Select } from '@app/components/formControls'
import { PageHeader, PagePanel, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, ButtonNavbar, Icon } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { intToText, toPascalCase } from '@app/utilities/valueConvert'
import { usePetitions } from '../hooks/useMilestones'
import type { MilestoneFilters, MilestonesTab, PetitionRow } from '../types/Milestones.types'
import { EMPTY_FILTERS, MILESTONES_PATHS, MILESTONES_TABS, MILESTONE_OPTIONS, milestoneName, petitionTone, statusName, tabLabel, toPetitionQuery } from '../utils/milestonesUtils'

const PAGE_TITLE = 'Milestones'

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

/**
 * Milestones: one row per petition for Candidacy, Lector, Acolyte, Diaconate or Priesthood, paged, sorted and searched on the server, with the canonical
 * checks, the votes, the status, the sponsor's decision and the ceremony. The detail page holds the votes, Send To Sponsor, the decision and the ceremony.
 */
export default function MilestonesListPage() {
  //#region Hooks
  const navigate = useNavigate()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [tab, setTab] = useState<MilestonesTab>(0)
  const [filters, setFilters] = useState<MilestoneFilters>(EMPTY_FILTERS)
  //#endregion

  //#region Functions
  const { data, isLoading, isFetching, error, refetch } = usePetitions(toPetitionQuery(state, tab, filters))
  const handleTab = (next: MilestonesTab) => { setTab(next); setState((current) => ({ ...current, pageIndex: 0 })) }
  const handleMilestone = (milestone: string | null) => { setFilters({ milestone }); setState((current) => ({ ...current, pageIndex: 0 })) }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<PetitionRow>[]>(() => [
    {
      id: 'seminarian', header: 'Seminarian', accessorKey: 'seminarianName',
      cell: ({ row }) => <Row gap={2}><Text weight="semibold">{row.original.seminarianName}</Text><Show when={row.original.locked}><Icon as={Lock} size="xs" /></Show></Row>,
    },
    { id: 'sponsor', header: 'Sponsor', enableSorting: false, accessorFn: (row) => row.sponsorName ?? '-' },
    { id: 'milestone', header: 'Milestone', accessorFn: (row) => milestoneName(row.milestone) },
    { id: 'petitionDate', header: 'Petition Date', accessorKey: 'petitionDate', cell: ({ row }) => formatDate(row.original.petitionDate) },
    {
      id: 'checks',
      header: 'Checks',
      enableSorting: false,
      accessorFn: (row) => (row.checksPassed === null ? 'Not Checked' : row.checksPassed ? 'Passed' : 'Missing'),
      cell: ({ row }) => (row.original.checksPassed === null
        ? <Badge tone="neutral" dot>Not Checked</Badge>
        : <Badge tone={row.original.checksPassed ? 'success' : 'danger'} dot>{row.original.checksPassed ? 'Passed' : 'Missing'}</Badge>),
    },
    { id: 'votes', header: 'Votes', enableSorting: false, accessorFn: (row) => intToText(row.votesCount) },
    { id: 'status', header: 'Status', accessorFn: (row) => statusName(row.status), cell: ({ row }) => <Badge tone={petitionTone(row.original.status)} dot>{statusName(row.original.status)}</Badge> },
    { id: 'decisionDate', header: 'Decision Date', enableSorting: false, accessorFn: (row) => row.decisionDate ?? '', cell: ({ row }) => formatDate(row.original.decisionDate) || '-' },
    { id: 'ceremonyDate', header: 'Ceremony Date', enableSorting: false, accessorFn: (row) => row.ceremonyDate ?? '', cell: ({ row }) => formatDate(row.original.ceremonyDate) || '-' },
    actionsColumn<PetitionRow>((petition) => [
      { key: 'open', id: 'menuItemOpenPetition', label: 'Open', icon: <Icon as={Eye} />, onSelect: () => { void navigate(MILESTONES_PATHS.details, { state: { id: petition.id } }) } },
    ], (petition) => `${petition.seminarianName} ${milestoneName(petition.milestone)}`),
  ], [navigate])
  //#endregion

  //#region Render
  return (
    <Stack gap={5}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <PagePanel>
        <ButtonNavbar
          id="navMilestones"
          ariaLabel="Choose Status"
          value={String(tab)}
          onChange={(key) => { handleTab(Number(key)) }}
          items={MILESTONES_TABS.map((item) => ({ key: String(item), id: `tab${toPascalCase(tabLabel(item))}`, label: tabLabel(item), icon: MILESTONE_TAB_ICONS[tabLabel(item)] }))}
        />
      </PagePanel>
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblPetitions"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        error={error ? errorMessage(error) : undefined}
        onRetry={() => { void refetch() }}
        exportFileName="milestone-petitions"
        onRowClick={(row) => { void navigate(MILESTONES_PATHS.details, { state: { id: row.id } }) }}
        filters={(
          <Row gap={3} wrap align="end">
            <Select id="filterMilestone" label="Milestone" placeholder="All milestones" options={MILESTONE_OPTIONS} value={filters.milestone} onChange={handleMilestone} searchable={false} />
          </Row>
        )}
        emptyTitle="No Petitions"
        emptyDescription="A seminarian petitions from his own pages; the petitions arrive here."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
    </Stack>
  )
  //#endregion
}
