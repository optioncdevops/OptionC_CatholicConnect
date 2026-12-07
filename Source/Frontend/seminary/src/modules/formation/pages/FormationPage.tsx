import { useMemo, useState } from 'react'
import { useSearchParams } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { ArrowRight, CalendarPlus, Clock, HeartHandshake, Layers, Repeat, Users } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Select } from '@app/components/formControls'
import { FilterBar, PageHeader, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, Icon, TabPanel, Tabs } from '@app/components/ui'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { intToText, toPositiveInt } from '@app/utilities/valueConvert'
import { useAssignFormator, useFormation, useFormationLookups, useProposals } from '../hooks/useFormation'
import type { FormationFilters, FormationRow } from '../types/Formation.types'
import {
  EMPTY_FORMATION_FILTERS, FORMATION_TABS, PENDING_OPTIONS, RECOMMENDATION_LABEL, RECOMMENDATION_TONE, SEMINARIAN_STATUS, STAGE_ID, formatorOptions, stageOptions, stageTone,
  timeInStage, toFormationQuery, toProposalQuery, yearLevelOptions,
} from '../utils/formationUtils'
import { NewYearModal } from './partials/NewYearModal'
import { ProposalsTab } from './partials/ProposalsTab'
import { ProposeModal } from './partials/ProposeModal'
import { BulkAssignModal, SkipStageModal, YearLevelModal } from './partials/SimpleModals'
import { SpiritualDirectorModal } from './partials/SpiritualDirectorModal'
import { StageGuideCard } from './partials/StageGuideCard'

const PAGE_TITLE = 'Formation'

type FormationTabKey = (typeof FORMATION_TABS)[keyof typeof FORMATION_TABS]

/**
 * Formation: a grid of the seminarians in formation with their stage, year level, Formator, time in stage and last recommendation, paged, sorted and
 * searched on the server. Stage, Formator, Year Level and Pending Proposal filter it; the Formator dropdown of a row assigns him (Admin with Formation
 * Decisions). A Formator sees his own seminarians and proposes the next stage; only an Admin with Formation Decisions approves, assigns or changes a stage
 * out of order. The tab Pending Proposals (with its count) lists the stage proposals waiting for approval; the tab is kept in the address (`?tab=`).
 */
export default function FormationPage() {
  //#region Hooks
  const { data: lookups } = useFormationLookups()
  const { mutate: assign } = useAssignFormator()
  const [params, setParams] = useSearchParams()
  // The first page of the proposals, for the count on the tab (the same query the tab opens with, so it is read from the cache).
  const { data: pending } = useProposals(toProposalQuery(INITIAL_TABLE_STATE))
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [filters, setFilters] = useState<FormationFilters>(EMPTY_FORMATION_FILTERS)
  const [proposing, setProposing] = useState<FormationRow | null>(null)
  const [directing, setDirecting] = useState<FormationRow | null>(null)
  const [leveling, setLeveling] = useState<FormationRow | null>(null)
  const [skipping, setSkipping] = useState<FormationRow | null>(null)
  const [bulk, setBulk] = useState<FormationRow[]>([])
  const [newYear, setNewYear] = useState(false)
  //#endregion

  //#region Functions
  const { data, isLoading, isFetching, error, refetch } = useFormation(toFormationQuery(state, filters))
  const rows = useMemo(() => data?.items ?? [], [data])
  const canDecide = lookups?.caller.canDecide ?? false
  const admin = lookups?.caller.isAdmin ?? false
  const formators = formatorOptions(lookups)
  const setFilter = (key: keyof FormationFilters) => (value: string | null) => {
    setFilters((current) => ({ ...current, [key]: value }))
    setState((current) => ({ ...current, pageIndex: 0 }))
  }
  const pendingCount = pending?.totalCount ?? 0
  const tab: FormationTabKey = params.get('tab') === FORMATION_TABS.proposals ? FORMATION_TABS.proposals : FORMATION_TABS.seminarians
  const tabs = [
    { key: FORMATION_TABS.seminarians, id: 'tabSeminarians', label: 'Seminarians' },
    {
      key: FORMATION_TABS.proposals, id: 'tabPendingProposals', label: 'Pending Proposals',
      badge: pendingCount > 0 ? <Badge tone="warning">{intToText(pendingCount)}</Badge> : undefined,
    },
  ]
  //#endregion

  //#region Handlers
  const handleTab = (key: FormationTabKey) => { setParams({ tab: key }, { replace: true }) }
  const handleAssign = (row: FormationRow, formatorId: string | null) => {
    const id = toPositiveInt(formatorId)
    if (!id || id === row.formatorStaffId) return
    assign({ seminarianIds: [row.id], staffId: id, fromDate: todayIsoDate() }, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result) },
      onError: (e) => { notify.failure(PAGE_TITLE, e) },
    })
  }
  //#endregion

  //#region Columns
  // Built on every render: the Formator cell and the actions read the rights and the lists of this render.
  const columns: ColumnDef<FormationRow>[] = [
    { id: 'name', header: 'Name', accessorKey: 'name', cell: ({ row }) => <Stack gap={0}><Text weight="semibold">{row.original.name}</Text><Text size="xs" tone="muted">{row.original.sponsorName ?? ''}</Text></Stack> },
    { id: 'stage', header: 'Stage', accessorFn: (row) => row.stageName ?? '-', cell: ({ row }) => <Badge tone={stageTone(row.original.stageId)}>{row.original.stageName ?? '-'}</Badge> },
    { id: 'yearLevel', header: 'Year Level', accessorFn: (row) => row.yearLevel ?? '-' },
    {
      id: 'formator',
      header: 'Formator',
      accessorFn: (row) => row.formatorName ?? '-',
      cell: ({ row }) => (canDecide ? (
        <Select id={`ddlFormator${String(row.original.id)}`} label={`Formator Of ${row.original.name}`} hideLabel compact clearable={false} placeholder="Select formator"
          options={formators} value={row.original.formatorStaffId ? String(row.original.formatorStaffId) : ''} onChange={(value) => { handleAssign(row.original, value) }} />
      ) : <Text>{row.original.formatorName ?? '-'}</Text>),
    },
    {
      id: 'timeInStage',
      header: 'Time In Stage',
      accessorFn: (row) => timeInStage(row.daysInStage),
      cell: ({ row }) => (
        <Row gap={2}>
          <Text>{timeInStage(row.original.daysInStage)}</Text>
          <Show when={row.original.status === SEMINARIAN_STATUS.onLeave}><Badge tone="warning"><Icon as={Clock} size="xs" /> Paused · On Leave</Badge></Show>
        </Row>
      ),
    },
    {
      id: 'recommendation',
      header: 'Last Recommendation',
      enableSorting: false,
      accessorFn: (row) => (row.lastRecommendation ? RECOMMENDATION_LABEL[row.lastRecommendation] ?? '-' : '-'),
      cell: ({ row }) => (row.original.lastRecommendation
        ? <Badge tone={RECOMMENDATION_TONE(row.original.lastRecommendation)}>{RECOMMENDATION_LABEL[row.original.lastRecommendation] ?? '-'}</Badge>
        : <Text tone="muted">-</Text>),
    },
    {
      id: 'pending',
      header: 'Proposal',
      enableSorting: false,
      accessorFn: (row) => (row.pendingProposalId ? 'Pending' : ''),
      cell: ({ row }) => (row.original.pendingProposalId ? <Badge tone="warning" dot>Pending</Badge> : <Text tone="muted">-</Text>),
    },
    actionsColumn<FormationRow>((row) => [
      { key: 'propose', id: 'menuItemProposeStage', label: 'Propose Next Stage', icon: <Icon as={ArrowRight} />, disabled: row.proposeBlock !== 0, disabledReason: row.proposeReason ?? undefined, onSelect: () => { setProposing(row) } },
      ...(admin ? [
        { key: 'director', id: 'menuItemSpiritualDirector', label: 'Record Spiritual Director', icon: <Icon as={HeartHandshake} />, onSelect: () => { setDirecting(row) } },
        { key: 'level', id: 'menuItemSetYearLevel', label: 'Set Year Level', icon: <Icon as={Layers} />, onSelect: () => { setLeveling(row) } },
      ] : []),
      ...(canDecide ? [{ key: 'skip', id: 'menuItemSkipStage', label: 'Skip A Stage Or Start In Another Stage', icon: <Icon as={Repeat} />, onSelect: () => { setSkipping(row) } }] : []),
    ], (row) => row.name),
  ]
  //#endregion

  //#region Render
  return (
    <Stack gap={5}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={admin ? <Button id="btnStartNewYear" variant="outline" startIcon={<Icon as={CalendarPlus} />} onClick={() => { setNewYear(true) }}>Start New Academic Year</Button> : undefined}
      />
      <Tabs id="tabsFormation" value={tab} onChange={handleTab} items={tabs} />
      <Show when={tab === FORMATION_TABS.seminarians}>
        <TabPanel tabsId="tabsFormation" tabKey={FORMATION_TABS.seminarians} tabId="tabSeminarians">
          <Stack gap={5}>
            <Show when={error}>
              <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
            </Show>
            <StageGuideCard showMinor={rows.some((row) => row.stageId === STAGE_ID.minorPathway)} />
            <FilterBar fit>
              <Select id="filterStage" label="Stage" placeholder="All stages" options={stageOptions(lookups)} value={filters.stage} onChange={setFilter('stage')} searchable={false} />
              <Select id="filterFormator" label="Formator" placeholder="All formators" options={formators} value={filters.formator} onChange={setFilter('formator')} />
              <Select id="filterYearLevel" label="Year Level" placeholder="All year levels" options={yearLevelOptions(lookups)} value={filters.yearLevel} onChange={setFilter('yearLevel')} />
              <Select id="filterPending" label="Pending Proposal" placeholder="All" options={PENDING_OPTIONS} value={filters.pending} onChange={setFilter('pending')} searchable={false} />
            </FilterBar>
            <DataTable
              id="tblFormation"
              columns={columns}
              data={rows}
              getRowId={(row) => String(row.id)}
              loading={isLoading || isFetching}
              error={error ? errorMessage(error) : undefined}
              onRetry={() => { void refetch() }}
              exportFileName="formation"
              selectable={canDecide}
              bulkActions={(selected) => <Button id="btnBulkAssignFormator" size="sm" startIcon={<Icon as={Users} />} onClick={() => { setBulk(selected) }}>Assign Formator</Button>}
              emptyTitle="No Seminarians"
              emptyDescription={admin ? 'Nobody matches these filters.' : 'No seminarian is assigned to you, or nobody matches these filters.'}
              server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
            />
          </Stack>
        </TabPanel>
      </Show>
      <Show when={tab === FORMATION_TABS.proposals}>
        <TabPanel tabsId="tabsFormation" tabKey={FORMATION_TABS.proposals} tabId="tabPendingProposals">
          <ProposalsTab canDecide={canDecide} />
        </TabPanel>
      </Show>
      <ProposeModal row={proposing} lookups={lookups} onClose={() => { setProposing(null) }} />
      <SpiritualDirectorModal row={directing} lookups={lookups} onClose={() => { setDirecting(null) }} />
      <YearLevelModal row={leveling} lookups={lookups} onClose={() => { setLeveling(null) }} />
      <SkipStageModal row={skipping} lookups={lookups} onClose={() => { setSkipping(null) }} />
      <BulkAssignModal rows={bulk} lookups={lookups} onClose={() => { setBulk([]) }} />
      <NewYearModal open={newYear} lookups={lookups} onClose={() => { setNewYear(false) }} />
    </Stack>
  )
  //#endregion
}
