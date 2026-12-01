import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { ArrowRight, CalendarPlus, Clock, HeartHandshake, Layers, Repeat, Users } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Select } from '@app/components/formControls'
import { PageHeader, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, Icon } from '@app/components/ui'
import { toPositiveInt } from '@app/utilities/valueConvert'
import { useAssignFormator, useFormation } from '../hooks/useFormation'
import type { FormationFilters, FormationRow } from '../types/Formation.types'
import { EMPTY_FORMATION_FILTERS, PENDING_OPTIONS, RECOMMENDATION_TONE, STAGE_TONE, filterFormation, sponsorOptions, stageFilterOptions, yearLevelOptions } from '../utils/formationUtils'
import { NewYearModal } from './partials/NewYearModal'
import { ProposalsCard } from './partials/ProposalsCard'
import { ProposeModal } from './partials/ProposeModal'
import { BulkAssignModal, SkipStageModal, YearLevelModal } from './partials/SimpleModals'
import { SpiritualDirectorModal } from './partials/SpiritualDirectorModal'
import { StageGuideCard } from './partials/StageGuideCard'

const PAGE_TITLE = 'Formation'

/**
 * Formation: a grid of the seminarians in formation with their stage, year level, Formator, time in stage and last recommendation. Stage and Formator
 * dropdowns filter it; the Formator dropdown of a row assigns him (Admin with Formation Decisions). A Formator sees his own seminarians and proposes the
 * next stage; only an Admin with Formation Decisions approves, assigns or changes a stage out of order.
 */
export default function FormationPage() {
  //#region Hooks
  const { data, isLoading, isFetching, error, refetch } = useFormation()
  const { mutate: assign } = useAssignFormator()
  //#endregion

  //#region States
  const [filters, setFilters] = useState<FormationFilters>(EMPTY_FORMATION_FILTERS)
  const [proposing, setProposing] = useState<FormationRow | null>(null)
  const [directing, setDirecting] = useState<FormationRow | null>(null)
  const [leveling, setLeveling] = useState<FormationRow | null>(null)
  const [skipping, setSkipping] = useState<FormationRow | null>(null)
  const [bulk, setBulk] = useState<FormationRow[]>([])
  const [newYear, setNewYear] = useState(false)
  //#endregion

  //#region Functions
  const rows = useMemo(() => data?.rows ?? [], [data])
  const shown = useMemo(() => filterFormation(rows, filters), [rows, filters])
  const canDecide = data?.canDecide ?? false
  const admin = data?.isAdmin ?? false
  const setFilter = (key: keyof FormationFilters) => (value: string | null) => { setFilters((current) => ({ ...current, [key]: value })) }
  //#endregion

  //#region Handlers
  const handleAssign = (row: FormationRow, formatorId: string | null) => {
    const id = toPositiveInt(formatorId)
    if (!id || id === row.formatorId) return
    assign({ ids: [row.id], formatorId: id }, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result) },
      onError: (e) => { notify.failure(PAGE_TITLE, e) },
    })
  }
  //#endregion

  //#region Columns
  // Built on every render: the Formator cell and the actions read the rights and the lists of this render.
  const columns: ColumnDef<FormationRow>[] = [
    { id: 'name', header: 'Name', accessorKey: 'name', cell: ({ row }) => <Stack gap={0}><Text weight="semibold">{row.original.name}</Text><Text size="xs" tone="muted">{row.original.sponsor}</Text></Stack> },
    { id: 'stage', header: 'Stage', accessorKey: 'stage', cell: ({ row }) => <Badge tone={STAGE_TONE[row.original.stage]}>{row.original.stage}</Badge> },
    { id: 'yearLevel', header: 'Year Level', accessorKey: 'yearLevel' },
    {
      id: 'formator',
      header: 'Formator',
      accessorKey: 'formator',
      cell: ({ row }) => (canDecide ? (
        <Select id={`ddlFormator${String(row.original.id)}`} label={`Formator Of ${row.original.name}`} hideLabel compact clearable={false} placeholder="Select formator"
          options={data?.formators ?? []} value={row.original.formatorId ? String(row.original.formatorId) : ''} onChange={(value) => { handleAssign(row.original, value) }} />
      ) : <Text>{row.original.formator}</Text>),
    },
    {
      id: 'timeInStage',
      header: 'Time In Stage',
      accessorKey: 'timeInStage',
      cell: ({ row }) => <Row gap={2}><Text>{row.original.timeInStage}</Text><Show when={row.original.onLeave}><Badge tone="warning"><Icon as={Clock} size="xs" /> Paused · On Leave</Badge></Show></Row>,
    },
    {
      id: 'recommendation',
      header: 'Last Recommendation',
      accessorFn: (row) => row.lastRecommendation ?? '-',
      cell: ({ row }) => (row.original.lastRecommendation ? <Badge tone={RECOMMENDATION_TONE(row.original.lastRecommendation)}>{row.original.lastRecommendation}</Badge> : <Text tone="muted">-</Text>),
    },
    {
      id: 'pending',
      header: 'Proposal',
      accessorFn: (row) => (row.pendingProposalId ? 'Pending' : ''),
      cell: ({ row }) => (row.original.pendingProposalId ? <Badge tone="warning" dot>Pending</Badge> : <Text tone="muted">-</Text>),
    },
    actionsColumn<FormationRow>((row) => [
      { key: 'propose', id: 'menuItemProposeStage', label: 'Propose Next Stage', icon: <Icon as={ArrowRight} />, disabled: !row.canPropose, disabledReason: row.proposeReason, onSelect: () => { setProposing(row) } },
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
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <Show when={(data?.proposals.length ?? 0) > 0 || canDecide}>
        <ProposalsCard proposals={data?.proposals ?? []} canDecide={canDecide} />
      </Show>
      <StageGuideCard showMinor={rows.some((row) => row.stage === 'Minor Seminary Pathway')} />
      <DataTable
        id="tblFormation"
        columns={columns}
        data={shown}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        error={error ? errorMessage(error) : undefined}
        onRetry={() => { void refetch() }}
        exportFileName="formation"
        selectable={canDecide}
        bulkActions={(selected) => <Button id="btnBulkAssignFormator" size="sm" startIcon={<Icon as={Users} />} onClick={() => { setBulk(selected) }}>Assign Formator</Button>}
        filters={(
          <Row gap={3} wrap align="end">
            <Select id="filterStage" label="Stage" placeholder="All stages" options={stageFilterOptions(rows)} value={filters.stage} onChange={setFilter('stage')} searchable={false} />
            <Select id="filterFormator" label="Formator" placeholder="All formators" options={data?.formators ?? []} value={filters.formator} onChange={setFilter('formator')} />
            <Select id="filterYearLevel" label="Year Level" placeholder="All year levels" options={yearLevelOptions(data)} value={filters.yearLevel} onChange={setFilter('yearLevel')} />
            <Select id="filterSponsor" label="Sponsor" placeholder="All sponsors" options={sponsorOptions(rows)} value={filters.sponsor} onChange={setFilter('sponsor')} />
            <Select id="filterPending" label="Pending Proposal" placeholder="All" options={PENDING_OPTIONS} value={filters.pending} onChange={setFilter('pending')} searchable={false} />
          </Row>
        )}
        emptyTitle="No Seminarians"
        emptyDescription={admin ? 'Nobody matches these filters.' : 'No seminarian is assigned to you, or nobody matches these filters.'}
      />
      <ProposeModal row={proposing} answer={data} onClose={() => { setProposing(null) }} />
      <SpiritualDirectorModal row={directing} answer={data} onClose={() => { setDirecting(null) }} />
      <YearLevelModal row={leveling} answer={data} onClose={() => { setLeveling(null) }} />
      <SkipStageModal row={skipping} answer={data} onClose={() => { setSkipping(null) }} />
      <BulkAssignModal rows={bulk} answer={data} onClose={() => { setBulk([]) }} />
      <NewYearModal open={newYear} rows={rows} answer={data} onClose={() => { setNewYear(false) }} />
    </Stack>
  )
  //#endregion
}
