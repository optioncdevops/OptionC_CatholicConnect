import { useMemo, useState, type ReactNode } from 'react'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { AlertTriangle, ArrowLeft, CheckCircle2, Eye, FileText, List, Plus, Send, UserCheck, UserPlus } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { PageHeader, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, ButtonNavbar, Icon, Tooltip } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { intToText } from '@app/utilities/valueConvert'
import { useApplications } from '../hooks/useAdmissions'
import type { AdmissionsTab, ApplicationRow } from '../types/Admissions.types'
import { ADMISSIONS_PATHS, ADMISSIONS_TABS, STATUS_TONE, countOfTab, rowsOfTab } from '../utils/admissionsUtils'

/** The icon at the end of each status button. */
const ADMISSION_TAB_ICONS: Record<string, ReactNode> = {
  All: <Icon as={List} />,
  New: <Icon as={UserPlus} />,
  'Missing Items': <Icon as={AlertTriangle} />,
  Ready: <Icon as={CheckCircle2} />,
  Accepted: <Icon as={UserCheck} />,
  Returned: <Icon as={ArrowLeft} />,
}

const PAGE_TITLE = 'Admissions'

/**
 * Admissions: every application of the seminary, by status (New, Missing Items, Ready, Accepted, Returned). Applications sent by a sponsor through Send
 * To Seminary arrive with their papers; a paper application is added here. The review page accepts or returns it.
 */
export default function AdmissionsListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const { data = [], isLoading, isFetching, error, refetch } = useApplications()
  //#endregion

  //#region States
  const [tab, setTab] = useState<AdmissionsTab>('All')
  //#endregion

  //#region Functions
  const rows = useMemo(() => rowsOfTab(data, tab), [data, tab])
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<ApplicationRow>[]>(() => [
    {
      id: 'applicant',
      header: 'Applicant',
      accessorKey: 'applicant',
      cell: ({ row }) => (
        <Stack gap={0}>
          <Text weight="semibold">{row.original.applicant}</Text>
          <Text size="xs" tone="muted">{row.original.code}</Text>
        </Stack>
      ),
    },
    { id: 'sponsor', header: 'Sponsor', accessorKey: 'sponsor' },
    { id: 'sponsorType', header: 'Sponsor Type', accessorKey: 'sponsorType', cell: ({ row }) => <Badge tone={row.original.sponsorType === 'Religious' ? 'gold' : 'primary'}>{row.original.sponsorType}</Badge> },
    { id: 'path', header: 'Path', accessorKey: 'path' },
    { id: 'startYear', header: 'Start Year', accessorKey: 'startYear' },
    {
      id: 'source',
      header: 'Source',
      accessorKey: 'sourceLabel',
      cell: ({ row }) => (row.original.source === 'Sent From Sponsor' ? (
        <Tooltip content="Arrived from the sponsor portal, papers included.">
          <Button id={`btnSource${String(row.original.id)}`} variant="ghost" size="xs" startIcon={<Icon as={Send} />}>{row.original.sourceLabel}</Button>
        </Tooltip>
      ) : <Row gap={1}><Icon as={FileText} /><Text>{row.original.sourceLabel}</Text></Row>),
    },
    { id: 'receivedOn', header: 'Received Date', accessorKey: 'receivedOn', cell: ({ row }) => formatDate(row.original.receivedOn) },
    {
      id: 'missingCount',
      header: 'Missing Items',
      accessorKey: 'missingCount',
      meta: { align: 'center' },
      cell: ({ row }) => (row.original.missingCount > 0 ? <Badge tone="warning">{intToText(row.original.missingCount)}</Badge> : <Text tone="muted">0</Text>),
    },
    { id: 'status', header: 'Status', accessorKey: 'status', cell: ({ row }) => <Badge tone={STATUS_TONE[row.original.status]} dot>{row.original.status}</Badge> },
    actionsColumn<ApplicationRow>((application) => [
      { key: 'review', id: 'menuItemReviewApplication', label: 'Review', icon: <Icon as={Eye} />, onSelect: () => { void navigate(ADMISSIONS_PATHS.review, { state: { id: application.id } }) } },
    ], (application) => application.applicant),
  ], [navigate])
  //#endregion

  //#region Render
  return (
    <Stack gap={5}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={<Button id="btnAddApplication" startIcon={<Icon as={Plus} />} onClick={() => { void navigate(ADMISSIONS_PATHS.add) }}>Add Application</Button>}
      />
      <ButtonNavbar
        id="navAdmissions"
        ariaLabel="Choose Status"
        value={tab}
        onChange={setTab}
        items={ADMISSIONS_TABS.map((item) => ({ key: item, id: `tab${item.replace(' ', '')}`, label: <>{item}<Badge tone={item === 'All' ? 'neutral' : STATUS_TONE[item]}>{intToText(countOfTab(data, item))}</Badge></>, icon: ADMISSION_TAB_ICONS[item] }))}
      />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblApplications"
        columns={columns}
        data={rows}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        error={error ? errorMessage(error) : undefined}
        onRetry={() => { void refetch() }}
        exportFileName="applications"
        onRowClick={(row) => { void navigate(ADMISSIONS_PATHS.review, { state: { id: row.id } }) }}
        emptyTitle={`No ${tab === 'All' ? '' : `${tab} `}Applications`}
        emptyDescription="Applications sent by a sponsor arrive here; a paper application is added with Add Application."
      />
    </Stack>
  )
  //#endregion
}
