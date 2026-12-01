import { useMemo, useState, type ReactNode } from 'react'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { Briefcase, CheckCircle2, ClipboardCheck, Eye, FileText, List, Play, Plus } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { PageHeader, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, ButtonNavbar, Icon, ProgressBar } from '@app/components/ui'
import { intToText } from '@app/utilities/valueConvert'
import { usePlacementLookups, usePlacements } from '../hooks/useInternships'
import type { InternshipsTab, PlacementRow } from '../types/Internships.types'
import { INTERNSHIPS_PATHS, INTERNSHIPS_TABS, PLACEMENT_TONE, countOfTab, rowsOfTab } from '../utils/internshipsUtils'
import { PlacementFormModal } from './partials/PlacementFormModal'

/** The icon at the end of each status button. */
const INTERNSHIP_TAB_ICONS: Record<string, ReactNode> = {
  All: <Icon as={List} />,
  Proposed: <Icon as={FileText} />,
  'Sponsor Approved': <Icon as={CheckCircle2} />,
  Running: <Icon as={Play} />,
  'Final Submitted': <Icon as={Briefcase} />,
  Reviewed: <Icon as={ClipboardCheck} />,
}

const PAGE_TITLE = 'Internships'

/**
 * Internships: the pastoral placements of the seminary, by status (Proposed, Sponsor Approved, Running, Final Submitted, Reviewed). The Admin proposes a
 * placement, the sponsor approves the site, the supervisor confirms the weekly logs and evaluates (simulated here). A Formator reads his own seminarians' placements.
 */
export default function InternshipsListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const { data = [], isLoading, isFetching, error, refetch } = usePlacements()
  const { data: lookups } = usePlacementLookups()
  //#endregion

  //#region States
  const [tab, setTab] = useState<InternshipsTab>('All')
  const [formOpen, setFormOpen] = useState(false)
  //#endregion

  //#region Functions
  const rows = useMemo(() => rowsOfTab(data, tab), [data, tab])
  const canAdd = lookups?.canManage ?? false
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<PlacementRow>[]>(() => [
    { id: 'seminarian', header: 'Seminarian', accessorKey: 'seminarian', cell: ({ row }) => <Text weight="semibold">{row.original.seminarian}</Text> },
    { id: 'site', header: 'Site', accessorKey: 'siteName' },
    { id: 'siteType', header: 'Site Type', accessorKey: 'siteType', cell: ({ row }) => <Badge tone="primary">{row.original.siteType}</Badge> },
    { id: 'supervisor', header: 'Supervisor', accessorKey: 'supervisorName' },
    { id: 'channel', header: 'Supervisor Channel', accessorKey: 'channel' },
    { id: 'term', header: 'Term', accessorKey: 'term' },
    {
      id: 'hours',
      header: 'Hours Logged / Target',
      accessorKey: 'hoursLogged',
      cell: ({ row }) => (
        <Stack gap={1}>
          <Text size="xs">{intToText(row.original.hoursLogged)} / {intToText(row.original.totalTarget)}</Text>
          <ProgressBar value={row.original.hoursLogged} max={row.original.totalTarget} label={`Hours Logged By ${row.original.seminarian}`} tone={row.original.hoursLogged >= row.original.totalTarget ? 'success' : 'primary'} />
        </Stack>
      ),
    },
    { id: 'status', header: 'Status', accessorKey: 'status', cell: ({ row }) => <Badge tone={PLACEMENT_TONE[row.original.status]} dot>{row.original.status}</Badge> },
    actionsColumn<PlacementRow>((placement) => [
      { key: 'open', id: 'menuItemOpenPlacement', label: 'Open', icon: <Icon as={Eye} />, onSelect: () => { void navigate(INTERNSHIPS_PATHS.details, { state: { id: placement.id } }) } },
    ], (placement) => placement.seminarian),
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
      <ButtonNavbar
        id="navInternships"
        ariaLabel="Choose Status"
        value={tab}
        onChange={setTab}
        items={INTERNSHIPS_TABS.map((item) => ({ key: item, id: `tab${item.replace(' ', '')}`, label: <>{item}<Badge tone={item === 'All' ? 'neutral' : PLACEMENT_TONE[item]}>{intToText(countOfTab(data, item))}</Badge></>, icon: INTERNSHIP_TAB_ICONS[item] }))}
      />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblPlacements"
        columns={columns}
        data={rows}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        error={error ? errorMessage(error) : undefined}
        onRetry={() => { void refetch() }}
        exportFileName="internships"
        onRowClick={(row) => { void navigate(INTERNSHIPS_PATHS.details, { state: { id: row.id } }) }}
        emptyTitle={`No ${tab === 'All' ? '' : `${tab} `}Placements`}
        emptyDescription="A placement starts as Proposed and is sent to the sponsor for site approval."
      />
      <PlacementFormModal open={formOpen} placement={null} onClose={() => { setFormOpen(false) }} onSaved={(id) => { void navigate(INTERNSHIPS_PATHS.details, { state: { id } }) }} />
    </Stack>
  )
  //#endregion
}
