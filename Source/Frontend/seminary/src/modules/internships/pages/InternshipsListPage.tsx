import { useMemo, useState, type ReactNode } from 'react'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { Briefcase, CheckCircle2, ClipboardCheck, Eye, FileText, List, Play, Plus } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { PageHeader, PagePanel, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, ButtonNavbar, Icon } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { usePlacementLookups, usePlacements } from '../hooks/useInternships'
import type { InternshipsTab, PlacementRow } from '../types/Internships.types'
import { INTERNSHIPS_PATHS, INTERNSHIPS_TABS, hoursText, methodLabel, placementStatusLabel, placementTone, termLabel, toPlacementQuery } from '../utils/internshipsUtils'
import { PlacementFormModal } from './partials/PlacementFormModal'

const PAGE_TITLE = 'Internships'

const INTERNSHIP_TAB_ICONS: Record<string, ReactNode> = {
  All: <Icon as={List} />,
  Proposed: <Icon as={FileText} />,
  'Sponsor Approved': <Icon as={CheckCircle2} />,
  Running: <Icon as={Play} />,
  'Final Submitted': <Icon as={Briefcase} />,
  Reviewed: <Icon as={ClipboardCheck} />,
}

/**
 * Internships: the pastoral placements of the seminary, by status (Proposed, Sponsor Approved, Running, Final Submitted, Reviewed), paged on the server. The Admin
 * proposes a placement, records the sponsor's site approval, starts it, confirms weeks and records supervisor evaluations. A Formator reads his own seminarians' placements.
 */
export default function InternshipsListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const { data: lookups } = usePlacementLookups()
  //#endregion

  //#region States
  const [tab, setTab] = useState<InternshipsTab>('0')
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [formOpen, setFormOpen] = useState(false)
  //#endregion

  //#region Functions
  const { data, isLoading, isFetching, error, refetch } = usePlacements(toPlacementQuery(state, tab))
  const canAdd = lookups?.caller.canManage ?? false
  const changeTab = (next: InternshipsTab) => { setTab(next); setState((current) => ({ ...current, pageIndex: 0 })) }
  const tabLabel = INTERNSHIPS_TABS.find((item) => item.key === tab)?.label ?? ''
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<PlacementRow>[]>(() => [
    { id: 'Seminarian', header: 'Seminarian', accessorKey: 'seminarianName', cell: ({ row }) => <Text weight="semibold">{row.original.seminarianName}</Text> },
    { id: 'Site', header: 'Site', accessorKey: 'siteName' },
    { id: 'siteType', header: 'Site Type', accessorKey: 'typeName', enableSorting: false, cell: ({ row }) => <Badge tone="primary">{row.original.typeName}</Badge> },
    { id: 'supervisor', header: 'Supervisor', accessorFn: (row) => row.supervisorName ?? '', enableSorting: false },
    { id: 'method', header: 'Evaluation Method', accessorFn: (row) => methodLabel(row.evaluationMethod), enableSorting: false },
    { id: 'term', header: 'Term', accessorFn: (row) => termLabel(row.term), enableSorting: false },
    { id: 'StartDate', header: 'Dates', accessorFn: (row) => row.startDate, cell: ({ row }) => `${formatDate(row.original.startDate)} - ${formatDate(row.original.endDate)}` },
    {
      id: 'hours',
      header: 'Hours Logged / Confirmed',
      accessorFn: (row) => row.hoursLogged,
      enableSorting: false,
      meta: { align: 'center' },
      cell: ({ row }) => `${hoursText(row.original.hoursLogged)} / ${hoursText(row.original.hoursConfirmed)}`,
    },
    { id: 'Status', header: 'Status', accessorFn: (row) => placementStatusLabel(row.status), cell: ({ row }) => <Badge tone={placementTone(row.original.status)} dot>{placementStatusLabel(row.original.status)}</Badge> },
    actionsColumn<PlacementRow>((placement) => [
      { key: 'open', id: 'menuItemOpenPlacement', label: 'Open', icon: <Icon as={Eye} />, onSelect: () => { void navigate(INTERNSHIPS_PATHS.details, { state: { id: placement.id } }) } },
    ], (placement) => placement.seminarianName),
  ], [navigate])
  //#endregion

  //#region Render
  return (
    <Stack gap={5}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={canAdd ? <Button id="btnNewPlacement" startIcon={<Icon as={Plus} />} onClick={() => { setFormOpen(true) }}>New Placement</Button> : undefined}
      />
      <PagePanel>
        <ButtonNavbar
          id="navInternships"
          ariaLabel="Choose Status"
          value={tab}
          onChange={changeTab}
          items={INTERNSHIPS_TABS.map((item) => ({ key: item.key, id: `tab${item.label.replace(' ', '')}`, label: item.label, icon: INTERNSHIP_TAB_ICONS[item.label] }))}
        />
      </PagePanel>
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblPlacements"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        error={error ? errorMessage(error) : undefined}
        onRetry={() => { void refetch() }}
        exportFileName="internships"
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
        onRowClick={(row) => { void navigate(INTERNSHIPS_PATHS.details, { state: { id: row.id } }) }}
        emptyTitle={`No ${tab === '0' ? '' : `${tabLabel} `}Placements`}
        emptyDescription="A placement starts as Proposed; the Admin records the sponsor's approval of the site."
      />
      <PlacementFormModal open={formOpen} placement={null} onClose={() => { setFormOpen(false) }} onSaved={(id) => { void navigate(INTERNSHIPS_PATHS.details, { state: { id } }) }} />
    </Stack>
  )
  //#endregion
}
